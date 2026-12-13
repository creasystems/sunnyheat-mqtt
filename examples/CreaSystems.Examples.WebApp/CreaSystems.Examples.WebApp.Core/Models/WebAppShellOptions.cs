//-------------------------------------------------------------------------------------------------------
// <copyright file="WebAppShellOptions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.Examples.WebApp.Core.Models
{
    /// <summary>
    /// Branding and shell text shown in the shared layout.
    /// </summary>
    public sealed class WebAppShellOptions
    {
        #region Variables

        /// <summary>
        /// The configuration section name.
        /// </summary>
        public const string _sectionName = "WebAppShell";

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the primary brand text in the header.
        /// </summary>
        public string BrandTitle { get; set; } = "Web";

        /// <summary>
        /// Gets or sets optional accent text rendered highlighted after <see cref="BrandTitle"/>.
        /// </summary>
        public string? BrandAccent { get; set; }

        /// <summary>
        /// Gets or sets the version text shown on the rooms page.
        /// </summary>
        public string? VersionLabel { get; set; }

        #endregion
    }
}
