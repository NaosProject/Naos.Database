// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordExpectedToBeHandled.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    using System;
    using OBeautifulCode.Assertion.Recipes;
    using OBeautifulCode.Type;
    using static System.FormattableString;

    /// <summary>
    /// Configuration to check that a record was handled in the expected way.
    /// </summary>
    public partial class RecordExpectedToBeHandled : IHaveId<string>, IModelViaCodeGen
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RecordExpectedToBeHandled"/> class.
        /// </summary>
        /// <param name="id">A unique identifier to key against results.</param>
        /// <param name="concern">The concern to check handling for.</param>
        /// <param name="recordFilter">Filter to find the records expected to be handled.</param>
        /// <param name="unacceptableHandlingFilter">Filter to identify an unacceptable handling state (e.g. unacceptable statuses).</param>
        /// <param name="timeSinceRecordCreationThreshold">OPTIONAL amount of time elapsed since the record was created, before flagging a failure, when the record is in an unacceptable handling state.  DEFAULT is to not perform any checks against this threshold.</param>
        /// <param name="timeSinceEnteringUnacceptableStateThreshold">
        /// OPTIONAL amount of time elapsed since the record entered an unacceptable handling state, before flagging a failure.
        /// If there are multiple consecutive handling entries that are unacceptable, the chronologically first entry is used to determine the time when the record entered an unacceptable state
        /// (avoiding a scenario where repeated puts of unacceptable entries push the "start" time forward and perhaps result in the threshold never being exceeded).
        /// DEFAULT is to not perform any checks against this threshold.</param>
        public RecordExpectedToBeHandled(
            string id,
            string concern,
            RecordFilter recordFilter,
            HandlingFilter unacceptableHandlingFilter,
            TimeSpan? timeSinceRecordCreationThreshold = null,
            TimeSpan? timeSinceEnteringUnacceptableStateThreshold = null)
        {
            id.MustForArg(nameof(id)).NotBeNullNorWhiteSpace();
            concern.MustForArg(nameof(concern)).NotBeNullNorWhiteSpace();
            recordFilter.MustForArg(nameof(recordFilter)).NotBeNull();
            unacceptableHandlingFilter.MustForArg(nameof(unacceptableHandlingFilter)).NotBeNull();
            timeSinceRecordCreationThreshold.MustForArg(nameof(timeSinceRecordCreationThreshold)).BeGreaterThanOrEqualToWhenNotNull((TimeSpan?)TimeSpan.Zero);
            timeSinceEnteringUnacceptableStateThreshold.MustForArg(nameof(timeSinceEnteringUnacceptableStateThreshold)).BeGreaterThanOrEqualToWhenNotNull((TimeSpan?)TimeSpan.Zero);

            if ((timeSinceRecordCreationThreshold == null) && (timeSinceEnteringUnacceptableStateThreshold == null))
            {
                throw new ArgumentException(Invariant($"One of {nameof(timeSinceRecordCreationThreshold)} and {nameof(timeSinceEnteringUnacceptableStateThreshold)} must not be null."));
            }

            this.Id = id;
            this.Concern = concern;
            this.RecordFilter = recordFilter;
            this.UnacceptableHandlingFilter = unacceptableHandlingFilter;
            this.TimeSinceRecordCreationThreshold = timeSinceRecordCreationThreshold;
            this.TimeSinceEnteringUnacceptableStateThreshold = timeSinceEnteringUnacceptableStateThreshold;
        }

        /// <summary>
        /// Gets a unique identifier to key against results.
        /// </summary>
        public string Id { get; private set; }

        /// <summary>
        /// Gets the concern to check handling for.
        /// </summary>
        public string Concern { get; private set; }

        /// <summary>
        /// Gets the filter to find the records expected to be handled.
        /// </summary>
        public RecordFilter RecordFilter { get; private set; }

        /// <summary>
        /// Gets the filter to identify an unacceptable handling state (e.g. unacceptable statuses).
        /// </summary>
        public HandlingFilter UnacceptableHandlingFilter { get; private set; }

        /// <summary>
        /// Gets the amount of time elapsed since the record was created, before flagging a failure, when the record is in an unacceptable handling state.
        /// </summary>
        /// <remarks>
        /// If null, then no checks are performed against this threshold.
        /// </remarks>
        public TimeSpan? TimeSinceRecordCreationThreshold { get; private set; }

        /// <summary>
        /// Gets the amount of time elapsed since the record entered an unacceptable handling state, before flagging a failure.
        /// If there are multiple consecutive handling entries that are unacceptable, the chronologically first entry is used to determine the time when the record entered an unacceptable state
        /// (avoiding a scenario where repeated puts of unacceptable entries push the "start" time forward and perhaps result in the threshold never being exceeded).
        /// DEFAULT is to not perform any checks against this threshold.
        /// </summary>
        /// <remarks>
        /// If null, then no checks are performed against this threshold.
        /// </remarks>
        public TimeSpan? TimeSinceEnteringUnacceptableStateThreshold { get; private set; }
    }
}
