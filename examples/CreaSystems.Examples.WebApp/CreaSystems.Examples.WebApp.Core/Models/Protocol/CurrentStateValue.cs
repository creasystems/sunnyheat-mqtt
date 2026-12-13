//-------------------------------------------------------------------------------------------------------
// <copyright file="CurrentStateValue.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// The <c>value</c> of a <c>currentState</c> message.
    /// </summary>
    public sealed class CurrentStateValue
    {
        #region Properties

        /// <summary>
        /// Sentinel for sensors or outputs that are not present on the heater.
        /// </summary>
        public const int NotAvailable = -1;

        /// <summary>
        /// <see cref="CurrentLight"/> value when the heater has no light output.
        /// </summary>
        public const int LightNotAvailable = NotAvailable;

        /// <summary>
        /// Gets or sets the target temperature in degrees Celsius.
        /// </summary>
        public double TargetTemp { get; set; }

        /// <summary>
        /// Gets or sets the measured room temperature in degrees Celsius.
        /// </summary>
        public double CurrentTemp { get; set; }

        /// <summary>
        /// Gets or sets the current output level in percent, from 0 to 100.
        /// </summary>
        public int CurrentSetpoint { get; set; }

        /// <summary>
        /// Gets or sets the WiFi signal strength.
        /// </summary>
        public int Rssi { get; set; }

        /// <summary>
        /// Gets or sets the light state: 1 for on, 0 for off, or <see cref="LightNotAvailable"/> when the heater has no light.
        /// </summary>
        public int CurrentLight { get; set; }

        /// <summary>
        /// Gets a value indicating whether light state and control apply for this heater.
        /// </summary>
        public bool IsLightAvailable => CurrentLight != LightNotAvailable;

        /// <summary>
        /// Gets or sets the window state: 1 open, 0 closed, or <see cref="NotAvailable"/> without a window sensor.
        /// </summary>
        public int Window { get; set; }

        /// <summary>
        /// Gets a value indicating whether a window sensor is reported.
        /// </summary>
        public bool IsWindowAvailable => Window != NotAvailable;

        /// <summary>
        /// Gets or sets the relative humidity in percent (0–100), or <see cref="NotAvailable"/> without a sensor.
        /// </summary>
        public int Humidity { get; set; }

        /// <summary>
        /// Gets a value indicating whether a humidity sensor is reported.
        /// </summary>
        public bool IsHumidityAvailable => Humidity != NotAvailable;

        #endregion
    }
}
