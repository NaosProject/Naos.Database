// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExistingRecordStrategy.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    /// <summary>
    /// Strategy on how to handle an existing record encountered during a write.
    /// </summary>
    public enum ExistingRecordStrategy
    {
        /// <summary>
        /// Unknown (default).
        /// </summary>
        Unknown,

        /// <summary>
        /// Do not apply any strategy, will put a new record regardless of any existing records.
        /// </summary>
        None,

        /// <summary>
        /// Do not write if found by identifier
        /// </summary>
        DoNotWriteIfFoundById,

        /// <summary>
        /// Do not write if found by identifier and type
        /// </summary>
        DoNotWriteIfFoundByIdAndType,

        /// <summary>
        /// Do not write if found by identifier and type and content
        /// </summary>
        DoNotWriteIfFoundByIdAndTypeAndContent,

        /// <summary>
        /// Throw if found by identifier
        /// </summary>
        ThrowIfFoundById,

        /// <summary>
        /// Throw if found by identifier and type
        /// </summary>
        ThrowIfFoundByIdAndType,

        /// <summary>
        /// Throw if found by identifier and type and content
        /// </summary>
        ThrowIfFoundByIdAndTypeAndContent,

        /// <summary>
        /// Put the record and then, if records with the same identifier are found, prune the oldest of them
        /// so that the specified record retention count is the total number of records retained (including the record being put).
        /// A record retention count of 0 behaves like 1 (only the record being put is retained).
        /// </summary>
        PruneIfFoundById,

        /// <summary>
        /// Put the record and then, if records with the same identifier and type are found, prune the oldest of them
        /// so that the specified record retention count is the total number of records retained (including the record being put).
        /// A record retention count of 0 behaves like 1 (only the record being put is retained).
        /// </summary>
        PruneIfFoundByIdAndType,
    }
}
