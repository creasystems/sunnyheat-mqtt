//-------------------------------------------------------------------------------------------------------
// <copyright file="DailyPlanIndexes.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// Index values of an <c>editDP</c> command.
    /// </summary>
    public static class DailyPlanIndexes
    {
        /// <summary>
        /// Removes the entry identified by the remaining fields.
        /// </summary>
        public const int Remove = -2;

        /// <summary>
        /// Adds a new entry.
        /// </summary>
        public const int Add = -1;
    }
}
