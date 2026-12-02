// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemoryStandardStreamTest.Prune.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain.Test.MemoryStream
{
    using System.Linq;
    using FakeItEasy;
    using Naos.Database.Domain;
    using OBeautifulCode.Assertion.Recipes;
    using Xunit;

    /// <summary>
    /// Tests of the standalone prune operations (e.g. <see cref="PruneBeforeInternalRecordIdOp"/>, <see cref="PruneBeforeInternalRecordDateOp"/>).
    /// README: Unlike the tests in MemoryStandardStreamTest.cs, these are NOT expected to be kept in-sync with
    /// Naos.SqlServer.Protocol.Client.Test.SqlStreamTest because SQL streams do not yet implement <see cref="StandardPruneStreamOp"/>.
    /// Once they do, these tests should be moved into MemoryStandardStreamTest.cs.
    /// Pruning that happens on put (via <see cref="ExistingRecordStrategy.PruneIfFoundById"/> and
    /// <see cref="ExistingRecordStrategy.PruneIfFoundByIdAndType"/>) is tested in MemoryStandardStreamTest.cs.
    /// </summary>
    public static partial class MemoryStandardStreamTest
    {
        [Fact]
        public static void PruneBeforeInternalRecordId___Should_prune_records_having_an_InternalRecordId_less_than_the_threshold_and_retain_the_record_at_the_threshold___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            stream.GetStreamManagementProtocols().Execute(new PruneBeforeInternalRecordIdOp(2, "prune"));

            // Assert
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 2L, 3L });
        }

        [Fact]
        public static void PruneBeforeInternalRecordId___Should_remove_handling_history_of_pruned_records_and_keep_handling_history_of_retained_records___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            TryHandle(stream, concern);
            TryHandle(stream, concern);

            // Act
            stream.GetStreamManagementProtocols().Execute(new PruneBeforeInternalRecordIdOp(2, "prune"));

            // Assert
            stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).AsTest().Must().BeEmptyEnumerable();
            stream.Execute(new StandardGetHandlingHistoryOp(2, concern)).AsTest().Must().NotBeEmptyEnumerable();
        }

        [Fact]
        public static void PruneBeforeInternalRecordDate___Should_retain_the_record_at_the_threshold___When_threshold_is_the_timestamp_of_the_oldest_record()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            var threshold = GetMetadata(stream, id, 1).TimestampUtc;

            // Act
            stream.GetStreamManagementProtocols().Execute(new PruneBeforeInternalRecordDateOp(threshold, "prune"));

            // Assert
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L });
        }

        [Fact]
        public static void PruneBeforeInternalRecordDate___Should_prune_records_having_a_timestamp_less_than_the_threshold___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            var threshold = GetMetadata(stream, id, 2).TimestampUtc.AddTicks(1);

            // Act
            stream.GetStreamManagementProtocols().Execute(new PruneBeforeInternalRecordDateOp(threshold, "prune"));

            // Assert
            stream.GetAllRecordsById(id).AsTest().Must().BeEmptyEnumerable();
        }
    }
}
