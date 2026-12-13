//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterState.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using CreaSystems.Examples.WebApp.Core.Models.Protocol;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models
{
    /// <summary>
    /// The latest known values of one heater. Kept in memory only.
    /// </summary>
    public sealed class HeaterState
    {
        #region Properties

        /// <summary>
        /// Gets or sets the last reported state.
        /// </summary>
        public CurrentStateValue? CurrentState { get; set; }

        /// <summary>
        /// Gets or sets the last reported device information.
        /// </summary>
        public DeviceInfoValue? DeviceInfo { get; set; }

        /// <summary>
        /// Gets or sets the calendar week of <see cref="DailyPlan"/>.
        /// </summary>
        public int? DailyPlanWeek { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the next received entry replaces <see cref="DailyPlan"/>.
        /// </summary>
        public bool DailyPlanRefreshPending { get; set; }

        /// <summary>
        /// Gets the daily plan entries received for <see cref="DailyPlanWeek"/>.
        /// </summary>
        public List<DailyPlanEntry> DailyPlan { get; } = [];

        /// <summary>
        /// Gets or sets the time of the last received message.
        /// </summary>
        public DateTimeOffset? LastSeenAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the heater counts as online.
        /// </summary>
        public bool IsOnline { get; set; }

        #endregion
    }
}
