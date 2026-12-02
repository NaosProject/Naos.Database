// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WriteOnlyStreamExtensions.PutWithIdAndReturnInternalRecordIdOp{TId,TObject}.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using OBeautifulCode.Assertion.Recipes;
    using OBeautifulCode.Type;

    public static partial class ReadOnlyStreamExtensions
    {
        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="stream">The stream.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static long? PutWithIdAndReturnInternalRecordId<TId, TObject>(
            this IWriteOnlyStream stream,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            stream.MustForArg(nameof(stream)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var protocol = stream.GetStreamWritingWithIdProtocols<TId, TObject>();
            var result = protocol.Execute(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="stream">The stream.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static async Task<long?> PutWithIdAndReturnInternalRecordIdAsync<TId, TObject>(
            this IWriteOnlyStream stream,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            stream.MustForArg(nameof(stream)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var protocol = stream.GetStreamWritingWithIdProtocols<TId, TObject>();
            var result = await protocol.ExecuteAsync(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static long? PutWithIdAndReturnInternalRecordId<TId, TObject>(
            this IStreamWriteWithIdProtocols<TId, TObject> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = protocol.Execute(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static async Task<long?> PutWithIdAndReturnInternalRecordIdAsync<TId, TObject>(
            this IStreamWriteWithIdProtocols<TId, TObject> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = await protocol.ExecuteAsync(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static long? PutWithIdAndReturnInternalRecordId<TId, TObject>(
            this ISyncAndAsyncReturningProtocol<PutWithIdAndReturnInternalRecordIdOp<TId, TObject>, long?> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = protocol.Execute(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static async Task<long?> PutWithIdAndReturnInternalRecordIdAsync<TId, TObject>(
            this ISyncAndAsyncReturningProtocol<PutWithIdAndReturnInternalRecordIdOp<TId, TObject>, long?> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = await protocol.ExecuteAsync(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static long? PutWithIdAndReturnInternalRecordId<TId, TObject>(
            this IPutWithIdAndReturnInternalRecordId<TId, TObject> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = protocol.Execute(operation);
            return result;
        }

        /// <summary>
        /// Put the object and return its internal record identifier from the storage medium
        /// or null if the specified strategy for dealing with an existing record prevents the object from being written.
        /// NOTE: this is only unique locally and sequential in the context of the medium itself and should generally not be used.
        /// There are occasions where this can make sense, i.e. auditing the local identifier that was received when queueing work.
        /// </summary>
        /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
        /// <typeparam name="TObject">The type of the object.</typeparam>
        /// <param name="protocol">The protocol.</param>
        /// <param name="id">The identifier of the object.</param>
        /// <param name="objectToPut">The object to put.</param>
        /// <param name="tags">OPTIONAL tags to put with the record.  DEFAULT is no tags.</param>
        /// <param name="existingRecordStrategy">OPTIONAL strategy to use when an existing record is encountered while writing.  DEFAULT is to put a new record regardless of any existing records.</param>
        /// <param name="recordRetentionCount">OPTIONAL total number of records to retain (including the record being put) if <paramref name="existingRecordStrategy"/> is set to prune; the oldest matching records are pruned.  A value of 0 behaves like 1 (only the record being put is retained).  DEFAULT is n/a.</param>
        /// <param name="versionMatchStrategy">OPTIONAL strategy to use to filter on the version of the queried types that are applicable to this operation (e.g. object type, object's identifier type) when looking for existing records.  DEFAULT is no filter (any version is acceptable).</param>
        /// <param name="typeSelectionStrategy">OPTIONAL strategy to use to select the types that are applicable to this operation (e.g. object type, object's identifier type).  DEFAULT is to use the runtime types and throw if any of them are null.</param>
        /// <returns>The internal record identifier or null if the object wasn't written.</returns>
        public static async Task<long?> PutWithIdAndReturnInternalRecordIdAsync<TId, TObject>(
            this IPutWithIdAndReturnInternalRecordId<TId, TObject> protocol,
            TId id,
            TObject objectToPut,
            IReadOnlyCollection<NamedValue<string>> tags = null,
            ExistingRecordStrategy existingRecordStrategy = ExistingRecordStrategy.None,
            int? recordRetentionCount = null,
            VersionMatchStrategy versionMatchStrategy = VersionMatchStrategy.Any,
            TypeSelectionStrategy typeSelectionStrategy = TypeSelectionStrategy.UseRuntimeType)
        {
            protocol.MustForArg(nameof(protocol)).NotBeNull();

            var operation = new PutWithIdAndReturnInternalRecordIdOp<TId, TObject>(id, objectToPut, tags, existingRecordStrategy, recordRetentionCount, versionMatchStrategy, typeSelectionStrategy);
            var result = await protocol.ExecuteAsync(operation);
            return result;
        }
    }
}
