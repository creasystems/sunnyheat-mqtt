//-------------------------------------------------------------------------------------------------------
// <copyright file="Pkcs12CertificateProvider.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using MQTTnet.Certificates;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Loads a PKCS#12 file for MQTTnet TLS with Windows-compatible key storage.
    /// </summary>
    internal sealed class Pkcs12CertificateProvider : ICertificateProvider, IDisposable
    {
        #region Variables

        /// <summary>
        /// The key storage flag combinations tried when loading the PKCS#12 file.
        /// </summary>
        private static readonly X509KeyStorageFlags[] _loadFlagSets =
        [
            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet,
            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet,
            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet,
        ];

        /// <summary>
        /// The PKCS#12 file bytes read at construction.
        /// </summary>
        private readonly byte[] _pfxBytes;

        /// <summary>
        /// The PKCS#12 password.
        /// </summary>
        private readonly string _password;

        /// <summary>
        /// The cached certificate instance.
        /// </summary>
        private X509Certificate2? _certificate;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="Pkcs12CertificateProvider"/> class.
        /// </summary>
        /// <param name="certificatePath">The path of the PFX file.</param>
        /// <param name="password">The file password.</param>
        public Pkcs12CertificateProvider(string certificatePath, string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(certificatePath);
            ArgumentNullException.ThrowIfNull(password);
            _pfxBytes = File.ReadAllBytes(certificatePath);
            _password = password;
        }

        #endregion

        #region Methods

        /// <inheritdoc />
        public void Dispose() => _certificate?.Dispose();

        /// <summary>
        /// Returns the server certificate, loading it on first access.
        /// </summary>
        /// <returns>The certificate with a private key.</returns>
        public X509Certificate2 GetCertificate()
        {
            if (_certificate is not null)
            {
                return _certificate;
            }

            List<string> errors = [];

            foreach (X509KeyStorageFlags flags in _loadFlagSets)
            {
                try
                {
                    X509Certificate2 loaded = X509CertificateLoader.LoadPkcs12(_pfxBytes, _password, flags);

                    if (!loaded.HasPrivateKey)
                    {
                        loaded.Dispose();
                        errors.Add($"{flags}: no private key.");
                        continue;
                    }

                    _certificate = loaded;

                    return _certificate;
                }
                catch (CryptographicException exception)
                {
                    errors.Add($"{flags}: {exception.Message}");
                }
            }

            throw new CryptographicException(
                "Could not load PKCS#12 for the MQTT TLS server. "
                + string.Join(" | ", errors));
        }

        #endregion
    }
}
