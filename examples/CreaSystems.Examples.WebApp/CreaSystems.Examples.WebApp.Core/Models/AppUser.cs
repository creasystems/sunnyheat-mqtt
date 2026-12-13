//-------------------------------------------------------------------------------------------------------
// <copyright file="AppUser.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.Examples.WebApp.Core.Models
{
    /// <summary>
    /// An application user account.
    /// </summary>
    public sealed class AppUser
    {
        #region Properties

        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the login name.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password hash.
        /// </summary>
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the user may manage rooms and users.
        /// </summary>
        public bool IsAdmin { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is built-in and cannot be removed.
        /// </summary>
        public bool IsBuiltIn { get; set; }

        #endregion
    }
}
