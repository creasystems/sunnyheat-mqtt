//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterMessage.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// The common envelope of every heater message.
    /// </summary>
    /// <typeparam name="TValue">The type of the <c>value</c> object.</typeparam>
    public sealed class HeaterMessage<TValue>
    {
        #region Properties

        /// <summary>
        /// Gets or sets the message key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the device type.
        /// </summary>
        public int Type { get; set; }

        /// <summary>
        /// Gets or sets the device identifier.
        /// </summary>
        public int DeviceId { get; set; }

        /// <summary>
        /// Gets or sets the message value.
        /// </summary>
        public TValue? Value { get; set; }

        #endregion
    }
}
