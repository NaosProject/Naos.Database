// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StandardStreamReadWriteWithIdProtocols{TId,TObject}.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;
    using System.Threading.Tasks;
    using Naos.CodeAnalysis.Recipes;
    using OBeautifulCode.Assertion.Recipes;
    using OBeautifulCode.Representation.System;
    using OBeautifulCode.Serialization;
    using OBeautifulCode.Type;

    /// <summary>
    /// Set of protocols to execute read and write operations on a stream,
    /// with a typed identifier and with a typed record payload.
    /// </summary>
    /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
    /// <typeparam name="TObject">The type of the object.</typeparam>
    [SuppressMessage("Microsoft.Maintainability", "CA1506:AvoidExcessiveClassCoupling", Justification = NaosSuppressBecause.CA1506_AvoidExcessiveClassCoupling_DisagreeWithAssessment)]
    public class StandardStreamReadWriteWithIdProtocols<TId, TObject> :
        IStreamReadWithIdProtocols<TId, TObject>,
        IStreamWriteWithIdProtocols<TId, TObject>
    {
        private readonly IStandardStream stream;

        private readonly ISyncAndAsyncReturningProtocol<GetResourceLocatorByIdOp<TId>, IResourceLocator> locatorProtocol;

        /// <summary>
        /// Initializes a new instance of the <see cref="StandardStreamReadWriteWithIdProtocols{TId,TObject}"/> class.
        /// </summary>
        /// <param name="stream">The stream.</param>
        public StandardStreamReadWriteWithIdProtocols(
            IStandardStream stream)
        {
            stream.MustForArg(nameof(stream)).NotBeNull();

            this.stream = stream;
            this.locatorProtocol = this.stream.ResourceLocatorProtocols.GetResourceLocatorByIdProtocol<TId>();
        }

        /// <inheritdoc />
        public void Execute(
            PutWithIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var delegatedOp = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(
                operation.Id,
                operation.ObjectToPut,
                operation.Tags,
                operation.ExistingRecordStrategy,
                operation.RecordRetentionCount,
                operation.VersionMatchStrategy,
                operation.TypeSelectionStrategy);

            this.Execute(delegatedOp);
        }

        /// <inheritdoc />
        public async Task ExecuteAsync(
            PutWithIdOp<TId, TObject> operation)
        {
            this.Execute(operation);

            await Task.FromResult(true);
        }

        /// <inheritdoc />
        public long? Execute(
            PutWithIdAndReturnInternalRecordIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var locator = this.locatorProtocol.Execute(new GetResourceLocatorByIdOp<TId>(operation.Id));

            var standardOp = operation.Standardize(this.stream, locator);

            var result = this.stream.Execute(standardOp);

            return result.InternalRecordIdOfPutRecord;
        }

        /// <inheritdoc />
        public async Task<long?> ExecuteAsync(
            PutWithIdAndReturnInternalRecordIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public TObject Execute(
            GetLatestObjectByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var locator = this.locatorProtocol.Execute(new GetResourceLocatorByIdOp<TId>(operation.Id));

            var standardOp = operation.Standardize(this.stream, locator);

            var record = this.stream.Execute(standardOp);

            // ReSharper disable once ArrangeDefaultValueWhenTypeNotEvident
            var result = record == null
                ? default(TObject)
                : record.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<TObject>(
                    this.stream.SerializerFactory);

            return result;
        }

        /// <inheritdoc />
        public async Task<TObject> ExecuteAsync(
            GetLatestObjectByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        [SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity", Justification = NaosSuppressBecause.CA1502_AvoidExcessiveComplexity_DisagreeWithAssessment)]
        [SuppressMessage("Microsoft.Maintainability", "CA1506:AvoidExcessiveClassCoupling", Justification = NaosSuppressBecause.CA1506_AvoidExcessiveClassCoupling_DisagreeWithAssessment)]
        public IReadOnlyList<TObject> Execute(
            GetLatestObjectsByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            // Map each locator to the ids to query in that locator (null means: all ids in that locator).
            Dictionary<IResourceLocator, List<StringSerializedIdentifier>> locatorToIdsMap;

            if ((operation.Ids != null) && operation.Ids.Any())
            {
                // We have tested and implementations of ResourceLocatorBase will group properly, even though they do
                // not implement IEquatable<IResourceLocator>.  In practice, its most likely that the same type of
                // resource locator will be used.  And if folks create a new implementation of IResourceLocator, they
                // can make it IEquatable<NewImplementation> and the below will work fine.  In the worst case, if they
                // do not make their implementation IEquatable, then the foreach below will iterate through each id
                // which is equivalent to calling GetLatestObjectByIdOp<TId, TObject> in a loop.
                locatorToIdsMap = operation.Ids
                    .Select(_ => new { Id = _, Locator = this.locatorProtocol.Execute(new GetResourceLocatorByIdOp<TId>(_)) })
                    .GroupBy(_ => _.Locator)
                    .ToDictionary(
                        _ => _.Key,
                        _ => _.Select(i => this.stream.GetStringSerializedIdentifier(i.Id)).ToList());
            }
            else
            {
                locatorToIdsMap = this.stream.ResourceLocatorProtocols.Execute(new GetAllResourceLocatorsOp())
                    .ToDictionary(_ => _, _ => (List<StringSerializedIdentifier>)null);
            }

            StandardStreamReadWriteProtocols.ThrowIfOrderRecordsByNotSupportedForLocatorCount(operation.OrderRecordsBy, locatorToIdsMap.Count);

            var records = new List<StreamRecord>();

            foreach (var locator in locatorToIdsMap.Keys)
            {
                var internalRecordIdsOp = new StandardGetInternalRecordIdsOp(
                    new RecordFilter(
                        ids: locatorToIdsMap[locator],
                        idTypes: new[] { typeof(TId).ToRepresentation() },
                        objectTypes: new[] { typeof(TObject).ToRepresentation() },
                        versionMatchStrategy: operation.VersionMatchStrategy,
                        tags: operation.TagsToMatch,
                        tagMatchStrategy: operation.TagMatchStrategy,
                        deprecatedIdTypes: operation.DeprecatedIdTypes),
                    RecordNotFoundStrategy.ReturnDefault, // Hard coded because we cannot evaluate the strategy until we've pulled records from all locators.
                    new RecordsToFilterCriteria(
                        RecordsToFilterSelectionStrategy.LatestByIdAndObjectType,
                        operation.VersionMatchStrategy),
                    locator);

                var internalRecordIds = this.stream.Execute(internalRecordIdsOp);

                // ReSharper disable once RedundantArgumentDefaultValue - want to be explicit about RecordNotFoundStrategy and also add a comment
                var thisLocatorRecords = internalRecordIds
                    .Select(_ => this.stream.Execute(
                        new StandardGetLatestRecordOp(
                            new RecordFilter(
                                internalRecordIds: new[]
                                {
                                    _,
                                }),
                            RecordNotFoundStrategy.ReturnDefault, // See comment above.  If a record disappears in-between the call above and this call, then effectively it doesn't exist.
                            specifiedResourceLocator: locator)))
                    .Where(_ => _ != null)
                    .ToList();

                records.AddRange(thisLocatorRecords);
            }

            StandardStreamReadWriteProtocols.ThrowIfNoRecordsFoundAndRecordNotFoundStrategyIsThrow(this.stream, operation, operation.RecordNotFoundStrategy, records.Any());

            var result = StandardStreamReadWriteProtocols.OrderAndConvertToTypedStreamRecords(
                records,
                operation.OrderRecordsBy,
                _ => _.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<TObject>(this.stream.SerializerFactory));

            return result;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TObject>> ExecuteAsync(
            GetLatestObjectsByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public StreamRecordWithId<TId, TObject> Execute(
            GetLatestRecordByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var locator = this.locatorProtocol.Execute(new GetResourceLocatorByIdOp<TId>(operation.Id));

            var standardOp = operation.Standardize(this.stream, locator);

            var record = this.stream.Execute(standardOp);

            if (record == null)
            {
                return null;
            }

            var metadata = record.Metadata.ToStreamRecordMetadata(operation.Id);

            var payload = record.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<TObject>(
                this.stream.SerializerFactory);

            var result = new StreamRecordWithId<TId, TObject>(record.InternalRecordId, metadata, payload);

            return result;
        }

        /// <inheritdoc />
        public async Task<StreamRecordWithId<TId, TObject>> ExecuteAsync(
            GetLatestRecordByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public bool Execute(
            DoesAnyExistByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var locator = this.locatorProtocol.Execute(new GetResourceLocatorByIdOp<TId>(operation.Id));

            var standardOp = operation.Standardize(this.stream, locator);

            var result = this.stream.Execute(standardOp);

            return result.Any();
        }

        /// <inheritdoc />
        public async Task<bool> ExecuteAsync(
            DoesAnyExistByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public IReadOnlyList<TObject> Execute(
            GetAllObjectsByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var delegatedOperation = new GetAllRecordsByIdOp<TId>(
                operation.Id,
                typeof(TObject).ToRepresentation(),
                operation.VersionMatchStrategy,
                operation.TagsToMatch,
                operation.TagMatchStrategy,
                operation.RecordNotFoundStrategy,
                operation.OrderRecordsBy,
                operation.DeprecatedIdTypes);

            var records = this.stream.GetStreamReadingWithIdProtocols<TId>().Execute(delegatedOperation);

            // records cannot contain a null element.
            // A record payload may be null, but it's the serializer's responsibility to deal with that.
            var result = records
                .Select(_ => _.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<TObject>(this.stream.SerializerFactory))
                .ToList();

            return result;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TObject>> ExecuteAsync(
            GetAllObjectsByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public IReadOnlyList<StreamRecordMetadata<TId>> Execute(
            GetLatestRecordsMetadataByIdOp<TId, TObject> operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var delegatedOperation = new GetLatestRecordsMetadataByIdOp<TId>(
                operation.Ids,
                typeof(TObject).ToRepresentation(),
                operation.VersionMatchStrategy,
                operation.TagsToMatch,
                operation.TagMatchStrategy,
                operation.RecordNotFoundStrategy,
                operation.OrderRecordsBy,
                operation.DeprecatedIdTypes);

            var result = this.stream.GetStreamReadingWithIdProtocols<TId>().Execute(delegatedOperation);

            return result;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<StreamRecordMetadata<TId>>> ExecuteAsync(
            GetLatestRecordsMetadataByIdOp<TId, TObject> operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }
    }
}
