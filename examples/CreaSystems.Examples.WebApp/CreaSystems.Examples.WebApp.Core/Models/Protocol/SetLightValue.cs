//-------------------------------------------------------------------------------------------------------
// <copyright file="SetLightValue.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// The <c>value</c> of a <c>setLight</c> message.
    /// </summary>
    public sealed class SetLightValue
    {
        #region Properties

        /// <summary>
        /// Gets or sets the light state, 1 for on and 0 for off.
        /// </summary>
        public int Light { get; set; }

        #endregion
    }
}
