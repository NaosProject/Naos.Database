// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordNotFoundStrategy.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    /// <summary>
    /// Determines what to do when no records were found.
    /// </summary>
    public enum RecordNotFoundStrategy
    {
        /// <summary>
        /// Unknown (default).
        /// </summary>
        Unknown,

        /// <summary>
        /// Returns default of queried type unless that type is a collection.
        /// Collections are returned as empty (they are not null).
        /// </summary>
        ReturnDefault,

        /// <summary>
        /// Throw exception.
        /// </summary>
        Throw,
    }
}
