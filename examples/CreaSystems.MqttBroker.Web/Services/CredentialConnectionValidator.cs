//-------------------------------------------------------------------------------------------------------
// <copyright file="CredentialConnectionValidator.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Security.Cryptography;
using CreaSystems.MqttBroker.Web.Models;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Checks the configured user name and password.
    /// </summary>
    public sealed class CredentialConnectionValidator : IMqttConnectionValidator
    {
        #region Variables

        /// <summary>
        /// The expected user name.
        /// </summary>
        private readonly string _userName;

        /// <summary>
        /// The expected password as UTF-8 bytes.
        /// </summary>
        private readonly byte[] _password;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="CredentialConnectionValidator"/> class.
        /// </summary>
        /// <param name="options">The expected credentials.</param>
        public CredentialConnectionValidator(BrokerAuthenticationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _userName = options.UserName;
            _password = System.Text.Encoding.UTF8.GetBytes(options.Password);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Compares credentials in constant time.
        /// </summary>
        /// <param name="userName">The user name from the CONNECT packet.</param>
        /// <param name="password">The password from the CONNECT packet.</param>
        /// <returns><see langword="true"/> when credentials match.</returns>
        public bool Validate(string? userName, string? password)
        {
            if (!string.Equals(userName, _userName, StringComparison.Ordinal))
            {
                return false;
            }

            byte[] actual = System.Text.Encoding.UTF8.GetBytes(password ?? string.Empty);

            return actual.Length == _password.Length && CryptographicOperations.FixedTimeEquals(actual, _password);
        }

        #endregion
    }
}
