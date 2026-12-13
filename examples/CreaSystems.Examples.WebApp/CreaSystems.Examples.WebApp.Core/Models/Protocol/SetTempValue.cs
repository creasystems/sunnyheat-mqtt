//-------------------------------------------------------------------------------------------------------
// <copyright file="SetTempValue.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// The <c>value</c> of a <c>setTemp</c> message.
    /// </summary>
    public sealed class SetTempValue
    {
        #region Properties

        /// <summary>
        /// Gets or sets the target temperature in degrees Celsius, steps of 0.5.
        /// </summary>
        public double TargetTemp { get; set; }

        #endregion
    }
}
