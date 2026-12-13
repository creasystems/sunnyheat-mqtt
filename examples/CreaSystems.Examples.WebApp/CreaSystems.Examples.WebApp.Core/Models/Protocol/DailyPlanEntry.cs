//-------------------------------------------------------------------------------------------------------
// <copyright file="DailyPlanEntry.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Text.Json.Serialization;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// One switching point of the heater daily plan.
    /// </summary>
    public sealed class DailyPlanEntry
    {
        #region Properties

        /// <summary>
        /// Gets or sets the entry index. <see cref="DailyPlanIndexes.Add"/> adds, <see cref="DailyPlanIndexes.Remove"/> removes, zero or greater edits.
        /// </summary>
        [JsonPropertyName("i")]
        public int Index { get; set; }

        /// <summary>
        /// Gets or sets the calendar week.
        /// </summary>
        [JsonPropertyName("cw")]
        public int CalendarWeek { get; set; }

        /// <summary>
        /// Gets or sets the weekday, Monday = 0.
        /// </summary>
        [JsonPropertyName("wd")]
        public int Weekday { get; set; }

        /// <summary>
        /// Gets or sets the hour.
        /// </summary>
        [JsonPropertyName("hr")]
        public int Hour { get; set; }

        /// <summary>
        /// Gets or sets the minute.
        /// </summary>
        [JsonPropertyName("min")]
        public int Minute { get; set; }

        /// <summary>
        /// Gets or sets the target temperature.
        /// </summary>
        [JsonPropertyName("temp")]
        public double Temperature { get; set; }

        /// <summary>
        /// Gets or sets the light state, 1 for on and 0 for off.
        /// </summary>
        [JsonPropertyName("li")]
        public int Light { get; set; }

        #endregion
    }
}
