// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StandardStreamReadWriteProtocols.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using OBeautifulCode.Assertion.Recipes;
    using static System.FormattableString;

    /// <summary>
    /// Set of protocols to execute read and write operations on a stream,
    /// without a typed identifier and without a typed record payload.
    /// </summary>
    public class StandardStreamReadWriteProtocols :
        IStreamReadProtocols,
        IStreamWriteProtocols
    {
        private readonly IStandardStream stream;

        /// <summary>
        /// Initializes a new instance of the <see cref="StandardStreamReadWriteProtocols"/> class.
        /// </summary>
        /// <param name="stream">The stream.</param>
        public StandardStreamReadWriteProtocols(
            IStandardStream stream)
        {
            stream.MustForArg(nameof(stream)).NotBeNull();

            this.stream = stream;
        }

        /// <inheritdoc />
        public long Execute(
            GetNextUniqueLongOp operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var standardOp = operation.Standardize();

            var result = this.stream.Execute(standardOp);

            return result;
        }

        /// <inheritdoc />
        public async Task<long> ExecuteAsync(
            GetNextUniqueLongOp operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <inheritdoc />
        public IReadOnlyList<StreamRecordMetadata> Execute(
            GetAllRecordsMetadataOp operation)
        {
            operation.MustForArg(nameof(operation)).NotBeNull();

            var records = new List<StreamRecord>();

            var allLocators = this.stream.ResourceLocatorProtocols.Execute(new GetAllResourceLocatorsOp());

            ThrowIfOrderRecordsByNotSupportedForLocatorCount(operation.OrderRecordsBy, allLocators.Count);

            foreach (var locator in allLocators)
            {
                // ReSharper disable once RedundantArgumentDefaultValue - want to be explicit about RecordNotFoundStrategy and also add a comment
                var internalRecordIdsOp = new StandardGetInternalRecordIdsOp(
                    new RecordFilter(
                        idTypes: (operation.IdentifierType == null)
                            ? null
                            : new[] { operation.IdentifierType },
                        objectTypes: (operation.ObjectType == null)
                            ? null
                            : new[] { operation.ObjectType },
                        versionMatchStrategy: operation.VersionMatchStrategy,
                        deprecatedIdTypes: operation.DeprecatedIdTypes,
                        tags: operation.TagsToMatch,
                        tagMatchStrategy: operation.TagMatchStrategy),
                    RecordNotFoundStrategy.ReturnDefault, // Hard coded because we cannot evaluate the strategy until we've pulled records from all locators.
                    specifiedResourceLocator: locator);

                var internalRecordIds = this.stream.Execute(internalRecordIdsOp);

                var thisLocatorRecords = internalRecordIds
                    .Select(
                        _ =>
                            this.stream.Execute(
                                new StandardGetLatestRecordOp(
                                    new RecordFilter(
                                        internalRecordIds: new[]
                                        {
                                            _,
                                        }),
                                    RecordNotFoundStrategy.ReturnDefault, // See comment above.  If a record disappears in-between the call above and this call, then effectively it doesn't exist.
                                    StreamRecordItemsToInclude.MetadataOnly,
                                    specifiedResourceLocator: locator)))
                    .Where(_ => _ != null)
                    .ToList();

                records.AddRange(thisLocatorRecords);
            }

            ThrowIfNoRecordsFoundAndRecordNotFoundStrategyIsThrow(this.stream, operation, operation.RecordNotFoundStrategy, records.Any());

            StreamRecordMetadata ProcessResultItem(
                StreamRecord inputRecord)
            {
                var resultItem = inputRecord.Metadata;

                return resultItem;
            }

            var result = OrderAndConvertToTypedStreamRecords(
                records,
                operation.OrderRecordsBy,
                ProcessResultItem);

            return result;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<StreamRecordMetadata>> ExecuteAsync(
            GetAllRecordsMetadataOp operation)
        {
            var result = await Task.FromResult(this.Execute(operation));

            return result;
        }

        /// <summary>
        /// Throws if the specified <see cref="OrderRecordsBy"/> cannot be honored for a query that spans the specified number of resource locators.
        /// </summary>
        /// <remarks>
        /// Internal record identifiers are only comparable within a single resource locator.
        /// When a query spans multiple locators, the records cannot be ordered by internal record identifier
        /// and the caller must specify <see cref="OrderRecordsBy.Random"/>.
        /// </remarks>
        /// <param name="orderRecordsBy">The requested ordering.</param>
        /// <param name="locatorCount">The number of resource locators that the query spans.</param>
        internal static void ThrowIfOrderRecordsByNotSupportedForLocatorCount(
            OrderRecordsBy orderRecordsBy,
            int locatorCount)
        {
            if ((locatorCount > 1) && (orderRecordsBy != OrderRecordsBy.Random))
            {
                throw new NotSupportedException(Invariant($"{nameof(OrderRecordsBy)} '{orderRecordsBy}' is not supported when a query spans multiple resource locators (there are {locatorCount}); internal record identifiers are not comparable across locators.  Use {nameof(OrderRecordsBy)}.{nameof(OrderRecordsBy.Random)}."));
            }
        }

        /// <summary>
        /// Throws if no records were found and the <see cref="RecordNotFoundStrategy"/> is <see cref="RecordNotFoundStrategy.Throw"/>.
        /// </summary>
        /// <remarks>
        /// Use this at the end of a query (e.g. after all resource locators have been queried), so that the strategy
        /// is evaluated against the entire result rather than against each locator or each record fetch.
        /// </remarks>
        /// <param name="stream">The stream being queried.</param>
        /// <param name="operation">The operation being executed.</param>
        /// <param name="recordNotFoundStrategy">The strategy to use when no record(s) are found.</param>
        /// <param name="anyRecordsFound">A value indicating whether any records were found.</param>
        internal static void ThrowIfNoRecordsFoundAndRecordNotFoundStrategyIsThrow(
            IStandardStream stream,
            object operation,
            RecordNotFoundStrategy recordNotFoundStrategy,
            bool anyRecordsFound)
        {
            switch (recordNotFoundStrategy)
            {
                case RecordNotFoundStrategy.ReturnDefault:
                    break;
                case RecordNotFoundStrategy.Throw:
                    if (!anyRecordsFound)
                    {
                        throw new InvalidOperationException(Invariant($"Expected stream {stream.StreamRepresentation} to contain a matching record(s) for {operation}, none were found and {nameof(RecordNotFoundStrategy)} is '{recordNotFoundStrategy}'."));
                    }

                    break;
                default:
                    throw new NotSupportedException(Invariant($"{nameof(RecordNotFoundStrategy)} {recordNotFoundStrategy} is not supported."));
            }
        }

        /// <summary>
        /// Orders the specified collection of <see cref="StreamRecord"/> and converts each to <typeparamref name="TStreamRecord"/>.
        /// </summary>
        /// <typeparam name="TStreamRecord">The type of stream record to convert to.</typeparam>
        /// <param name="records">The records to order and convert.</param>
        /// <param name="orderRecordsBy">Determines how to order the records.</param>
        /// <param name="conversionFunc">The func to use to convert each record to the specified <typeparamref name="TStreamRecord"/>.</param>
        /// <returns>
        /// The records, ordered by <paramref name="orderRecordsBy"/> and converted to <typeparamref name="TStreamRecord"/> using the specified <paramref name="conversionFunc"/>.
        /// </returns>
        internal static IReadOnlyList<TStreamRecord> OrderAndConvertToTypedStreamRecords<TStreamRecord>(
            IReadOnlyList<StreamRecord> records,
            OrderRecordsBy orderRecordsBy,
            Func<StreamRecord, TStreamRecord> conversionFunc)
        {
            List<TStreamRecord> result;

            switch (orderRecordsBy)
            {
                case OrderRecordsBy.InternalRecordIdAscending:
                    result = records
                        .OrderBy(_ => _.InternalRecordId)
                        .Select(conversionFunc)
                        .ToList();
                    break;
                case OrderRecordsBy.InternalRecordIdDescending:
                    result = records
                        .OrderByDescending(_ => _.InternalRecordId)
                        .Select(conversionFunc)
                        .ToList();
                    break;
                case OrderRecordsBy.Random:
                    result = records
                        .OrderBy(_ => Guid.NewGuid())
                        .Select(conversionFunc)
                        .ToList();
                    break;
                default:
                    throw new NotSupportedException(
                        Invariant($"Unsupported {nameof(OrderRecordsBy)}: {orderRecordsBy}."));
            }

            return result;
        }
    }
}
