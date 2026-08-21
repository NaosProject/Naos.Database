// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordExpectedToBeHandledTest.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain.Test
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;

    using FakeItEasy;

    using OBeautifulCode.AutoFakeItEasy;
    using OBeautifulCode.CodeAnalysis.Recipes;
    using OBeautifulCode.CodeGen.ModelObject.Recipes;
    using OBeautifulCode.Math.Recipes;

    using Xunit;

    using static System.FormattableString;

    [SuppressMessage("Microsoft.Maintainability", "CA1505:AvoidUnmaintainableCode", Justification = ObcSuppressBecause.CA1505_AvoidUnmaintainableCode_DisagreeWithAssessment)]
    public static partial class RecordExpectedToBeHandledTest
    {
        [SuppressMessage("Microsoft.Maintainability", "CA1505:AvoidUnmaintainableCode", Justification = ObcSuppressBecause.CA1505_AvoidUnmaintainableCode_DisagreeWithAssessment)]
        [SuppressMessage("Microsoft.Performance", "CA1810:InitializeReferenceTypeStaticFieldsInline", Justification = ObcSuppressBecause.CA1810_InitializeReferenceTypeStaticFieldsInline_FieldsDeclaredInCodeGeneratedPartialTestClass)]
        static RecordExpectedToBeHandledTest()
        {
            ConstructorArgumentValidationTestScenarios
               .AddScenario(
                    () =>
                        new ConstructorArgumentValidationTestScenario<RecordExpectedToBeHandled>
                        {
                            Name = "constructor should throw ArgumentOutOfRangeException when parameter 'timeSinceRecordCreationThreshold' is less than TimeSpan.Zero scenario",
                            ConstructionFunc = () =>
                                               {
                                                   var referenceObject = A.Dummy<RecordExpectedToBeHandled>();

                                                   var result = new RecordExpectedToBeHandled(
                                                       referenceObject.Id,
                                                       referenceObject.Concern,
                                                       referenceObject.RecordFilter,
                                                       referenceObject.UnacceptableHandlingFilter,
                                                       TimeSpan.FromMinutes(1).Subtract(TimeSpan.FromMinutes(5)),
                                                       null);

                                                   return result;
                                               },
                            ExpectedExceptionType = typeof(ArgumentOutOfRangeException),
                            ExpectedExceptionMessageContains = new[]
                                                               {
                                                                   "timeSinceRecordCreationThreshold",
                                                               },
                        })
               .AddScenario(
                   () =>
                       new ConstructorArgumentValidationTestScenario<RecordExpectedToBeHandled>
                       {
                           Name = "constructor should throw ArgumentOutOfRangeException when parameter 'timeSinceEnteringUnacceptableStateThreshold' is less than TimeSpan.Zero scenario",
                           ConstructionFunc = () =>
                           {
                               var referenceObject = A.Dummy<RecordExpectedToBeHandled>();

                               var result = new RecordExpectedToBeHandled(
                                   referenceObject.Id,
                                   referenceObject.Concern,
                                   referenceObject.RecordFilter,
                                   referenceObject.UnacceptableHandlingFilter,
                                   null,
                                   TimeSpan.FromMinutes(1).Subtract(TimeSpan.FromMinutes(5)));

                               return result;
                           },
                           ExpectedExceptionType = typeof(ArgumentOutOfRangeException),
                           ExpectedExceptionMessageContains = new[]
                           {
                               "timeSinceEnteringUnacceptableStateThreshold",
                           },
                       })
               .AddScenario(
                   () =>
                       new ConstructorArgumentValidationTestScenario<RecordExpectedToBeHandled>
                       {
                           Name = "constructor should throw ArgumentException when parameters 'timeSinceRecordCreationThreshold' and 'timeSinceEnteringUnacceptableStateThreshold' are null",
                           ConstructionFunc = () =>
                           {
                               var referenceObject = A.Dummy<RecordExpectedToBeHandled>();

                               var result = new RecordExpectedToBeHandled(
                                   referenceObject.Id,
                                   referenceObject.Concern,
                                   referenceObject.RecordFilter,
                                   referenceObject.UnacceptableHandlingFilter,
                                   null,
                                   null);

                               return result;
                           },
                           ExpectedExceptionType = typeof(ArgumentException),
                           ExpectedExceptionMessageContains = new[]
                           {
                               "One of timeSinceRecordCreationThreshold and timeSinceEnteringUnacceptableStateThreshold must not be null",
                           },
                       });
        }
    }
}