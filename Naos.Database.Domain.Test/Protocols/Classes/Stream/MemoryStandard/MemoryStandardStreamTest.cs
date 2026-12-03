// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemoryStandardStreamTest.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain.Test.MemoryStream
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;
    using System.Threading.Tasks;
    using FakeItEasy;
    using Naos.CodeAnalysis.Recipes;
    using Naos.Database.Domain;
    using Naos.Database.Serialization.Json;
    using OBeautifulCode.Assertion.Recipes;
    using OBeautifulCode.Representation.System;
    using OBeautifulCode.Serialization;
    using OBeautifulCode.Serialization.Json;
    using OBeautifulCode.String.Recipes;
    using OBeautifulCode.Type;
    using Xunit;

    /// <summary>
    /// README: These tests should be kept in-sync with those in Naos.SqlServer.Protocol.Client.Test.SqlStreamTest.
    /// Any test on a <see cref="MemoryStandardStream"/> should also work for a SQL Stream.
    /// In keeping this suite of tests in-sync we ensure standardized test coverage.
    /// </summary>
    public static partial class MemoryStandardStreamTest
    {
        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_internal_records_ids_of_not_deprecated_records___When_object_has_been_deprecated_and_then_put_again_with_same_id()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut1 = A.Dummy<MyObject>();
            var objectToPut2 = new MyObject(objectToPut1.Id, A.Dummy<string>());

            stream.PutWithId(objectToPut1.Id, objectToPut1);
            stream.PutWithId(objectToPut1.Id, new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));
            stream.PutWithId(objectToPut1.Id, objectToPut2);

            // Act
            var actual = stream.Execute(
                    new StandardGetInternalRecordIdsOp(
                        new RecordFilter(
                            objectTypes: new[] { typeof(MyObject).ToRepresentation() },
                            deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() })))
                .ToArray();

            // Assert
            actual.AsTest().Must().BeEqualTo(new long[] { 3 });
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_ids___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var item1 = new MyObject("1", "my-obj-1");
            var item2 = new MyObject("2", "my-obj-2");
            var item3 = new MyObject2("1", "my-obj-2");
            var item4 = new MyObject2("2", "my-obj-2");
            var item5 = new MyObject("3", "my-obj-1");
            var item6 = new MyObject2("4", "my-obj-2");

            stream.PutWithId(item1.Id, item1);
            stream.PutWithId(item2.Id, item2);
            stream.PutWithId(item3.Id, item3);
            stream.PutWithId(item4.Id, item4);
            stream.PutWithId(item5.Id, item5);
            stream.PutWithId(item6.Id, item6);

            var operation = new StandardGetInternalRecordIdsOp(new RecordFilter());

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3, 4, 5, 6 });
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_empty_collection___When_no_records_found_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var operation = new StandardGetInternalRecordIdsOp(new RecordFilter(), RecordNotFoundStrategy.ReturnDefault);

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_throw_InvalidOperationException___When_no_records_found_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var operation = new StandardGetInternalRecordIdsOp(new RecordFilter(), RecordNotFoundStrategy.Throw);

            // Act
            var actual = Record.Exception(() => stream.Execute(operation));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_not_return_id_of_DeprecatedIdTypes___When_record_filter_specifies_DeprecatedIdsTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", new MyObject(A.Dummy<string>(), A.Dummy<string>()));
            stream.PutWithId("id-2", new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            var operation = new StandardGetInternalRecordIdsOp(
                new RecordFilter(
                    ids: new[]
                    {
                        new StringSerializedIdentifier("id-1", typeof(string).ToRepresentation()),
                        new StringSerializedIdentifier("id-2", typeof(string).ToRepresentation()),
                    },
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() }));

            var expected = new[] { 1L };

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestById_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var operation = new StandardGetInternalRecordIdsOp(
                new RecordFilter(
                    tags: tags,
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() }),
                recordsToFilterCriteria: new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestById));

            var expected = new[] { 3L };

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_latest_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestByIdAndObjectType_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var operation = new StandardGetInternalRecordIdsOp(
                new RecordFilter(
                    tags: tags,
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() }),
                recordsToFilterCriteria: new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestByIdAndObjectType));

            var expected = new[] { 1L, 3L };

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_ids_of_records_matching_tags_according_to_TagMatchStrategy___When_RecordFilter_specifies_only_Tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB, tagC });
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagC });
            stream.PutWithId("id-5", A.Dummy<NamedResourceLocator>());

            var tagsToMatch = new[] { tagA, tagB };

            // Tags are the only filter, so no other filter narrows the records before the tags are matched.
            IReadOnlyCollection<long> GetActual(TagMatchStrategy tagMatchStrategy) => stream.Execute(
                new StandardGetInternalRecordIdsOp(
                    new RecordFilter(tags: tagsToMatch, tagMatchStrategy: tagMatchStrategy)));

            // Act
            var actualAny = GetActual(TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = GetActual(TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = GetActual(TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3 });
            actualAll.AsTest().Must().BeUnorderedEqualTo(new long[] { 2, 3 });
            actualAllAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 2 });
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_return_ids_of_records_matching_tags_according_to_TagMatchStrategy___When_records_have_duplicate_tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");

            // Tags are stored once per distinct tag, so each record matches as if its duplicates were not there.
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagA });
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagA, tagB });
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagB });

            IReadOnlyCollection<long> GetActual(IReadOnlyCollection<NamedValue<string>> tagsToMatch, TagMatchStrategy tagMatchStrategy) => stream.Execute(
                new StandardGetInternalRecordIdsOp(
                    new RecordFilter(tags: tagsToMatch, tagMatchStrategy: tagMatchStrategy)));

            // Act
            var actualAnyOfA = GetActual(new[] { tagA }, TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAllOfA = GetActual(new[] { tagA }, TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllOfAAndNoneOther = GetActual(new[] { tagA }, TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);
            var actualAnyOfAB = GetActual(new[] { tagA, tagB }, TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAllOfAB = GetActual(new[] { tagA, tagB }, TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllOfABAndNoneOther = GetActual(new[] { tagA, tagB }, TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAnyOfA.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3 });
            actualAllOfA.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3 });
            actualAllOfAAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 2 });
            actualAnyOfAB.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3, 4 });
            actualAllOfAB.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 3 });
            actualAllOfABAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 3 });
        }

        [Fact]
        public static void StandardGetInternalRecordIds___Should_treat_duplicate_query_tags_as_one_tag___When_RecordFilter_Tags_contain_duplicates()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });

            IReadOnlyCollection<long> GetActual(IReadOnlyCollection<NamedValue<string>> tagsToMatch) => stream.Execute(
                new StandardGetInternalRecordIdsOp(
                    new RecordFilter(tags: tagsToMatch, tagMatchStrategy: TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther)));

            // Act
            var actualExistingTag = GetActual(new[] { tagA, tagA });

            // tagB has never been put, so this also covers looking up a duplicated tag that does not exist yet.
            var actualNewTag = GetActual(new[] { tagB, tagB });

            // Assert
            actualExistingTag.AsTest().Must().BeUnorderedEqualTo(new long[] { 1 });
            actualNewTag.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_not_return_id_of_DeprecatedIdTypes___When_record_filter_specifies_DeprecatedIdsTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", new MyObject(A.Dummy<string>(), A.Dummy<string>()));
            stream.PutWithId("id-2", new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            var operation = new StandardGetDistinctStringSerializedIdsOp(
                new RecordFilter(
                    ids: new[]
                    {
                        new StringSerializedIdentifier("id-1", typeof(string).ToRepresentation()),
                        new StringSerializedIdentifier("id-2", typeof(string).ToRepresentation()),
                    },
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() }));

            var expected = new[] { new StringSerializedIdentifier("id-1", typeof(string).ToRepresentation()) };

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_latest_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestById_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var expected = new[]
            {
                new StringSerializedIdentifier(id3, typeof(string).ToRepresentation()),
            };

            var operation = new StandardGetDistinctStringSerializedIdsOp(
                new RecordFilter(
                    tags: tags,
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() }),
                new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestById));

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_latest_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestByIdAndObjectType_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var expected = new[]
            {
                new StringSerializedIdentifier(id1, typeof(string).ToRepresentation()),
                new StringSerializedIdentifier(id3, typeof(string).ToRepresentation()),
            };

            var operation = new StandardGetDistinctStringSerializedIdsOp(
                new RecordFilter(
                    tags: tags,
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() }),
                new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestByIdAndObjectType));

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_latest_ids_that_survive_filtering_according_to_TagMatchStrategy___When_RecordsToFilterSelectionStrategy_LatestById_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            // id-1: an older record matches every strategy, but the latest record has none of the query tags.
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagC });

            // id-2: the latest record has some of the query tags.
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagC });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });

            // id-3: the only record has exactly the query tags.
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });

            // id-4: the latest record has the query tags and another tag.
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB, tagC });

            var tagsToMatch = new[] { tagA, tagB };

            IReadOnlyCollection<StringSerializedIdentifier> GetActual(TagMatchStrategy tagMatchStrategy) => stream.Execute(
                new StandardGetDistinctStringSerializedIdsOp(
                    new RecordFilter(tags: tagsToMatch, tagMatchStrategy: tagMatchStrategy),
                    new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestById)));

            IReadOnlyCollection<StringSerializedIdentifier> ToIdentifiers(params string[] ids) => ids
                .Select(_ => new StringSerializedIdentifier(_, typeof(string).ToRepresentation()))
                .ToList();

            // Act
            var actualAny = GetActual(TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = GetActual(TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = GetActual(TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeUnorderedEqualTo(ToIdentifiers("id-2", "id-3", "id-4"));
            actualAll.AsTest().Must().BeUnorderedEqualTo(ToIdentifiers("id-3", "id-4"));
            actualAllAndNoneOther.AsTest().Must().BeUnorderedEqualTo(ToIdentifiers("id-3"));
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_latest_ids_that_survive_filtering___When_id_and_object_and_deprecated_id_types_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var expected1 = Guid.NewGuid().ToString().Replace("-", ",");
            var expected2 = Guid.NewGuid().ToString().Replace("-", ",");

            IReadOnlyCollection<string> GetActual() => stream
                .Execute(
                    new StandardGetDistinctStringSerializedIdsOp(
                        new RecordFilter(
                            idTypes: new[] { typeof(string).ToRepresentation() },
                            objectTypes: new[] { typeof(string).ToRepresentation(), },
                            deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent).ToRepresentation() })))
                .Select(_ => stream.IdSerializer.Deserialize<string>(_.StringSerializedId))
                .ToList();

            IReadOnlyCollection<string> GetActualWrongObjectType() => stream
                .Execute(
                    new StandardGetDistinctStringSerializedIdsOp(
                        new RecordFilter(
                            idTypes: new[] { typeof(string).ToRepresentation() },
                            objectTypes: new[] { typeof(long).ToRepresentation(), },
                            deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent).ToRepresentation() })))
                .Select(_ => stream.IdSerializer.Deserialize<string>(_.StringSerializedId))
                .ToList();

            IReadOnlyCollection<string> GetActualWrongIdType() => stream
                .Execute(
                    new StandardGetDistinctStringSerializedIdsOp(
                        new RecordFilter(
                            idTypes: new[] { typeof(long).ToRepresentation() },
                            objectTypes: new[] { typeof(string).ToRepresentation(), },
                            deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent).ToRepresentation() })))
                .Select(_ => stream.IdSerializer.Deserialize<string>(_.StringSerializedId))
                .ToList();

            // Act, Assert
            stream.PutWithIdAndReturnInternalRecordId(expected1, A.Dummy<string>());
            var actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1 });

            stream.PutWithIdAndReturnInternalRecordId(expected1, A.Dummy<string>());
            actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1 });

            stream.PutWithIdAndReturnInternalRecordId(expected2, A.Dummy<short>());
            actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1 });

            stream.PutWithIdAndReturnInternalRecordId(expected2, A.Dummy<string>());
            actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1, expected2 });

            stream.PutWithIdAndReturnInternalRecordId(expected2, new IdDeprecatedEvent(DateTime.UtcNow));
            actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1 });

            stream.PutWithIdAndReturnInternalRecordId(expected2, A.Dummy<string>());
            actual = GetActual();
            actual.MustForTest().BeUnorderedEqualTo(new[] { expected1, expected2 });

            actual = GetActualWrongIdType();
            actual.MustForTest().BeEmptyEnumerable();

            actual = GetActualWrongObjectType();
            actual.MustForTest().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_distinct_ids_of_records_matching_id_and_object_types___When_RecordFilter_specifies_IdTypes_and_ObjectTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            for (var idx = 0; idx < 2; idx++)
            {
                stream.PutWithId<int?, MyObject>(null, A.Dummy<MyObject>());
                stream.PutWithId("id-1", A.Dummy<MyObject>());
                stream.PutWithId("id-2", A.Dummy<MyObject>());
                stream.PutWithId("id-3", A.Dummy<string>());
            }

            IReadOnlyCollection<string> GetActual(RecordFilter recordFilter) => stream
                .Execute(new StandardGetDistinctStringSerializedIdsOp(recordFilter))
                .Select(_ => _.StringSerializedId)
                .ToList();

            string Serialize(string id) => stream.IdSerializer.SerializeToString(id);

            // Act
            var actualAll = GetActual(new RecordFilter());
            var actualObjectType = GetActual(new RecordFilter(objectTypes: new[] { typeof(MyObject).ToRepresentation() }));
            var actualIdType = GetActual(new RecordFilter(idTypes: new[] { typeof(string).ToRepresentation() }));
            var actualIdTypeAndObjectType = GetActual(new RecordFilter(idTypes: new[] { typeof(string).ToRepresentation() }, objectTypes: new[] { typeof(MyObject).ToRepresentation() }));

            // Assert
            actualAll.AsTest().Must().BeUnorderedEqualTo(new[] { null, Serialize("id-1"), Serialize("id-2"), Serialize("id-3") });
            actualObjectType.AsTest().Must().BeUnorderedEqualTo(new[] { null, Serialize("id-1"), Serialize("id-2") });
            actualIdType.AsTest().Must().BeUnorderedEqualTo(new[] { Serialize("id-1"), Serialize("id-2"), Serialize("id-3") });
            actualIdTypeAndObjectType.AsTest().Must().BeUnorderedEqualTo(new[] { Serialize("id-1"), Serialize("id-2") });
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_distinct_ids_of_records_matching_tags___When_RecordFilter_specifies_Tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagOne = new NamedValue<string>("tag", "one");
            var tagTwo = new NamedValue<string>("tag", "two");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagOne });
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagOne });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagTwo });

            IReadOnlyCollection<string> GetActual(RecordFilter recordFilter) => stream
                .Execute(new StandardGetDistinctStringSerializedIdsOp(recordFilter))
                .Select(_ => _.StringSerializedId)
                .ToList();

            // Act
            var actualMatchingTag = GetActual(new RecordFilter(tags: new[] { tagOne }));
            var actualWrongTagValue = GetActual(new RecordFilter(tags: new[] { new NamedValue<string>("tag", "monkey") }));
            var actualWrongTagName = GetActual(new RecordFilter(tags: new[] { new NamedValue<string>("monkey", "one") }));
            var actualMatchingTagWrongIdType = GetActual(new RecordFilter(idTypes: new[] { typeof(int).ToRepresentation() }, tags: new[] { tagOne }));
            var actualMatchingTagWrongObjectType = GetActual(new RecordFilter(objectTypes: new[] { typeof(MyObject).ToRepresentation() }, tags: new[] { tagOne }));

            // Assert
            actualMatchingTag.AsTest().Must().BeUnorderedEqualTo(new[] { stream.IdSerializer.SerializeToString("id-1") });
            actualWrongTagValue.AsTest().Must().BeEmptyEnumerable();
            actualWrongTagName.AsTest().Must().BeEmptyEnumerable();
            actualMatchingTagWrongIdType.AsTest().Must().BeEmptyEnumerable();
            actualMatchingTagWrongObjectType.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_each_matching_id_once___When_ids_have_records_of_multiple_object_types()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var idsWithBothTypes = new[] { "id-1", "id-2", "id-3" };

            foreach (var id in idsWithBothTypes)
            {
                stream.PutWithId(id, A.Dummy<short>());
                stream.PutWithId(id, A.Dummy<long>());
            }

            stream.PutWithId("id-4", A.Dummy<long>());

            IReadOnlyCollection<string> GetActual(RecordFilter recordFilter) => stream
                .Execute(new StandardGetDistinctStringSerializedIdsOp(recordFilter))
                .Select(_ => _.StringSerializedId)
                .ToList();

            // Act
            var actualAll = GetActual(new RecordFilter());
            var actualShort = GetActual(new RecordFilter(objectTypes: new[] { typeof(short).ToRepresentation() }));

            // Assert
            actualAll.AsTest().Must().BeUnorderedEqualTo(new[] { "id-1", "id-2", "id-3", "id-4" }.Select(_ => stream.IdSerializer.SerializeToString(_)).ToList());
            actualShort.AsTest().Must().BeUnorderedEqualTo(idsWithBothTypes.Select(_ => stream.IdSerializer.SerializeToString(_)).ToList());
        }

        [Fact]
        public static void StandardGetDistinctStringSerializedIds___Should_return_empty_collection___When_stream_has_no_records()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // Act
            var actual = stream.Execute(new StandardGetDistinctStringSerializedIdsOp(new RecordFilter()));

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetLatestRecord___Should_return_latest_object___When_some_objects_in_stream_have_been_deprecated()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut1 = A.Dummy<MyObject>();
            var objectToPut2 = A.Dummy<MyObject>();

            stream.PutWithId(objectToPut2.Id, objectToPut2);
            stream.PutWithId(objectToPut1.Id, objectToPut1);
            stream.PutWithId(objectToPut1.Id, new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            // Act
            var actual = stream.Execute(
                new StandardGetLatestRecordOp(
                    new RecordFilter(
                        objectTypes: new[] { typeof(MyObject).ToRepresentation() },
                        deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() })));

            // Assert
            actual.AsTest().Must().NotBeNull();
            actual.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<MyObject>(stream.SerializerFactory).Id.Must().BeEqualTo(objectToPut2.Id);
        }

        [Fact]
        public static void StandardGetLatestRecord___Should_return_latest_record_whose_object_type_is_not_in_DepreciatedIdTypes___When_object_type_of_latest_record_in_stream_is_contained_within_record_filter_DeprecatedIdsTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", new MyObject(A.Dummy<string>(), A.Dummy<string>()));
            stream.PutWithId("id-2", new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            var operation = new StandardGetLatestRecordOp(
                new RecordFilter(
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() }));

            var expectedStreamRecord = stream.GetLatestRecordById("id-1");
            var expectedMetadata = expectedStreamRecord.Metadata;

            var expected = new StreamRecord(
                expectedStreamRecord.InternalRecordId,
                new StreamRecordMetadata(
                    stream.IdSerializer.SerializeToString(expectedMetadata.Id),
                    stream.DefaultSerializerRepresentation,
                    expectedMetadata.TypeRepresentationOfId,
                    expectedMetadata.TypeRepresentationOfObject,
                    expectedMetadata.Tags,
                    expectedMetadata.TimestampUtc,
                    expectedMetadata.ObjectTimestampUtc),
                expectedStreamRecord.Payload);

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void StandardGetLatestStringSerializedObject___Should_return_latest_string_serialized_object_whose_type_is_not_in_DepreciatedIdTypes___When_object_type_of_latest_record_in_stream_is_contained_within_record_filter_DeprecatedIdsTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", new MyObject(A.Dummy<string>(), A.Dummy<string>()));
            stream.PutWithId("id-2", new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            var operation = new StandardGetLatestStringSerializedObjectOp(
                new RecordFilter(
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() }));

            var expected = stream.GetLatestStringSerializedObjectById("id-1");

            // Act
            var actual = stream.Execute(operation);

            // Assert
            actual.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_handle_record_with_null_payload___When_null_object_was_put()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId<string, MyObject>("id-1", null, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);

            // Act
            var actualFirstAttempt = stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter()));

            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(actualFirstAttempt.RecordToHandle.InternalRecordId, concern));

            var actualSecondAttempt = stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter()));

            // Assert
            actualFirstAttempt.RecordToHandle.AsTest().Must().NotBeNull();
            actualFirstAttempt.RecordToHandle.GetDescribedSerialization().DeserializePayloadUsingSpecificFactory<MyObject>(stream.SerializerFactory).AsTest().Must().BeNull();
            actualSecondAttempt.RecordToHandle.AsTest().Must().BeNull();
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_claim_oldest_available_record_and_set_its_status_to_Running___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualFirst = TryHandle(stream, concern);
            var actualSecond = TryHandle(stream, concern);
            var actualThird = TryHandle(stream, concern);

            // Assert
            actualFirst.RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(1L);
            actualSecond.RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            actualThird.RecordToHandle.AsTest().Must().BeNull();
            actualThird.IsBlocked.AsTest().Must().BeFalse();

            GetHandlingStatus(stream, concern, 1).AsTest().Must().BeEqualTo(HandlingStatus.Running);
            GetHandlingStatus(stream, concern, 2).AsTest().Must().BeEqualTo(HandlingStatus.Running);
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_handle_records_independently_for_each_concern___When_called_with_different_concerns()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern1 = "test-concern-1";
            var concern2 = "test-concern-2";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern1).RecordToHandle.InternalRecordId;
            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern1));

            // Act
            var actualConcern1 = TryHandle(stream, concern1);
            var actualConcern2 = TryHandle(stream, concern2);

            // Assert
            actualConcern1.RecordToHandle.AsTest().Must().BeNull();
            actualConcern2.RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(internalRecordId);

            GetHandlingStatus(stream, concern1, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Completed);
            GetHandlingStatus(stream, concern2, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Running);
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_tag_the_Running_handling_entry_with_the_specified_tags___When_tags_are_specified_and_InheritRecordTags_is_false()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";
            var recordTags = new[] { new NamedValue<string>("record-tag", "record-value") };
            var handlingTags = new[] { new NamedValue<string>("handling-tag", "handling-value") };

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: recordTags);

            // Act
            stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter(), tags: handlingTags));

            // Assert
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).Single(_ => _.Status == HandlingStatus.Running);
            actual.Tags.ToList().AsTest().Must().BeUnorderedEqualTo(handlingTags);
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_tag_the_Running_handling_entry_with_the_specified_tags_and_the_record_tags___When_InheritRecordTags_is_true()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";
            var recordTags = new[] { new NamedValue<string>("record-tag", "record-value") };
            var handlingTags = new[] { new NamedValue<string>("handling-tag", "handling-value") };

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: recordTags);

            // Act
            stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter(), inheritRecordTags: true, tags: handlingTags));

            // Assert
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).Single(_ => _.Status == HandlingStatus.Running);
            actual.Tags.ToList().AsTest().Must().BeUnorderedEqualTo(handlingTags.Concat(recordTags).ToList());
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_tag_the_Running_handling_entry_with_each_distinct_tag_once___When_tags_contain_duplicates()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            // The handling tag has not been put before, so the duplicates are a new tag.
            var handlingTag = new NamedValue<string>("handling-tag", "handling-value");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            // Act
            stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter(), tags: new[] { handlingTag, handlingTag }));

            // Assert
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).Single(_ => _.Status == HandlingStatus.Running);
            actual.Tags.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { handlingTag });
        }

        [Fact]
        public static void CompleteRunningHandleRecord___Should_tag_the_Completed_handling_entry_with_each_distinct_tag_once___When_tags_contain_duplicates()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            // The handling tag has not been put before, so the duplicates are a new tag.
            var handlingTag = new NamedValue<string>("handling-tag", "handling-value");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern, tags: new[] { handlingTag, handlingTag }));

            // Assert
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(internalRecordId, concern)).Single(_ => _.Status == HandlingStatus.Completed);
            actual.Tags.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { handlingTag });
        }

        [Fact]
        public static void DisableHandlingForStream___Should_tag_the_DisabledForStream_handling_entry_with_each_distinct_tag_once___When_tags_contain_duplicates()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // The handling tag has not been put before, so the duplicates are a new tag.
            var handlingTag = new NamedValue<string>("handling-tag", "handling-value");

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new DisableHandlingForStreamOp("disable", tags: new[] { handlingTag, handlingTag }));

            // Assert
            var actual = stream
                .Execute(new StandardGetHandlingHistoryOp(Concerns.GlobalBlockingRecordId, Concerns.StreamHandlingDisabledConcern))
                .Single(_ => _.Status == HandlingStatus.DisabledForStream);

            actual.Tags.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { handlingTag });
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_not_tag_the_Running_handling_entry_with_the_RecordFilter_tags___When_tags_are_not_specified_and_InheritRecordTags_is_false()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";
            var recordTags = new[] { new NamedValue<string>("record-tag", "record-value") };

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: recordTags);

            // Act
            stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter(tags: recordTags)));

            // Assert
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).Single(_ => _.Status == HandlingStatus.Running);
            (actual.Tags ?? new NamedValue<string>[0]).AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardTryHandleRecord___Should_handle_only_records_matching_tags_according_to_TagMatchStrategy___When_RecordFilter_specifies_Tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagB });
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagC });
            stream.PutWithId("id-5", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-6", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB, tagC });

            var tagsToMatch = new[] { tagA, tagB };

            // Each strategy uses its own concern so that handling under one strategy does not affect the others.
            // The number of attempts is bounded so that a defect cannot loop forever.
            IReadOnlyList<long> HandleAll(string concern, TagMatchStrategy tagMatchStrategy)
            {
                var result = new List<long>();

                for (var attempt = 0; attempt < 10; attempt++)
                {
                    var tryHandleResult = stream.Execute(
                        new StandardTryHandleRecordOp(
                            concern,
                            new RecordFilter(tags: tagsToMatch, tagMatchStrategy: tagMatchStrategy)));

                    if (tryHandleResult.RecordToHandle == null)
                    {
                        break;
                    }

                    result.Add(tryHandleResult.RecordToHandle.InternalRecordId);
                }

                return result;
            }

            // Act
            var actualAny = HandleAll("concern-any", TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = HandleAll("concern-all", TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = HandleAll("concern-all-and-none-other", TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeEqualTo((IReadOnlyList<long>)new long[] { 1, 2, 3, 6 });
            actualAll.AsTest().Must().BeEqualTo((IReadOnlyList<long>)new long[] { 3, 6 });
            actualAllAndNoneOther.AsTest().Must().BeEqualTo((IReadOnlyList<long>)new long[] { 3 });
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_return_AvailableByDefault___When_record_has_never_been_handled()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            // Act
            var actual = GetHandlingStatus(stream, "test-concern", 1);

            // Assert
            actual.AsTest().Must().BeEqualTo(HandlingStatus.AvailableByDefault);
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_return_statuses_of_records_matching_RecordFilter_and_HandlingFilter___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";
            var tag = new NamedValue<string>("tag", "value");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tag });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tag });
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>());

            TryHandle(stream, concern);

            // Act
            var actualByTag = stream.Execute(new StandardGetHandlingStatusOp(concern, new RecordFilter(tags: new[] { tag }), new HandlingFilter()));
            var actualRunning = stream.Execute(new StandardGetHandlingStatusOp(concern, new RecordFilter(), new HandlingFilter(new[] { HandlingStatus.Running })));
            var actualAvailableByDefault = stream.Execute(new StandardGetHandlingStatusOp(concern, new RecordFilter(), new HandlingFilter(new[] { HandlingStatus.AvailableByDefault })));

            // Assert
            actualByTag.Keys.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { 1L, 2L });
            actualByTag[1].AsTest().Must().BeEqualTo(HandlingStatus.Running);
            actualByTag[2].AsTest().Must().BeEqualTo(HandlingStatus.AvailableByDefault);

            actualRunning.Keys.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { 1L });
            actualAvailableByDefault.Keys.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { 2L, 3L });
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_return_the_latest_status_of_only_those_records_having_a_handling_entry_with_the_HandlingFilter_tags___When_HandlingFilter_specifies_tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";
            var handlingTags = new[] { new NamedValue<string>("handling-tag", "handling-value") };

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>());

            stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter(), tags: handlingTags));
            TryHandle(stream, concern);

            var operation = new StandardGetHandlingStatusOp(concern, new RecordFilter(), new HandlingFilter(tags: handlingTags));

            // Act
            var actualWhileRunning = stream.Execute(operation);

            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(1, concern));

            var actualAfterCompleted = stream.Execute(operation);

            // Assert
            actualWhileRunning.Keys.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { 1L });
            actualWhileRunning[1].AsTest().Must().BeEqualTo(HandlingStatus.Running);

            // The Completed entry is not tagged, but the record still has an earlier handling entry with the tags.
            actualAfterCompleted.Keys.ToList().AsTest().Must().BeUnorderedEqualTo(new[] { 1L });
            actualAfterCompleted[1].AsTest().Must().BeEqualTo(HandlingStatus.Completed);
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_return_statuses_of_only_those_records_having_a_handling_entry_whose_tags_match_according_to_TagMatchStrategy___When_HandlingFilter_specifies_tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            for (var idx = 1; idx <= 8; idx++)
            {
                stream.PutWithId("id-" + idx.ToStringInvariantPreferred(), A.Dummy<NamedResourceLocator>());
            }

            void HandleWithTags(long internalRecordId, params NamedValue<string>[] tags) => stream.Execute(
                new StandardTryHandleRecordOp(concern, new RecordFilter(internalRecordIds: new[] { internalRecordId }), tags: tags));

            HandleWithTags(1, tagA);
            HandleWithTags(2, tagB);
            HandleWithTags(3, tagA, tagB);
            HandleWithTags(4, tagC);

            // Record 5 is never handled.
            HandleWithTags(6, tagA, tagB, tagC);

            // Record 7 has both query tags, but on different handling entries.
            HandleWithTags(7, tagA);
            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(7, concern, tags: new[] { tagB }));

            // Record 8 has a handling entry with exactly the query tags and another handling entry with a different tag.
            HandleWithTags(8, tagA, tagB);
            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(8, concern, tags: new[] { tagC }));

            var handlingTagsToMatch = new[] { tagA, tagB };

            IReadOnlyCollection<long> GetActual(RecordFilter recordFilter, TagMatchStrategy tagMatchStrategy) => stream.Execute(
                    new StandardGetHandlingStatusOp(
                        concern,
                        recordFilter,
                        new HandlingFilter(tags: handlingTagsToMatch, tagMatchStrategy: tagMatchStrategy)))
                .Keys
                .ToList();

            // With no record filter, the handling tags are the only filter.
            var noRecordFilter = new RecordFilter();

            // With a record filter, the handling tags narrow the records that the record filter selected.
            var someRecordsFilter = new RecordFilter(internalRecordIds: new long[] { 2, 3, 7 });

            // Act
            var actualAny = GetActual(noRecordFilter, TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = GetActual(noRecordFilter, TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = GetActual(noRecordFilter, TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            var actualAnyOfSomeRecords = GetActual(someRecordsFilter, TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAllOfSomeRecords = GetActual(someRecordsFilter, TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOtherOfSomeRecords = GetActual(someRecordsFilter, TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3, 6, 7, 8 });
            actualAll.AsTest().Must().BeUnorderedEqualTo(new long[] { 3, 6, 8 });
            actualAllAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 3, 8 });

            actualAnyOfSomeRecords.AsTest().Must().BeUnorderedEqualTo(new long[] { 2, 3, 7 });
            actualAllOfSomeRecords.AsTest().Must().BeUnorderedEqualTo(new long[] { 3 });
            actualAllAndNoneOtherOfSomeRecords.AsTest().Must().BeUnorderedEqualTo(new long[] { 3 });
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_apply_RecordFilter_TagMatchStrategy_to_record_tags_and_HandlingFilter_TagMatchStrategy_to_handling_tags___When_both_specify_tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            var recordTagX = new NamedValue<string>("record-tag-x", "value-x");
            var recordTagY = new NamedValue<string>("record-tag-y", "value-y");
            var recordTagZ = new NamedValue<string>("record-tag-z", "value-z");

            var handlingTagA = new NamedValue<string>("handling-tag-a", "value-a");
            var handlingTagB = new NamedValue<string>("handling-tag-b", "value-b");
            var handlingTagC = new NamedValue<string>("handling-tag-c", "value-c");

            void PutAndHandle(long internalRecordId, NamedValue<string>[] recordTags, NamedValue<string>[] handlingTags)
            {
                stream.PutWithId("id-" + internalRecordId, A.Dummy<NamedResourceLocator>(), tags: recordTags);

                stream.Execute(
                    new StandardTryHandleRecordOp(concern, new RecordFilter(internalRecordIds: new[] { internalRecordId }), tags: handlingTags));
            }

            PutAndHandle(1, new[] { recordTagX }, new[] { handlingTagA, handlingTagB });
            PutAndHandle(2, new[] { recordTagY }, new[] { handlingTagA, handlingTagB });
            PutAndHandle(3, new[] { recordTagX, recordTagY }, new[] { handlingTagA, handlingTagB, handlingTagC });
            PutAndHandle(4, new[] { recordTagZ }, new[] { handlingTagA, handlingTagB });
            PutAndHandle(5, new[] { recordTagX }, new[] { handlingTagA });

            var recordTagsToMatch = new[] { recordTagX, recordTagY };
            var handlingTagsToMatch = new[] { handlingTagA, handlingTagB };

            // The two strategies differ in each call so that applying either strategy to the other's tags gives a different result.
            IReadOnlyCollection<long> GetActual(TagMatchStrategy recordTagMatchStrategy, TagMatchStrategy handlingTagMatchStrategy) => stream.Execute(
                    new StandardGetHandlingStatusOp(
                        concern,
                        new RecordFilter(tags: recordTagsToMatch, tagMatchStrategy: recordTagMatchStrategy),
                        new HandlingFilter(tags: handlingTagsToMatch, tagMatchStrategy: handlingTagMatchStrategy)))
                .Keys
                .ToList();

            // Act
            var actualRecordAnyHandlingAllAndNoneOther = GetActual(TagMatchStrategy.RecordContainsAnyQueryTag, TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);
            var actualRecordAllAndNoneOtherHandlingAny = GetActual(TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther, TagMatchStrategy.RecordContainsAnyQueryTag);

            // Assert

            // Record tags (any of X, Y): 1, 2, 3, 5.  Handling tags (exactly A, B): 1, 2, 4.
            actualRecordAnyHandlingAllAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2 });

            // Record tags (exactly X, Y): 3.  Handling tags (any of A, B): 1, 2, 3, 4, 5.
            actualRecordAllAndNoneOtherHandlingAny.AsTest().Must().BeUnorderedEqualTo(new long[] { 3 });
        }

        [Fact]
        public static void StandardGetHandlingStatus___Should_return_statuses_of_only_records_matching_tags_according_to_TagMatchStrategy___When_RecordFilter_specifies_Tags()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: new[] { tagB });
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB });
            stream.PutWithId("id-4", A.Dummy<NamedResourceLocator>(), tags: new[] { tagC });
            stream.PutWithId("id-5", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-6", A.Dummy<NamedResourceLocator>(), tags: new[] { tagA, tagB, tagC });

            var tagsToMatch = new[] { tagA, tagB };

            IReadOnlyCollection<long> GetActual(TagMatchStrategy tagMatchStrategy) => stream.Execute(
                    new StandardGetHandlingStatusOp(
                        concern,
                        new RecordFilter(tags: tagsToMatch, tagMatchStrategy: tagMatchStrategy),
                        new HandlingFilter()))
                .Keys
                .ToList();

            // Act
            var actualAny = GetActual(TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = GetActual(TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = GetActual(TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeUnorderedEqualTo(new long[] { 1, 2, 3, 6 });
            actualAll.AsTest().Must().BeUnorderedEqualTo(new long[] { 3, 6 });
            actualAllAndNoneOther.AsTest().Must().BeUnorderedEqualTo(new long[] { 3 });
        }

        [Fact]
        public static void StandardGetHandlingHistory___Should_return_empty_collection___When_record_has_never_been_handled()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            // Act
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(1, "test-concern"));

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void StandardGetHandlingHistory___Should_return_an_entry_for_each_status_change_plus_AvailableByDefault___When_record_has_been_handled()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();
            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;
            handlingProtocols.Execute(new CancelRunningHandleRecordOp(internalRecordId, concern, "cancel"));
            TryHandle(stream, concern);
            handlingProtocols.Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern));

            // Act
            var actual = stream.Execute(new StandardGetHandlingHistoryOp(internalRecordId, concern));

            // Assert
            actual.Select(_ => _.Status).ToList().AsTest().Must().BeUnorderedEqualTo(new[]
            {
                HandlingStatus.AvailableByDefault,
                HandlingStatus.Running,
                HandlingStatus.AvailableAfterExternalCancellation,
                HandlingStatus.Running,
                HandlingStatus.Completed,
            });

            actual.Select(_ => _.InternalRecordId).Distinct().ToList().AsTest().Must().BeUnorderedEqualTo(new[] { internalRecordId });
        }

        [Fact]
        public static void CancelRunningHandleRecord___Should_make_record_available_to_be_handled_again___When_record_is_Running()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new CancelRunningHandleRecordOp(internalRecordId, concern, "cancel"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.AvailableAfterExternalCancellation);
            TryHandle(stream, concern).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(internalRecordId);
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Running);
        }

        [Fact]
        public static void SelfCancelRunningHandleRecord___Should_make_record_available_to_be_handled_again___When_record_is_Running()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new SelfCancelRunningHandleRecordOp(internalRecordId, concern, "self-cancel"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.AvailableAfterSelfCancellation);
            TryHandle(stream, concern).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(internalRecordId);
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Running);
        }

        [Fact]
        public static void CompleteRunningHandleRecord___Should_set_status_to_Completed_and_not_handle_record_again___When_record_is_Running()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Completed);
            TryHandle(stream, concern).RecordToHandle.AsTest().Must().BeNull();
        }

        [Fact]
        public static void CompleteRunningHandleRecord___Should_complete_record_but_not_allow_new_handling___When_stream_handling_is_disabled()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();
            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            handlingProtocols.Execute(new DisableHandlingForStreamOp("disable"));

            // Act
            var actualWhileDisabled = TryHandle(stream, concern);
            handlingProtocols.Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern));
            handlingProtocols.Execute(new EnableHandlingForStreamOp("enable"));
            var actualAfterEnabled = TryHandle(stream, concern);

            // Assert
            actualWhileDisabled.RecordToHandle.AsTest().Must().BeNull();
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Completed);
            actualAfterEnabled.RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(2L);
        }

        [Fact]
        public static void ResetCompletedHandleRecord___Should_make_record_available_to_be_handled_again___When_record_is_Completed()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();
            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;
            handlingProtocols.Execute(new CompleteRunningHandleRecordOp(internalRecordId, concern));

            // Act
            handlingProtocols.Execute(new ResetCompletedHandleRecordOp(internalRecordId, concern, "reset"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.AvailableAfterCompletion);
            TryHandle(stream, concern).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(internalRecordId);
        }

        [Fact]
        public static void FailRunningHandleRecord___Should_set_status_to_Failed_and_not_handle_record_again___When_record_is_Running()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new FailRunningHandleRecordOp(internalRecordId, concern, "fail"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.Failed);
            TryHandle(stream, concern).RecordToHandle.AsTest().Must().BeNull();
        }

        [Fact]
        public static void ResetFailedHandleRecord___Should_make_record_available_to_be_handled_again___When_record_is_Failed()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();
            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;
            handlingProtocols.Execute(new FailRunningHandleRecordOp(internalRecordId, concern, "fail"));

            // Act
            handlingProtocols.Execute(new ResetFailedHandleRecordOp(internalRecordId, concern, "reset"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.AvailableAfterFailure);
            TryHandle(stream, concern).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(internalRecordId);
        }

        [Fact]
        public static void ArchiveFailureToHandleRecord___Should_set_status_to_ArchivedAfterFailure_and_not_handle_record_again___When_record_is_Failed()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();
            var internalRecordId = TryHandle(stream, concern).RecordToHandle.InternalRecordId;
            handlingProtocols.Execute(new FailRunningHandleRecordOp(internalRecordId, concern, "fail"));

            // Act
            handlingProtocols.Execute(new ArchiveFailureToHandleRecordOp(internalRecordId, concern, "archive"));

            // Assert
            GetHandlingStatus(stream, concern, internalRecordId).AsTest().Must().BeEqualTo(HandlingStatus.ArchivedAfterFailure);
            TryHandle(stream, concern).RecordToHandle.AsTest().Must().BeNull();
        }

        [Fact]
        public static void DisableHandlingForStream___Should_block_all_handling_until_handling_is_enabled___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var handlingProtocols = stream.GetStreamRecordHandlingProtocols();

            // Act
            handlingProtocols.Execute(new DisableHandlingForStreamOp("disable"));
            var actualIsDisabledAfterDisable = stream.IsRecordHandlingDisabled();
            var actualWhileDisabled = TryHandle(stream, concern);

            handlingProtocols.Execute(new EnableHandlingForStreamOp("enable"));
            var actualIsDisabledAfterEnable = stream.IsRecordHandlingDisabled();
            var actualAfterEnabled = TryHandle(stream, concern);

            // Assert
            actualIsDisabledAfterDisable.AsTest().Must().BeTrue();
            actualWhileDisabled.RecordToHandle.AsTest().Must().BeNull();
            actualWhileDisabled.IsBlocked.AsTest().Must().BeTrue();

            actualIsDisabledAfterEnable.AsTest().Must().BeFalse();
            actualAfterEnabled.RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(1L);
        }

        [Fact]
        public static void DisableHandlingForRecord___Should_block_handling_of_the_record_for_all_concerns___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern1 = "test-concern-1";
            var concern2 = "test-concern-2";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            stream.GetStreamRecordHandlingProtocols().Execute(new DisableHandlingForRecordOp(1, "disable"));

            // Assert
            GetHandlingStatus(stream, concern1, 1).AsTest().Must().BeEqualTo(HandlingStatus.DisabledForRecord);
            GetHandlingStatus(stream, concern2, 1).AsTest().Must().BeEqualTo(HandlingStatus.DisabledForRecord);
            GetHandlingStatus(stream, concern1, 2).AsTest().Must().BeEqualTo(HandlingStatus.AvailableByDefault);

            TryHandle(stream, concern1).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            TryHandle(stream, concern2).RecordToHandle.InternalRecordId.AsTest().Must().BeEqualTo(2L);
        }

        [Fact]
        public static void DoesAnyExistById_TId___Should_return_true_only_when_a_record_matching_the_id_and_specified_object_type_exists___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<MyObject>());

            // Act
            var actualAnyType = stream.DoesAnyExistById(id);
            var actualMatchingType = stream.DoesAnyExistById(id, typeof(NamedResourceLocator).ToRepresentation());
            var actualOtherType = stream.DoesAnyExistById(id, typeof(MyObject).ToRepresentation());
            var actualOtherId = stream.DoesAnyExistById("id-3");

            // Assert
            actualAnyType.AsTest().Must().BeTrue();
            actualMatchingType.AsTest().Must().BeTrue();
            actualOtherType.AsTest().Must().BeFalse();
            actualOtherId.AsTest().Must().BeFalse();
        }

        [Fact]
        public static void DoesAnyExistById_TId___Should_return_true_only_when_a_record_with_matching_tags_exists___When_tagsToMatch_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var tag1 = new NamedValue<string>("tag-1", "value-1");
            var tag2 = new NamedValue<string>("tag-2", "value-2");

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), tags: new[] { tag1 });

            // Act
            var actualMatchingTag = stream.DoesAnyExistById(id, tagsToMatch: new[] { tag1 });
            var actualNonMatchingTag = stream.DoesAnyExistById(id, tagsToMatch: new[] { tag2 });

            // Assert
            actualMatchingTag.AsTest().Must().BeTrue();
            actualNonMatchingTag.AsTest().Must().BeFalse();
        }

        [Fact]
        public static void DoesAnyExistById_TId___Should_reflect_deprecation_state___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var deprecatedIdTypes = new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() };

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));

            // Act
            var actualIgnoringDeprecation = stream.DoesAnyExistById(id);
            var actualAfterDeprecation = stream.DoesAnyExistById(id, deprecatedIdTypes: deprecatedIdTypes);

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            var actualAfterPutAgain = stream.DoesAnyExistById(id, deprecatedIdTypes: deprecatedIdTypes);

            // Assert
            actualIgnoringDeprecation.AsTest().Must().BeTrue();
            actualAfterDeprecation.AsTest().Must().BeFalse();
            actualAfterPutAgain.AsTest().Must().BeTrue();
        }

        [Fact]
        public static void DoesAnyExistById_TId_TObject___Should_return_true_only_when_a_record_with_the_id_and_object_type_TObject_exists___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualMatchingType = stream.DoesAnyExistById<string, MyObject>(id);
            var actualOtherType = stream.DoesAnyExistById<string, NamedResourceLocator>(id);
            var actualOtherId = stream.DoesAnyExistById<string, MyObject>("id-3");

            // Assert
            actualMatchingType.AsTest().Must().BeTrue();
            actualOtherType.AsTest().Must().BeFalse();
            actualOtherId.AsTest().Must().BeFalse();
        }

        [Fact]
        public static void GetAllObjects_TObject___Should_return_all_object_of_the_specified_type___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();

            stream.Put(object1);
            stream.Put(object2);
            stream.Put(A.Dummy<string>());
            stream.Put(A.Dummy<NullResourceLocator>());

            var expected = new[] { object2, object1 };

            // Act
            var actual = stream.GetAllObjects<NamedResourceLocator>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetAllObjects_TObject___Should_return_null_elements_for_null_objects___When_some_objects_of_type_TObject_are_null()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object3 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId("id-1", object1);
            stream.PutWithId<string, NamedResourceLocator>("id-2", null, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);
            stream.PutWithId("id-3", object3);

            // Act
            var actual = stream.GetAllObjects<NamedResourceLocator>();

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(new[] { object1, null, object3 });
        }

        [Fact]
        public static void GetAllObjectsById_TId_TObject___Should_return_all_object_of_the_specified_type_having_the_specified_id___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = A.Dummy<string>();
            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(id1, object1);
            stream.PutWithId(A.Dummy<string>(), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, object2);
            stream.PutWithId(A.Dummy<string>(), A.Dummy<string>());
            stream.PutWithId(id1, A.Dummy<NullResourceLocator>());
            stream.PutWithId(A.Dummy<string>(), object1);

            var expected = new[] { object2, object1 };

            // Act
            var actual = stream.GetAllObjectsById<string, NamedResourceLocator>(id1, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetAllObjectsById_TId_TObject___Should_get_all_matching_objects___When_TObject_is_base_class_type_and_TypeSelectionStrategy_is_UseDeclaredType()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = A.Dummy<string>();

            var expected = A.Dummy<MyDerivedClass2>();

            stream.PutWithId<string, MyBaseClass>(id, A.Dummy<MyDerivedClass1>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundByIdAndType, recordRetentionCount: 0, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);
            stream.PutWithId<string, MyBaseClass>(id, expected, existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundByIdAndType, recordRetentionCount: 0, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);

            // Act
            var actual = stream.GetAllObjectsById<string, MyBaseClass>(id);

            // Assert
            actual.AsTest().Must().HaveCount(1);
            var actualBaseClass = actual.Single();
            actualBaseClass.AsTest().Must().BeOfType<MyDerivedClass2>();
            var actualDerivedClass = (MyDerivedClass2)actualBaseClass;
            actualDerivedClass.Id.Must().BeEqualTo(expected.Id);
            actualDerivedClass.Name.Must().BeEqualTo(expected.Name);
            actualDerivedClass.Derived2Property.Must().BeEqualTo(expected.Derived2Property);
        }

        [Fact]
        public static void GetAllRecords_TObject___Should_return_all_records_of_the_specified_object_type___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();

            stream.Put(object1);
            stream.Put(object2);
            stream.Put(A.Dummy<string>());
            stream.Put(A.Dummy<NullResourceLocator>());

            var expected = new[]
            {
                object2,
                object1,
            };

            // Act
            var actual = stream
                .GetAllRecords<NamedResourceLocator>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending)
                .Select(_ => _.Payload)
                .ToList();

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetAllRecords_TObject___Should_return_records_matching_tags_according_to_TagMatchStrategy___When_tagsToMatch_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagC = new NamedValue<string>("tag-c", "value-c");

            var objectWithA = A.Dummy<NamedResourceLocator>();
            var objectWithAB = A.Dummy<NamedResourceLocator>();
            var objectWithABC = A.Dummy<NamedResourceLocator>();
            var objectWithC = A.Dummy<NamedResourceLocator>();

            stream.Put(objectWithA, tags: new[] { tagA });
            stream.Put(objectWithAB, tags: new[] { tagA, tagB });
            stream.Put(objectWithABC, tags: new[] { tagA, tagB, tagC });
            stream.Put(objectWithC, tags: new[] { tagC });
            stream.Put(A.Dummy<NamedResourceLocator>());

            var tagsToMatch = new[] { tagA, tagB };

            IReadOnlyList<NamedResourceLocator> GetActual(TagMatchStrategy tagMatchStrategy) => stream
                .GetAllRecords<NamedResourceLocator>(tagsToMatch: tagsToMatch, tagMatchStrategy: tagMatchStrategy)
                .Select(_ => _.Payload)
                .ToList();

            // Act
            var actualAny = GetActual(TagMatchStrategy.RecordContainsAnyQueryTag);
            var actualAll = GetActual(TagMatchStrategy.RecordContainsAllQueryTags);
            var actualAllAndNoneOther = GetActual(TagMatchStrategy.RecordContainsAllQueryTagsAndNoneOther);

            // Assert
            actualAny.AsTest().Must().BeSequenceEqualTo(new[] { objectWithA, objectWithAB, objectWithABC });
            actualAll.AsTest().Must().BeSequenceEqualTo(new[] { objectWithAB, objectWithABC });
            actualAllAndNoneOther.AsTest().Must().BeSequenceEqualTo(new[] { objectWithAB });
        }

        [Fact]
        public static void GetAllRecords_TObject___Should_return_records_with_null_payload_for_null_objects___When_some_objects_of_type_TObject_are_null()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object3 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId("id-1", object1);
            stream.PutWithId<string, NamedResourceLocator>("id-2", null, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);
            stream.PutWithId("id-3", object3);

            // Act
            var actual = stream.GetAllRecords<NamedResourceLocator>();

            // Assert
            actual.Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L, 3L });
            actual.Select(_ => _.Payload).ToList().AsTest().Must().BeSequenceEqualTo(new[] { object1, null, object3 });
        }

        [Fact]
        public static void GetAllRecordsById_TId___Should_return_all_records_having_the_specified_id_in_the_specified_order___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualAll = stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList();
            var actualOfType = stream.GetAllRecordsById(id, typeof(NamedResourceLocator).ToRepresentation()).Select(_ => _.InternalRecordId).ToList();
            var actualDescending = stream.GetAllRecordsById(id, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending).Select(_ => _.InternalRecordId).ToList();

            // Assert
            actualAll.AsTest().Must().BeSequenceEqualTo(new[] { 1L, 3L, 4L });
            actualOfType.AsTest().Must().BeSequenceEqualTo(new[] { 1L, 4L });
            actualDescending.AsTest().Must().BeSequenceEqualTo(new[] { 4L, 3L, 1L });
        }

        [Fact]
        public static void GetAllRecordsById_TId___Should_only_return_records_put_after_the_most_recent_deprecation___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actual = stream
                .GetAllRecordsById(
                    id,
                    deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() })
                .Select(_ => _.InternalRecordId)
                .ToList();

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(new[] { 4L });
        }

        [Fact]
        public static void GetAllRecordsById_TId___Should_return_empty_collection___When_no_records_found_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var actual = stream.GetAllRecordsById("id-1", recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void GetAllRecordsById_TId___Should_throw_InvalidOperationException___When_no_records_found_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actual = Record.Exception(() => stream.GetAllRecordsById("id-1", recordNotFoundStrategy: RecordNotFoundStrategy.Throw));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetAllRecordsMetadataById_TId___Should_return_metadata_of_all_records_having_the_specified_id___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), tags: new[] { A.Dummy<NamedValue<string>>() });
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());

            var expected = new[]
            {
                GetMetadata(stream, id, 1),
                GetMetadata(stream, id, 3),
            };

            // Act
            var actual = stream.GetAllRecordsMetadataById(id);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetAllRecordsMetadataById_TId___Should_return_metadata_in_descending_order___When_OrderRecordsBy_is_InternalRecordIdDescending()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            var expected = new[]
            {
                GetMetadata(stream, id, 4),
                GetMetadata(stream, id, 3),
                GetMetadata(stream, id, 1),
            };

            // Act
            var actual = stream.GetAllRecordsMetadataById(id, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetAllRecordsMetadataById_TId___Should_return_empty_collection___When_no_records_found_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var actual = stream.GetAllRecordsMetadataById("id-1", recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void GetAllRecordsMetadata___Should_return_expected_StreamRecordMetadata_objects___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut = A.Dummy<NamedResourceLocator>();
            var tagToPut = new NamedValue<string>("tag", "tag-value");
            var id1 = A.Dummy<string>();
            var id2 = A.Dummy<string>();

            stream.PutWithId(id1, objectToPut, tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<int>(), objectToPut, tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<string>(), A.Dummy<decimal>(), tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<string>(), objectToPut, tags: new[] { A.Dummy<NamedValue<string>>() });
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>(), tags: new[] { tagToPut, A.Dummy<NamedValue<string>>() });

            StreamRecordMetadata ToMetadataWithoutId(StreamRecordMetadata<string> metadata)
            {
                var stringSerializedId = stream.IdSerializer.SerializeToString(metadata.Id);

                return new StreamRecordMetadata(stringSerializedId, metadata.SerializerRepresentation, metadata.TypeRepresentationOfId, metadata.TypeRepresentationOfObject, metadata.Tags, metadata.TimestampUtc, metadata.ObjectTimestampUtc);
            }

            var expected = new[]
            {
                ToMetadataWithoutId(stream.GetAllRecordsById(id1).Single().Metadata),
                ToMetadataWithoutId(stream.GetAllRecordsById(id2).Single().Metadata),
            };

            // Act
            var actual = stream
                .GetAllRecordsMetadata(
                    identifierType: typeof(string).ToRepresentation(),
                    objectType: typeof(NamedResourceLocator).ToRepresentation(),
                    tagsToMatch: new[] { tagToPut })
                .ToArray();

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void GetAllRecordsMetadata_TId___Should_return_expected_StreamRecordMetadata_TId_objects___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut = A.Dummy<NamedResourceLocator>();
            var tagToPut = new NamedValue<string>("tag", "tag-value");
            var id1 = A.Dummy<string>();
            var id2 = A.Dummy<string>();

            stream.PutWithId(id1, objectToPut, tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<int>(), objectToPut, tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<string>(), A.Dummy<decimal>(), tags: new[] { tagToPut });
            stream.PutWithId(A.Dummy<string>(), objectToPut, tags: new[] { A.Dummy<NamedValue<string>>() });
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>(), tags: new[] { tagToPut, A.Dummy<NamedValue<string>>() });

            var expected = new[]
            {
                stream.GetAllRecordsById(id1).Single().Metadata,
                stream.GetAllRecordsById(id2).Single().Metadata,
            };

            // Act
            var actual = stream
                .GetAllRecordsMetadata<string>(
                    objectType: typeof(NamedResourceLocator).ToRepresentation(),
                    tagsToMatch: new[] { tagToPut })
                .ToArray();

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void GetDistinctIds___Should_return_not_deprecated_ids___When_called_with_DeprecatedIdTypes()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var item1 = new MyObject("1", "my-obj-1");
            var item2 = new MyObject("2", "my-obj-2");
            var item3 = new MyObject2("1", "my-obj-2");
            var item4 = new MyObject2("2", "my-obj-2");
            var item5 = new MyObject("3", "my-obj-1");
            var item6 = new MyObject2("4", "my-obj-2");

            var depreciated1 = new IdDeprecatedEvent<MyObject>(DateTime.UtcNow);
            var depreciated2 = new IdDeprecatedEvent<MyObject2>(DateTime.UtcNow);

            stream.PutWithId(item1.Id, item1);
            stream.PutWithId(item2.Id, item2);
            stream.PutWithId(item3.Id, item3);
            stream.PutWithId(item4.Id, item4);
            stream.PutWithId(item5.Id, item5);
            stream.PutWithId(item6.Id, item6);
            stream.PutWithId(item1.Id, depreciated1);
            stream.PutWithId(item4.Id, depreciated2);
            stream.PutWithId(item6.Id, depreciated2);
            stream.PutWithId(item6.Id, item6);

            // Act
            var actual1 = stream.GetDistinctIds<string>(new[] { typeof(MyObject).ToRepresentation() }, deprecatedIdTypes: new[] { depreciated1.GetType().ToRepresentation() });

            var actual2 = stream.GetDistinctIds<string>(new[] { typeof(MyObject2).ToRepresentation() }, deprecatedIdTypes: new[] { depreciated2.GetType().ToRepresentation() });

            // Assert
            actual1.AsTest().Must().BeEqualTo((IReadOnlyCollection<string>)new[] { item2.Id, item5.Id });
            actual2.AsTest().Must().BeEqualTo((IReadOnlyCollection<string>)new[] { item3.Id, item6.Id });
        }

        [Fact]
        public static void GetDistinctIds___Should_return_latest_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestById_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var expected = new[] { id3 };

            var operation = new GetDistinctIdsOp<string>(
                tagsToMatch: tags,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() },
                recordsToFilterCriteria: new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestById));

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void GetDistinctIds___Should_return_latest_ids_that_survive_filtering___When_RecordsToFilterSelectionStrategy_LatestByIdAndObjectType_used_with_tag_based_RecordFilter()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var expected = new[] { id1, id3 };

            var operation = new GetDistinctIdsOp<string>(
                tagsToMatch: tags,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() },
                recordsToFilterCriteria: new RecordsToFilterCriteria(RecordsToFilterSelectionStrategy.LatestByIdAndObjectType));

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void GetLatestObject_TObject___Should_return_latest_object_of_type_TObject___When_later_objects_of_other_types_exist()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var expected = A.Dummy<NamedResourceLocator>();

            stream.Put(A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-1", expected);
            stream.PutWithId("id-2", A.Dummy<MyObject>());
            stream.Put(A.Dummy<string>());

            // Act
            var actual = stream.GetLatestObject<NamedResourceLocator>();

            // Assert
            actual.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void GetLatestObject_TObject___Should_return_null___When_no_objects_of_type_TObject_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<MyObject>());

            // Act
            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var actual = stream.GetLatestObject<NamedResourceLocator>(recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Assert
            actual.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestObject_TObject___Should_throw_InvalidOperationException___When_no_objects_of_type_TObject_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<MyObject>());

            // Act
            var actual = Record.Exception(() => stream.GetLatestObject<NamedResourceLocator>(recordNotFoundStrategy: RecordNotFoundStrategy.Throw));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestObjectById_TId_TObject___Should_get_object_put_into_stream___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();
            var expected = 1000;
            var id = A.Dummy<string>();

            stream.PutWithId(A.Dummy<string>(), expected - 1);
            stream.PutWithId(id, expected);

            // Act
            var actual = stream.GetLatestObjectById<string, int>(id);

            // Assert
            actual.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void GetLatestObjectById_TId_TObject___Should_return_object_put_with_the_specified_id___When_an_object_with_the_same_Id_property_was_put_with_a_different_id()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var expected = new MyObject("id-1", "put-with-id-1");

            stream.PutWithId("id-1", expected);
            stream.PutWithId("id-2", new MyObject("id-1", "put-with-id-2"));

            // Act
            var actual = stream.GetLatestObjectById<string, MyObject>("id-1");

            // Assert
            actual.Field.AsTest().Must().BeEqualTo(expected.Field);
        }

        [Fact]
        public static void GetLatestObjectById_TId_TObject___Should_return_null___When_object_has_been_deprecated()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut = A.Dummy<MyObject>();

            stream.PutWithId(objectToPut.Id, objectToPut);
            stream.PutWithId(objectToPut.Id, new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));

            // Act
            var actual = stream.GetLatestObjectById<string, MyObject>(
                objectToPut.Id,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() });

            // Assert
            actual.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestObjectById_TId_TObject___Should_return_latest_object___When_object_has_been_deprecated_and_then_put_again_with_same_id()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var objectToPut1 = A.Dummy<MyObject>();
            var objectToPut2 = new MyObject(objectToPut1.Id, A.Dummy<string>());

            stream.PutWithId(objectToPut1.Id, objectToPut1);
            stream.PutWithId(objectToPut1.Id, new IdDeprecatedEvent<MyObject>(DateTime.UtcNow));
            stream.PutWithId(objectToPut1.Id, objectToPut2);

            // Act
            var actual = stream.GetLatestObjectById<string, MyObject>(
                objectToPut1.Id,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<MyObject>).ToRepresentation() });

            // Assert
            actual.Field.AsTest().Must().BeEqualTo(objectToPut2.Field);
        }

        [Fact]
        public static async Task GetLatestObjectsById_TId_TObject___Should_get_all_matching_objects___When_ids_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1A = A.Dummy<NamedResourceLocator>();
            var object1B = A.Dummy<NamedResourceLocator>();
            var object2A = A.Dummy<NamedResourceLocator>();
            var object2B = A.Dummy<NamedResourceLocator>();
            var object3A = A.Dummy<NamedResourceLocator>();
            var object3B = A.Dummy<NamedResourceLocator>();
            var object4A = A.Dummy<NamedResourceLocator>();
            var object4B = A.Dummy<NamedResourceLocator>();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            await stream.PutWithIdAsync(id1, object1A);
            await stream.PutWithIdAsync(id2, object2A);
            await stream.PutWithIdAsync(id3, object3A);
            await stream.PutWithIdAsync(id4, object4A);
            await stream.PutWithIdAsync(id2, object2B);
            await stream.PutWithIdAsync(id3, object3B);
            await stream.PutWithIdAsync(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            await stream.PutWithIdAsync(id1, object1B);
            await stream.PutWithIdAsync(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            await stream.PutWithIdAsync(id4, object4B);
            await stream.PutWithIdAsync(id1, A.Dummy<MyObject>());

            var expected = new[] { object1B, object4B };

            // Act
            var actual = await stream.GetLatestObjectsByIdAsync<string, NamedResourceLocator>(
                new[] { id4, id2, id1 },
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Assert
            actual.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static async Task GetLatestObjectsById_TId_TObject___Should_get_all_matching_objects___When_ids_are_not_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1A = A.Dummy<NamedResourceLocator>();
            var object1B = A.Dummy<NamedResourceLocator>();
            var object2A = A.Dummy<NamedResourceLocator>();
            var object2B = A.Dummy<NamedResourceLocator>();
            var object3A = A.Dummy<NamedResourceLocator>();
            var object3B = A.Dummy<NamedResourceLocator>();
            var object4A = A.Dummy<NamedResourceLocator>();
            var object4B = A.Dummy<NamedResourceLocator>();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            await stream.PutWithIdAsync(id1, object1A);
            await stream.PutWithIdAsync(id2, object2A);
            await stream.PutWithIdAsync(id3, object3A);
            await stream.PutWithIdAsync(id4, object4A);
            await stream.PutWithIdAsync(id2, object2B);
            await stream.PutWithIdAsync(id3, object3B);
            await stream.PutWithIdAsync(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            await stream.PutWithIdAsync(id1, object1B);
            await stream.PutWithIdAsync(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            await stream.PutWithIdAsync(id4, object4B);
            await stream.PutWithIdAsync(id4, A.Dummy<MyObject>());

            var expected = new[] { object1B, object3B, object4B };

            // Act
            var actual1 = await stream.GetLatestObjectsByIdAsync<string, NamedResourceLocator>(
                null,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            var actual2 = await stream.GetLatestObjectsByIdAsync<string, NamedResourceLocator>(
                new string[0],
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Assert
            actual1.AsTest().Must().BeUnorderedEqualTo(expected);
            actual2.AsTest().Must().BeUnorderedEqualTo(expected);
        }

        [Fact]
        public static void GetLatestObjectsById_TId_TObject___Should_return_objects_in_specified_order___When_OrderRecordsBy_is_not_Random_and_stream_has_single_locator()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var object1 = A.Dummy<NamedResourceLocator>();
            var object2 = A.Dummy<NamedResourceLocator>();
            var object3 = A.Dummy<NamedResourceLocator>();

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-1", object1);
            stream.PutWithId("id-2", object2);
            stream.PutWithId("id-3", object3);

            // Act
            var actualAscending = stream.GetLatestObjectsById<string, NamedResourceLocator>(null);
            var actualDescending = stream.GetLatestObjectsById<string, NamedResourceLocator>(null, orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Assert
            actualAscending.AsTest().Must().BeSequenceEqualTo(new[] { object1, object2, object3 });
            actualDescending.AsTest().Must().BeSequenceEqualTo(new[] { object3, object2, object1 });
        }

        [Fact]
        public static void GetLatestRecord_TObject___Should_return_latest_record_of_type_TObject_whose_id_is_not_deprecated___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var expected = A.Dummy<NamedResourceLocator>();

            stream.PutWithId("id-1", expected);
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));

            // Act
            var actualIgnoringDeprecation = stream.GetLatestRecord<NamedResourceLocator>();
            var actual = stream.GetLatestRecord<NamedResourceLocator>(deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Assert
            actualIgnoringDeprecation.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            actual.InternalRecordId.AsTest().Must().BeEqualTo(1L);
            actual.Payload.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecord_TObject___Should_return_record_with_null_payload___When_latest_object_of_type_TObject_is_null()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId<string, NamedResourceLocator>("id-2", null, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);

            // Act
            var actual = stream.GetLatestRecord<NamedResourceLocator>();

            // Assert
            actual.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            actual.Payload.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestRecordById_TId___Should_return_latest_record_having_the_specified_id___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualAnyType = stream.GetLatestRecordById(id);
            var actualOfType = stream.GetLatestRecordById(id, typeof(NamedResourceLocator).ToRepresentation());

            // Assert
            actualAnyType.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            actualAnyType.Metadata.Id.AsTest().Must().BeEqualTo(id);
            actualAnyType.Metadata.TypeRepresentationOfObject.WithVersion.AsTest().Must().BeEqualTo(typeof(MyObject).ToRepresentation());

            actualOfType.InternalRecordId.AsTest().Must().BeEqualTo(1L);
        }

        [Fact]
        public static void GetLatestRecordById_TId___Should_return_null___When_id_has_been_deprecated_and_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));

            // Act
            var actual = stream.GetLatestRecordById(id, deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Assert
            actual.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestRecordById_TId___Should_throw_InvalidOperationException___When_no_record_found_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actual = Record.Exception(() => stream.GetLatestRecordById("id-1", recordNotFoundStrategy: RecordNotFoundStrategy.Throw));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestRecordById_TId_TObject___Should_return_latest_record_of_type_TObject_with_deserialized_payload___When_later_records_of_other_types_exist()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var expected = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, expected);
            stream.PutWithId(id, A.Dummy<MyObject>());

            // Act
            var actual = stream.GetLatestRecordById<string, NamedResourceLocator>(id);

            // Assert
            actual.InternalRecordId.AsTest().Must().BeEqualTo(2L);
            actual.Metadata.Id.AsTest().Must().BeEqualTo(id);
            actual.Payload.AsTest().Must().BeEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordById_TId_TObject___Should_return_null___When_no_record_of_type_TObject_exists_for_the_id_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var actual = stream.GetLatestRecordById<string, NamedResourceLocator>(id, recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Assert
            actual.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestRecordMetadataById_TId___Should_return_metadata_of_latest_record_having_the_id_and_specified_object_type___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualAnyType = stream.GetLatestRecordMetadataById(id);
            var actualOfType = stream.GetLatestRecordMetadataById(id, typeof(NamedResourceLocator).ToRepresentation());
            var actualOtherType = stream.GetLatestRecordMetadataById(id, typeof(string).ToRepresentation());
            var actualOtherId = stream.GetLatestRecordMetadataById("id-3");

            // Assert
            actualAnyType.AsTest().Must().BeEqualTo(GetMetadata(stream, id, 2));
            actualOfType.AsTest().Must().BeEqualTo(GetMetadata(stream, id, 1));
            actualOtherType.AsTest().Must().BeNull();
            actualOtherId.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetLatestRecordMetadataById_TId___Should_return_metadata_of_latest_record_that_is_not_deprecated___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var deprecatedIdTypes = new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() };

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));

            // Act
            var actualAfterDeprecation = stream.GetLatestRecordMetadataById(id, deprecatedIdTypes: deprecatedIdTypes);

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), tags: new[] { A.Dummy<NamedValue<string>>() });
            var actualAfterPutAgain = stream.GetLatestRecordMetadataById(id, deprecatedIdTypes: deprecatedIdTypes);

            // Assert
            actualAfterDeprecation.AsTest().Must().BeNull();
            actualAfterPutAgain.AsTest().Must().BeEqualTo(GetMetadata(stream, id, 3));
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_record_for_each_id_of_type_TId___When_ObjectType_not_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(A.Dummy<int>(), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id3, A.Dummy<string>());

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id1, 4),
                GetMetadata(stream, id3, 5),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>();

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_record_of_ObjectType_for_each_id___When_ObjectType_specified_and_later_records_of_other_types_exist()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id3, A.Dummy<MyObject>());

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id1, 3),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>(objectType: typeof(NamedResourceLocator).ToRepresentation());

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_record_for_only_the_specified_ids_having_records___When_ids_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var unusedId = "id-4";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());

            var expected = new[]
            {
                GetMetadata(stream, id3, 3),
                GetMetadata(stream, id1, 4),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>(new[] { id1, id3, unusedId });

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_record_of_ObjectType_for_only_the_specified_ids___When_ids_and_ObjectType_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id2, A.Dummy<MyObject>());

            var expected = new[]
            {
                GetMetadata(stream, id1, 1),
                GetMetadata(stream, id3, 3),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>(
                new[] { id1, id3 },
                objectType: typeof(NamedResourceLocator).ToRepresentation());

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_record_for_each_id_in_the_stream___When_ids_is_empty()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id1, 3),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>(new List<string>());

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_throw_InvalidOperationException___When_none_of_the_specified_ids_have_records_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var operation = new GetLatestRecordsMetadataByIdOp<string>(
                new[] { "id-2", "id-3" },
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw);

            // Act
            var actual = Record.Exception(() => stream.GetStreamReadingWithIdProtocols<string>().Execute(operation));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_not_return_metadata_for_deprecated_ids___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());

            var deprecatedIdTypes = new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() };

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id3, 6),
            };

            var operation1 = new GetLatestRecordsMetadataByIdOp<string>(
                deprecatedIdTypes: deprecatedIdTypes);

            var operation2 = new GetLatestRecordsMetadataByIdOp<string>(
                objectType: typeof(NamedResourceLocator).ToRepresentation(),
                deprecatedIdTypes: deprecatedIdTypes);

            // Act
            var actual1 = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation1);
            var actual2 = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation2);

            // Assert
            actual1.AsTest().Must().BeSequenceEqualTo(expected);
            actual2.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_of_latest_records_that_survive_filtering___When_tags_and_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            var deprecatedIdTypes = new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() };

            // No object type: the latest record per id is selected, THEN filtered.
            // id-1's latest record is an untagged MyObject, id-2 and id-4 are deprecated.
            var expected1 = new[]
            {
                GetMetadata(stream, id3, 3),
            };

            // Object type: the latest record of that type per id is selected, THEN filtered.
            // id-1's latest NamedResourceLocator is tagged, id-2's is not tagged, id-4 is deprecated.
            var expected2 = new[]
            {
                GetMetadata(stream, id1, 1),
                GetMetadata(stream, id3, 3),
            };

            var operation1 = new GetLatestRecordsMetadataByIdOp<string>(
                tagsToMatch: tags,
                deprecatedIdTypes: deprecatedIdTypes);

            var operation2 = new GetLatestRecordsMetadataByIdOp<string>(
                objectType: typeof(NamedResourceLocator).ToRepresentation(),
                tagsToMatch: tags,
                deprecatedIdTypes: deprecatedIdTypes);

            // Act
            var actual1 = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation1);
            var actual2 = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation2);

            // Assert
            actual1.AsTest().Must().BeSequenceEqualTo(expected1);
            actual2.AsTest().Must().BeSequenceEqualTo(expected2);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_metadata_in_descending_order___When_OrderRecordsBy_is_InternalRecordIdDescending()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());

            var expected = new[]
            {
                GetMetadata(stream, id1, 4),
                GetMetadata(stream, id3, 3),
                GetMetadata(stream, id2, 2),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_return_empty_collection___When_no_records_found_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var operation = new GetLatestRecordsMetadataByIdOp<string>(
                objectType: typeof(MyObject).ToRepresentation(),
                recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_throw_InvalidOperationException___When_stream_is_empty_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var operation = new GetLatestRecordsMetadataByIdOp<string>(recordNotFoundStrategy: RecordNotFoundStrategy.Throw);

            // Act
            var actual = Record.Exception(() => stream.GetStreamReadingWithIdProtocols<string>().Execute(operation));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId___Should_throw_InvalidOperationException___When_all_records_are_filtered_out_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-1", new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));

            var operation = new GetLatestRecordsMetadataByIdOp<string>(
                recordNotFoundStrategy: RecordNotFoundStrategy.Throw,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Act
            var actual = Record.Exception(() => stream.GetStreamReadingWithIdProtocols<string>().Execute(operation));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static async Task GetLatestRecordsMetadataById_TId_TObject___Should_return_metadata_of_latest_record_of_type_TObject_for_each_id_of_type_TId___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(A.Dummy<int>(), A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id3, A.Dummy<MyObject>());

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id1, 4),
            };

            // Act
            var actual1 = stream.GetLatestRecordsMetadataById<string, NamedResourceLocator>();
            var actual2 = await stream.GetLatestRecordsMetadataByIdAsync<string, NamedResourceLocator>();

            // Assert
            actual1.AsTest().Must().BeSequenceEqualTo(expected);
            actual2.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static async Task GetLatestRecordsMetadataById_TId_TObject___Should_return_metadata_of_latest_record_of_type_TObject_for_only_the_specified_ids___When_ids_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var unusedId = "id-4";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id3, A.Dummy<MyObject>());

            var ids = new[] { id1, id3, unusedId };

            var expected = new[]
            {
                GetMetadata(stream, id3, 3),
                GetMetadata(stream, id1, 4),
            };

            // Act
            var actual1 = stream.GetLatestRecordsMetadataById<string, NamedResourceLocator>(ids);
            var actual2 = await stream.GetLatestRecordsMetadataByIdAsync<string, NamedResourceLocator>(ids);

            // Assert
            actual1.AsTest().Must().BeSequenceEqualTo(expected);
            actual2.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_return_same_result_as_GetLatestRecordsMetadataById_TId_with_ObjectType___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId("id-1", A.Dummy<MyObject>(), tags: tags);
            stream.PutWithId("id-3", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>(), tags: tags);

            var expected = stream.GetStreamReadingWithIdProtocols<string>().Execute(
                new GetLatestRecordsMetadataByIdOp<string>(
                    objectType: typeof(NamedResourceLocator).ToRepresentation(),
                    tagsToMatch: tags,
                    orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending));

            var operation = new GetLatestRecordsMetadataByIdOp<string, NamedResourceLocator>(
                tagsToMatch: tags,
                orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string, NamedResourceLocator>().Execute(operation);

            // Assert
            expected.AsTest().Must().NotBeEmptyEnumerable();
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_not_return_metadata_for_deprecated_ids___When_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());

            var expected = new[]
            {
                GetMetadata(stream, id2, 2),
                GetMetadata(stream, id3, 6),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string, NamedResourceLocator>(
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string, NamedResourceLocator>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_return_metadata_of_latest_records_that_survive_filtering___When_tags_and_DeprecatedIdTypes_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";
            var id4 = "id-4";

            var tags = new[] { A.Dummy<NamedValue<string>>() };

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id4, A.Dummy<NamedResourceLocator>(), tags: tags);
            stream.PutWithId(id1, A.Dummy<MyObject>());
            stream.PutWithId(id4, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow));
            stream.PutWithId(id2, new IdDeprecatedEvent<NamedResourceLocator>(DateTime.UtcNow), tags: tags);

            // The latest NamedResourceLocator per id is selected, THEN filtered.
            // id-1's latest NamedResourceLocator is tagged (the later MyObject is ignored), id-2's is not tagged, id-4 is deprecated.
            var expected = new[]
            {
                GetMetadata(stream, id1, 1),
                GetMetadata(stream, id3, 3),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string, NamedResourceLocator>(
                tagsToMatch: tags,
                deprecatedIdTypes: new[] { typeof(IdDeprecatedEvent<NamedResourceLocator>).ToRepresentation() });

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string, NamedResourceLocator>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_return_metadata_in_descending_order___When_OrderRecordsBy_is_InternalRecordIdDescending()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id1 = "id-1";
            var id2 = "id-2";
            var id3 = "id-3";

            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id2, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id3, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id1, A.Dummy<NamedResourceLocator>());

            var expected = new[]
            {
                GetMetadata(stream, id1, 4),
                GetMetadata(stream, id3, 3),
                GetMetadata(stream, id2, 2),
            };

            var operation = new GetLatestRecordsMetadataByIdOp<string, NamedResourceLocator>(orderRecordsBy: OrderRecordsBy.InternalRecordIdDescending);

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string, NamedResourceLocator>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(expected);
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_return_empty_collection___When_no_records_of_type_TObject_found_and_RecordNotFoundStrategy_is_ReturnDefault()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            // ReSharper disable once RedundantArgumentDefaultValue - specifically testing this value
            var operation = new GetLatestRecordsMetadataByIdOp<string, MyObject>(recordNotFoundStrategy: RecordNotFoundStrategy.ReturnDefault);

            // Act
            var actual = stream.GetStreamReadingWithIdProtocols<string, MyObject>().Execute(operation);

            // Assert
            actual.AsTest().Must().BeEmptyEnumerable();
        }

        [Fact]
        public static void GetLatestRecordsMetadataById_TId_TObject___Should_throw_InvalidOperationException___When_no_records_of_type_TObject_found_and_RecordNotFoundStrategy_is_Throw()
        {
            // Arrange
            var stream = BuildCreatedStream();

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            var operation = new GetLatestRecordsMetadataByIdOp<string, MyObject>(recordNotFoundStrategy: RecordNotFoundStrategy.Throw);

            // Act
            var actual = Record.Exception(() => stream.GetStreamReadingWithIdProtocols<string, MyObject>().Execute(operation));

            // Assert
            actual.AsTest().Must().BeOfType<InvalidOperationException>();
        }

        [Fact]
        public static void GetLatestStringSerializedObjectById_TId___Should_return_serialized_payload_of_latest_record_having_the_specified_id___When_called()
        {
            // Arrange
            var stream = BuildCreatedStream(defaultSerializationFormat: SerializationFormat.String);

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());

            string GetExpected(long internalRecordId) => ((StringStreamRecordPayload)stream
                    .GetAllRecordsById(id)
                    .Single(_ => _.InternalRecordId == internalRecordId)
                    .Payload)
                .SerializedPayload;

            // Act
            var actualAnyType = stream.GetLatestStringSerializedObjectById(id);
            var actualOfType = stream.GetLatestStringSerializedObjectById(id, typeof(NamedResourceLocator).ToRepresentation());
            var actualNotFound = stream.GetLatestStringSerializedObjectById("id-2");

            // Assert
            actualAnyType.AsTest().Must().BeEqualTo(GetExpected(2));
            actualOfType.AsTest().Must().BeEqualTo(GetExpected(1));
            actualNotFound.AsTest().Must().BeNull();
        }

        [Fact]
        public static void GetNextUniqueLong___Should_return_increasing_values___When_called_multiple_times()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // Act
            var actual = Enumerable.Range(0, 5).Select(_ => stream.GetNextUniqueLong()).ToList();

            // Assert
            actual.AsTest().Must().BeSequenceEqualTo(actual.OrderBy(_ => _).Distinct().ToList());
        }

        [Fact]
        public static void Put_TObject___Should_put_record_with_null_tags___When_tags_not_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // Act
            stream.Put(A.Dummy<NamedResourceLocator>());

            // Assert
            var actual = stream.GetLatestRecord<NamedResourceLocator>();
            actual.Metadata.Tags.AsTest().Must().BeNull();
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_put_record_with_null_tags___When_tags_not_specified()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // Act
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());

            // Assert
            var actual = stream.GetLatestRecordById("id-1");
            actual.Metadata.Tags.AsTest().Must().BeNull();
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_put_record_with_each_distinct_tag_once___When_tags_contain_duplicates()
        {
            // Arrange
            var stream = BuildCreatedStream();

            // None of the tags have been put before, so the duplicates are new tags.
            // Tags with the same name but different values are different tags, and a tag's value can be null.
            var tagA = new NamedValue<string>("tag-a", "value-a");
            var tagAWithOtherValue = new NamedValue<string>("tag-a", "other-value-a");
            var tagB = new NamedValue<string>("tag-b", "value-b");
            var tagWithNullValue = new NamedValue<string>("tag-null", null);

            // Act
            stream.PutWithId(
                "id-1",
                A.Dummy<NamedResourceLocator>(),
                tags: new[] { tagA, tagA, tagAWithOtherValue, tagB, tagWithNullValue, tagA, tagWithNullValue });

            // Assert
            var actual = stream.GetLatestRecordById("id-1");
            actual.Metadata.Tags.AsTest().Must().BeUnorderedEqualTo(new[] { tagA, tagAWithOtherValue, tagB, tagWithNullValue });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_roundtrip_object___When_id_is_null()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var expected = A.Dummy<MyObject>();

            // Act
            stream.PutWithId<string, MyObject>(null, expected);

            // Assert
            var actualById = stream.GetLatestObjectById<string, MyObject>(null);
            actualById.Id.AsTest().Must().BeEqualTo(expected.Id);
            actualById.Field.AsTest().Must().BeEqualTo(expected.Field);

            var actualRecord = stream.GetLatestRecord<MyObject>();
            actualRecord.Metadata.StringSerializedId.AsTest().Must().BeNull();
            actualRecord.Payload.Id.AsTest().Must().BeEqualTo(expected.Id);
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_roundtrip_null_object___When_object_is_null_and_TypeSelectionStrategy_is_UseDeclaredType()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            // Act
            stream.PutWithId<string, MyObject>(id, null, typeSelectionStrategy: TypeSelectionStrategy.UseDeclaredType);

            // Assert
            var actual = stream.GetLatestRecordById<string, MyObject>(id);
            actual.AsTest().Must().NotBeNull();
            actual.Metadata.TypeRepresentationOfObject.WithVersion.AsTest().Must().BeEqualTo(typeof(MyObject).ToRepresentation());
            actual.Payload.AsTest().Must().BeNull();
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_throw_InvalidOperationException_and_not_write_when_any_record_has_the_id___When_ExistingRecordStrategy_is_ThrowIfFoundById()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualException = Record.Exception(() => stream.PutWithId(id, A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundById));
            var actualOtherIdInternalRecordId = stream.PutWithIdAndReturnInternalRecordId("id-2", A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundById);

            // Assert
            actualException.AsTest().Must().BeOfType<InvalidOperationException>();
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L });
            actualOtherIdInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_throw_InvalidOperationException_and_not_write_when_a_record_has_the_id_and_object_type___When_ExistingRecordStrategy_is_ThrowIfFoundByIdAndType()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualException = Record.Exception(() => stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundByIdAndType));
            var actualOtherTypeInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundByIdAndType);

            // Assert
            actualException.AsTest().Must().BeOfType<InvalidOperationException>();
            actualOtherTypeInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_throw_InvalidOperationException_and_not_write_when_a_record_has_the_id_and_object_type_and_content___When_ExistingRecordStrategy_is_ThrowIfFoundByIdAndTypeAndContent()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var objectToPut = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(id, objectToPut);

            // Act
            var actualException = Record.Exception(() => stream.PutWithId(id, objectToPut, existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundByIdAndTypeAndContent));
            var actualOtherContentInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.ThrowIfFoundByIdAndTypeAndContent);

            // Assert
            actualException.AsTest().Must().BeOfType<InvalidOperationException>();
            actualOtherContentInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_not_write_and_return_null_when_any_record_has_the_id___When_ExistingRecordStrategy_is_DoNotWriteIfFoundById()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualSameIdInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundById);
            var actualOtherIdInternalRecordId = stream.PutWithIdAndReturnInternalRecordId("id-2", A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundById);

            // Assert
            actualSameIdInternalRecordId.AsTest().Must().BeNull();
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L });
            actualOtherIdInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_not_write_and_return_null_when_a_record_has_the_id_and_object_type___When_ExistingRecordStrategy_is_DoNotWriteIfFoundByIdAndType()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualSameTypeInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundByIdAndType);
            var actualOtherTypeInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<MyObject>(), existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundByIdAndType);

            // Assert
            actualSameTypeInternalRecordId.AsTest().Must().BeNull();
            actualOtherTypeInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_not_write_and_return_null_when_a_record_has_the_id_and_object_type_and_content___When_ExistingRecordStrategy_is_DoNotWriteIfFoundByIdAndTypeAndContent()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";
            var objectToPut = A.Dummy<NamedResourceLocator>();

            stream.PutWithId(id, objectToPut);

            // Act
            var actualSameContentInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, objectToPut, existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundByIdAndTypeAndContent);
            var actualOtherContentInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.DoNotWriteIfFoundByIdAndTypeAndContent);

            // Assert
            actualSameContentInternalRecordId.AsTest().Must().BeNull();
            actualOtherContentInternalRecordId.AsTest().Must().BeEqualTo((long?)2);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_prune_all_existing_records_having_the_id___When_ExistingRecordStrategy_is_PruneIfFoundById_and_RecordRetentionCount_is_0()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundById, recordRetentionCount: 0);

            // Assert
            actualInternalRecordId.AsTest().Must().BeEqualTo((long?)4);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 4L });
            stream.GetAllRecordsById("id-2").Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 3L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_prune_only_existing_records_having_the_id_and_object_type___When_ExistingRecordStrategy_is_PruneIfFoundByIdAndType_and_RecordRetentionCount_is_0()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundByIdAndType, recordRetentionCount: 0);

            // Assert
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 2L, 4L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_retain_only_the_record_being_put___When_ExistingRecordStrategy_is_PruneIfFoundById_and_RecordRetentionCount_is_1()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            var actualInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundById, recordRetentionCount: 1);

            // Assert
            actualInternalRecordId.AsTest().Must().BeEqualTo((long?)3);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 3L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_retain_RecordRetentionCount_records_in_total_including_the_record_being_put_by_pruning_the_oldest_existing_records_having_the_id___When_ExistingRecordStrategy_is_PruneIfFoundById_and_there_are_more_existing_records_than_RecordRetentionCount()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            for (var x = 0; x < 5; x++)
            {
                stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            }

            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            // Act
            var actualInternalRecordId = stream.PutWithIdAndReturnInternalRecordId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundById, recordRetentionCount: 3);

            // Assert
            actualInternalRecordId.AsTest().Must().BeEqualTo((long?)7);
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 4L, 5L, 7L });
            stream.GetAllRecordsById("id-2").Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 6L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_not_prune_any_records___When_ExistingRecordStrategy_is_PruneIfFoundById_and_the_number_of_existing_records_is_one_less_than_RecordRetentionCount()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundById, recordRetentionCount: 3);

            // Assert
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 1L, 2L, 3L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_retain_RecordRetentionCount_records_having_the_id_and_object_type_in_total_including_the_record_being_put_and_not_prune_records_of_other_types___When_ExistingRecordStrategy_is_PruneIfFoundByIdAndType()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var id = "id-1";

            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<MyObject>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>());

            // Act
            stream.PutWithId(id, A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundByIdAndType, recordRetentionCount: 2);

            // Assert
            stream.GetAllRecordsById(id).Select(_ => _.InternalRecordId).ToList().AsTest().Must().BeSequenceEqualTo(new[] { 2L, 4L, 5L });
        }

        [Fact]
        public static void PutWithId_TId_TObject___Should_remove_handling_history_of_pruned_records_and_keep_handling_history_of_other_records___When_ExistingRecordStrategy_is_PruneIfFoundById()
        {
            // Arrange
            var stream = BuildCreatedStream();

            var concern = "test-concern";

            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>());
            stream.PutWithId("id-2", A.Dummy<NamedResourceLocator>());

            TryHandle(stream, concern);
            TryHandle(stream, concern);

            // Act
            stream.PutWithId("id-1", A.Dummy<NamedResourceLocator>(), existingRecordStrategy: ExistingRecordStrategy.PruneIfFoundById, recordRetentionCount: 1);

            // Assert
            stream.Execute(new StandardGetHandlingHistoryOp(1, concern)).AsTest().Must().BeEmptyEnumerable();
            stream.Execute(new StandardGetHandlingHistoryOp(2, concern)).AsTest().Must().NotBeEmptyEnumerable();
        }

        private static TryHandleRecordResult TryHandle(
            IStandardStream stream,
            string concern)
        {
            var result = stream.Execute(new StandardTryHandleRecordOp(concern, new RecordFilter()));

            return result;
        }

        private static HandlingStatus GetHandlingStatus(
            IStandardStream stream,
            string concern,
            long internalRecordId)
        {
            var statuses = stream.Execute(
                new StandardGetHandlingStatusOp(
                    concern,
                    new RecordFilter(internalRecordIds: new[] { internalRecordId }),
                    new HandlingFilter()));

            var result = statuses[internalRecordId];

            return result;
        }

        private static StreamRecordMetadata<string> GetMetadata(
            IReadOnlyStream stream,
            string id,
            long internalRecordId)
        {
            var result = stream
                .GetAllRecordsById(id)
                .Single(_ => _.InternalRecordId == internalRecordId)
                .Metadata;

            return result;
        }

        /// <summary>
        /// Builds a created stream with a single locator.
        /// </summary>
        /// <param name="defaultSerializationFormat">
        /// OPTIONAL serialization format.  DEFAULT is <see cref="SerializationFormat.String"/>.
        /// Tests that depend on the format should specify it explicitly, because the SQL version of this method defaults to <see cref="SerializationFormat.Binary"/>.
        /// </param>
        private static MemoryStandardStream BuildCreatedStream(
            SerializationFormat defaultSerializationFormat = SerializationFormat.String)
        {
            var configurationTypeRepresentation = typeof(StreamTestSerializationConfiguration).ToRepresentation();

            var result = new MemoryStandardStream(
                "test-stream-name",
                new SerializerRepresentation(SerializationKind.Json, configurationTypeRepresentation),
                defaultSerializationFormat,
                new JsonSerializerFactory());

            return result;
        }

        private class StreamTestSerializationConfiguration : JsonSerializationConfigurationBase
        {
            /// <inheritdoc />
            protected override IReadOnlyCollection<JsonSerializationConfigurationType> DependentJsonSerializationConfigurationTypes =>
                new[]
                {
                    typeof(DatabaseJsonSerializationConfiguration).ToJsonSerializationConfigurationType(),
                    typeof(TypesToRegisterJsonSerializationConfiguration<MyObject, MyObject2>).ToJsonSerializationConfigurationType(),
                    typeof(TypesToRegisterJsonSerializationConfiguration<MyBaseClass, MyDerivedClass1, MyDerivedClass2>).ToJsonSerializationConfigurationType(),
                };
        }

        private class MyObject : IHaveId<string>, IHaveTags
        {
            public MyObject(
                string id,
                string field)
            {
                this.Id = id;
                this.Field = field;
            }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            public string Id { get; private set; }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            public string Field { get; private set; }

            /// <inheritdoc />
            public IReadOnlyCollection<NamedValue<string>> Tags => new List<NamedValue<string>>();
        }

        private class MyObject2 : IHaveId<string>
        {
            public MyObject2(
                string id,
                string field)
            {
                this.Id = id;
                this.Field = field;
            }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            public string Id { get; private set; }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            // ReSharper disable once MemberCanBePrivate.Local - mimicking model objects
            // ReSharper disable once UnusedAutoPropertyAccessor.Local - mimicking model objects
            public string Field { get; private set; }
        }

        private class MyBaseClass
        {
            [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode", Justification = "Called by dervied class constructors.")]
            protected MyBaseClass(
                string id,
                string name)
            {
                this.Id = id;
                this.Name = name;
            }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode", Justification = "Used for testing")]
            public string Id { get; private set; }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode", Justification = "Used for testing")]

            public string Name { get; private set; }
        }

        // ReSharper disable once ClassNeverInstantiated.Local - instantiated as a dummy
        [SuppressMessage("Microsoft.Performance", "CA1812:AvoidUninstantiatedInternalClasses", Justification = NaosSuppressBecause.CA1812_AvoidUninstantiatedInternalClasses_ClassExistsToUseItsTypeInUnitTests)]
        private class MyDerivedClass1 : MyBaseClass
        {
            public MyDerivedClass1(
                string id,
                string name,
                string derived1Property)
                : base(id, name)
            {
                this.Derived1Property = derived1Property;
            }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            // ReSharper disable once MemberCanBePrivate.Local - mimicking model objects
            // ReSharper disable once UnusedAutoPropertyAccessor.Local - mimicking model objects
            public string Derived1Property { get; private set; }
        }

        // ReSharper disable once ClassNeverInstantiated.Local - instantiated as a dummy
        [SuppressMessage("Microsoft.Performance", "CA1812:AvoidUninstantiatedInternalClasses", Justification = NaosSuppressBecause.CA1812_AvoidUninstantiatedInternalClasses_ClassExistsToUseItsTypeInUnitTests)]
        private class MyDerivedClass2 : MyBaseClass
        {
            public MyDerivedClass2(
                string id,
                string name,
                decimal derived2Property)
                : base(id, name)
            {
                this.Derived2Property = derived2Property;
            }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local - required for serialization
            public decimal Derived2Property { get; private set; }
        }
    }
}
