// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemoryStandardStreamTest.MultipleLocators.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain.Test.MemoryStream
{
    using System;
    using System.Linq;
    using FakeItEasy;
    using Naos.Database.Domain;
    using OBeautifulCode.Assertion.Recipes;
    using OBeautifulCode.Representation.System;
    using OBeautifulCode.Serialization;
    using OBeautifulCode.Serialization.Json;
    using Xunit;

    /// <summary>
    /// Tests that are specific to a <see cref="MemoryStandardStream"/> having multiple resource locators.
    /// README: Unlike the tests in MemoryStandardStreamTest.cs, these are NOT expected to be kept in-sync with
    /// Naos.SqlServer.Protocol.Client.Test.SqlStreamTest because SQL streams have a single locator.
    /// </summary>
    public static partial class MemoryStandardStreamTest
    {
        [Fact]
        public static void GetAllRecordsMetadata___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_stream_has_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            // Act
            var actualAscending = Record.Exception(() => stream.GetAllRecordsMetadata());
            var actualDescending = Record.Exception(() => stream.GetAllRecordsMetadata(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));
            var actualRandom = stream.GetAllRecordsMetadata(orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actualAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualDescending.AsTest().Must().BeOfType<NotSupportedException>();
            actualRandom.Select(_ => _.StringSerializedId).ToList().AsTest().Must().BeUnorderedEqualTo(new[] { stream.IdSerializer.SerializeToString(Locator1Id("a")), stream.IdSerializer.SerializeToString(Locator2Id("a")) });
        }

        [Fact]
        public static void GetAllRecordsMetadata_TId___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_stream_has_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            // Act
            var actualAscending = Record.Exception(() => stream.GetAllRecordsMetadata<string>());
            var actualDescending = Record.Exception(() => stream.GetAllRecordsMetadata<string>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));
            var actualRandom = stream.GetAllRecordsMetadata<string>(orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actualAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualDescending.AsTest().Must().BeOfType<NotSupportedException>();
            actualRandom.Select(_ => _.Id).ToList().AsTest().Must().BeUnorderedEqualTo(new[] { Locator1Id("a"), Locator2Id("a") });
        }

        [Fact]
        public static void GetAllRecordsMetadata_TId___Should_not_throw___When_stream_has_multiple_locators_and_only_some_locators_have_matching_records_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            // Act
            var actual = stream.GetAllRecordsMetadata<string>(
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw,
                orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actual.Select(_ => _.Id).ToList().AsTest().Must().BeSequenceEqualTo(new[] { Locator2Id("a") });
        }

        [Fact]
        public static void GetAllRecordsMetadata_TId___Should_throw_InvalidOperationException___When_stream_has_multiple_locators_and_no_locators_have_matching_records_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            // Act
            var actual = Record.Exception(() => stream.GetAllRecordsMetadata<string>(
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw,
                orderRecordsBy: OrderRecordsBy.Random));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_stream_has_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            var protocols = stream.GetStreamReadingWithIdProtocols<string>();

            // Act
            var actualAscending = Record.Exception(() => protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>()));
            var actualDescending = Record.Exception(() => protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending)));
            var actualRandom = protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(orderRecordsBy: OrderRecordsBy.Random));

            // Assert
            actualAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualDescending.AsTest().Must().BeOfType<NotSupportedException>();
            actualRandom.Select(_ => _.Id).ToList().AsTest().Must().BeUnorderedEqualTo(new[] { Locator1Id("a"), Locator2Id("a") });
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_stream_has_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            // Act
            var actualAscending = Record.Exception(() => stream.GetLatestRecordsMetadataById<string, NamedResourceLocator>());
            var actualDescending = Record.Exception(() => stream.GetLatestRecordsMetadataById<string, NamedResourceLocator>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));
            var actualRandom = stream.GetLatestRecordsMetadataById<string, NamedResourceLocator>(orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actualAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualDescending.AsTest().Must().BeOfType<NotSupportedException>();
            actualRandom.Select(_ => _.Id).ToList().AsTest().Must().BeUnorderedEqualTo(new[] { Locator1Id("a"), Locator2Id("a") });
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_specified_ids_span_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            var idsSpanningLocators = new[] { Locator1Id("a"), Locator2Id("a") };

            var protocols = stream.GetStreamReadingWithIdProtocols<string>();

            // Act
            var actualAscending = Record.Exception(() => protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(idsSpanningLocators)));
            var actualRandom = protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(idsSpanningLocators, orderRecordsBy: OrderRecordsBy.Random));

            // Assert
            actualAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualRandom.Select(_ => _.Id).ToList().AsTest().Must().BeUnorderedEqualTo(idsSpanningLocators);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_in_specified_order___When_stream_has_multiple_locators_but_specified_ids_are_all_in_one_locator()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator2Id("b"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());

            var idsInOneLocator = new[] { Locator2Id("a"), Locator2Id("b") };

            var protocols = stream.GetStreamReadingWithIdProtocols<string>();

            // Act
            var actualAscending = protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(idsInOneLocator));
            var actualDescending = protocols.Execute(new GetLatestRecordsMetadataByIdOp<string>(idsInOneLocator, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));

            // Assert
            actualAscending.Select(_ => _.Id).ToList().AsTest().Must().BeSequenceEqualTo(new[] { Locator2Id("b"), Locator2Id("a") });
            actualDescending.Select(_ => _.Id).ToList().AsTest().Must().BeSequenceEqualTo(new[] { Locator2Id("a"), Locator2Id("b") });
        }

        [Fact]
        public static void GetLatestObjectsById_TId_TObject___Should_throw_NotSupportedException_unless_OrderRecordsBy_is_Random___When_query_spans_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(Locator1Id("a"), object1);
            stream.PutWithId(Locator2Id("a"), object2);

            var idsSpanningLocators = new[] { Locator1Id("a"), Locator2Id("a") };

            // Act
            var actualNoIdsAscending = Record.Exception(() => stream.GetLatestObjectsById<string, NamedResourceLocator>(null));
            var actualNoIdsDescending = Record.Exception(() => stream.GetLatestObjectsById<string, NamedResourceLocator>(null, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));
            var actualIdsAscending = Record.Exception(() => stream.GetLatestObjectsById<string, NamedResourceLocator>(idsSpanningLocators));

            var actualNoIdsRandom = stream.GetLatestObjectsById<string, NamedResourceLocator>(null, orderRecordsBy: OrderRecordsBy.Random);
            var actualIdsRandom = stream.GetLatestObjectsById<string, NamedResourceLocator>(idsSpanningLocators, orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actualNoIdsAscending.AsTest().Must().BeOfType<NotSupportedException>();
            actualNoIdsDescending.AsTest().Must().BeOfType<NotSupportedException>();
            actualIdsAscending.AsTest().Must().BeOfType<NotSupportedException>();

            actualNoIdsRandom.AsTest().Must().BeUnorderedEqualTo(new[] { object1, object2 });
            actualIdsRandom.AsTest().Must().BeUnorderedEqualTo(new[] { object1, object2 });
        }

        [Fact]
        public static void GetLatestObjectsById_TId_TObject___Should_return_objects_in_specified_order___When_stream_has_multiple_locators_but_specified_ids_are_all_in_one_locator()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(Locator2Id("b"), object2);
            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), object1);

            var idsInOneLocator = new[] { Locator2Id("a"), Locator2Id("b") };

            // Act
            var actualAscending = stream.GetLatestObjectsById<string, NamedResourceLocator>(idsInOneLocator);
            var actualDescending = stream.GetLatestObjectsById<string, NamedResourceLocator>(idsInOneLocator, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Assert
            actualAscending.AsTest().Must().BeSequenceEqualTo(new[] { object2, object1 });
            actualDescending.AsTest().Must().BeSequenceEqualTo(new[] { object1, object2 });
        }

        [Fact]
        public static void GetLatestObjectsById_TId_TObject___Should_not_throw___When_ids_not_specified_and_only_some_locators_have_matching_records_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            var expected = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(Locator2Id("a"), expected);

            // Act
            var actual = stream.GetLatestObjectsById<string, NamedResourceLocator>(
                null,
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw,
                orderRecordsBy: OrderRecordsBy.Random);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(new[] { expected });
        }

        [Fact]
        public static void GetLatestObjectsById_TId_TObject___Should_throw_InvalidOperationException___When_ids_not_specified_and_no_locators_have_matching_records_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator2Id("a"), A.Dummy<MyObject>());

            // Act
            var actual = Record.Exception(() => stream.GetLatestObjectsById<string, NamedResourceLocator>(
                null,
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw,
                orderRecordsBy: OrderRecordsBy.Random));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_distinct_ids_from_all_locators___When_stream_has_multiple_locators()
        {
            // Arrange
            var stream = BuildCreatedStreamWithTwoLocators();

            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator1Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("a"), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(Locator2Id("b"), A.Dummy<NamedResourceLocator>());

            var expected = new[] { Locator1Id("a"), Locator2Id("a"), Locator2Id("b") }
                .Select(_ => stream.IdSerializer.SerializeToString(_))
                .ToList();

            // Act
            var actual = stream
                .Execute(new StandardGetDistinctStringSerializedIdsOp(new RecordFilter()))
                .Select(_ => _.StringSerializedId)
                .ToList();

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        private static string Locator1Id(
            string suffix)
        {
            return "locator-1-" + suffix;
        }

        private static string Locator2Id(
            string suffix)
        {
            return "locator-2-" + suffix;
        }

        /// <summary>
        /// Builds a stream with two locators.
        /// Ids built with <see cref="Locator1Id"/> are stored in the first locator and ids built with <see cref="Locator2Id"/> are stored in the second locator.
        /// </summary>
        private static MemoryStandardStream BuildCreatedStreamWithTwoLocators()
        {
            var locator1 = new MemoryDatabaseLocator("locator-1");
            var locator2 = new MemoryDatabaseLocator("locator-2");

            var resourceLocatorProtocols = new PassThroughResourceLocatorProtocols<string>(
                new[] { locator1, locator2 },
                locator1,
                _ => _.Id.StartsWith(Locator2Id(string.Empty), StringComparison.Ordinal) ? locator2 : locator1);

            var configurationTypeRepresentation = typeof(StreamTestSerializationConfiguration).ToRepresentation();

            var result = new MemoryStandardStream(
                "test-stream-name",
                new SerializerRepresentation(SerializationKind.Json, configurationTypeRepresentation),
                SerializationFormat.String,
                new JsonSerializerFactory(),
                resourceLocatorProtocols);

            return result;
        }
    }
}
