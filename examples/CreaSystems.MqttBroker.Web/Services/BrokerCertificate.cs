//-------------------------------------------------------------------------------------------------------
// <copyright file="BrokerCertificate.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CreaSystems.MqttBroker.Web.Models;
using Microsoft.Extensions.Options;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Loads or creates the self-signed certificate of the TLS endpoint.
    /// </summary>
    public sealed class BrokerCertificate : IDisposable
    {
        #region Variables

        /// <summary>
        /// The RSA key size of a newly created certificate.
        /// </summary>
        private const int _keySize = 2048;

        /// <summary>
        /// The validity period of a newly created certificate in years.
        /// </summary>
        private const int _validYears = 5;

        /// <summary>
        /// The subject of a newly created certificate.
        /// </summary>
        private const string _certificateSubject = "CN=sunnyheat-mqtt";

        /// <summary>
        /// The file extension of the encrypted password sidecar.
        /// </summary>
        private const string _pwdFileSuffix = ".pwd";

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="BrokerCertificate"/> class.
        /// </summary>
        /// <param name="options">The broker configuration.</param>
        public BrokerCertificate(IOptions<BrokerOptions> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            BrokerTlsOptions tls = options.Value.Tls;
            IsEnabled = tls.Enabled;

            if (!IsEnabled)
            {
                return;
            }

            string certificatePath = string.IsNullOrWhiteSpace(tls.CertificatePath)
                ? BrokerTlsOptions.DefaultCertificatePath
                : tls.CertificatePath;

            CertificatePath = Path.GetFullPath(certificatePath);
            PublicCertificatePath = Path.ChangeExtension(CertificatePath, ".cer");

            try
            {
                string password = ResolvePassword(tls.CertificatePassword, CertificatePath);

                if (!File.Exists(CertificatePath))
                {
                    Create(CertificatePath, PublicCertificatePath, password);
                }

                Certificate = LoadPkcs12(CertificatePath, password);

                if (!Certificate.HasPrivateKey)
                {
                    Certificate.Dispose();
                    Certificate = null;
                    LoadError = "MQTT TLS certificate has no private key. Regenerate App_Data/mqtt-broker.pfx.";
                }
                else
                {
                    Thumbprint = Certificate.Thumbprint;
                    PfxPassword = password;
                }
            }
            catch (Exception exception)
            {
                LoadError =
                    $"MQTT TLS certificate could not be loaded from '{CertificatePath}'. "
                    + "On IIS set MqttBroker:Tls:CertificatePassword in appsettings and do not deploy *.pfx.pwd from another PC. "
                    + exception.Message;
            }
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the TLS endpoint is enabled.
        /// </summary>
        public bool IsEnabled { get; }

        /// <summary>
        /// Gets the server certificate, or <see langword="null"/> when TLS is disabled.
        /// </summary>
        public X509Certificate2? Certificate { get; }

        /// <summary>
        /// Gets the certificate thumbprint.
        /// </summary>
        public string Thumbprint { get; } = string.Empty;

        /// <summary>
        /// Gets the full path of the PKCS#12 file.
        /// </summary>
        public string CertificatePath { get; } = string.Empty;

        /// <summary>
        /// Gets the full path of the public certificate file.
        /// </summary>
        public string PublicCertificatePath { get; } = string.Empty;

        /// <summary>
        /// Gets a load error when <see cref="Certificate"/> is null while TLS is enabled.
        /// </summary>
        public string? LoadError { get; }

        /// <summary>
        /// Gets the PKCS#12 password used to load <see cref="Certificate"/>.
        /// </summary>
        internal string? PfxPassword { get; private set; }

        #endregion

        #region Methods

        /// <inheritdoc />
        public void Dispose() => Certificate?.Dispose();

        /// <summary>
        /// Returns the configured password or the one stored next to the certificate.
        /// </summary>
        /// <param name="configuredPassword">The password from configuration, if any.</param>
        /// <param name="certificatePath">The path of the PKCS#12 file.</param>
        /// <returns>The password used to open the certificate.</returns>
        private static string ResolvePassword(string configuredPassword, string certificatePath)
        {
            if (!string.IsNullOrWhiteSpace(configuredPassword))
            {
                return configuredPassword;
            }

            string passwordPath = certificatePath + _pwdFileSuffix;

            if (File.Exists(passwordPath))
            {
                try
                {
                    byte[] protectedPassword = Convert.FromBase64String(File.ReadAllText(passwordPath));
                    return System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.CurrentUser));
                }
                catch (CryptographicException)
                {
                    // Password file was created under another Windows user or machine (typical after deploy from dev PC).
                }
            }

            if (File.Exists(certificatePath))
            {
                throw new InvalidOperationException(
                    "Set MqttBroker:Tls:CertificatePassword in appsettings and remove the *.pfx.pwd file from the server.");
            }

            string password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            string? directory = Path.GetDirectoryName(certificatePath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            try
            {
                byte[] protectedBytes = ProtectedData.Protect(
                    System.Text.Encoding.UTF8.GetBytes(password),
                    null,
                    DataProtectionScope.CurrentUser);
                File.WriteAllText(passwordPath, Convert.ToBase64String(protectedBytes));
            }
            catch (CryptographicException)
            {
                throw new InvalidOperationException(
                    "Set MqttBroker:Tls:CertificatePassword in appsettings before enabling TLS under IIS.");
            }

            return password;
        }

        /// <summary>
        /// Creates a self-signed server certificate for localhost and this machine.
        /// </summary>
        /// <param name="certificatePath">The path of the PKCS#12 file to write.</param>
        /// <param name="publicCertificatePath">The path of the public certificate file to write.</param>
        /// <param name="password">The password protecting the PKCS#12 file.</param>
        private static void Create(string certificatePath, string publicCertificatePath, string password)
        {
            using var key = RSA.Create(_keySize);
            CertificateRequest request = new(_certificateSubject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
            request.CertificateExtensions.Add(BuildAlternativeNames());

            DateTimeOffset now = DateTimeOffset.UtcNow;
            using X509Certificate2 generated = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(_validYears));
            string? directory = Path.GetDirectoryName(certificatePath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            byte[] pfxBytes = ExportPfx(generated, key, password);
            File.WriteAllBytes(certificatePath, pfxBytes);
            File.WriteAllBytes(publicCertificatePath, generated.Export(X509ContentType.Cert));
        }

        /// <summary>
        /// Loads PKCS#12 into memory without persisting the key in the machine store (required for IIS app pool identities).
        /// </summary>
        /// <param name="certificatePath">The path of the PKCS#12 file.</param>
        /// <param name="password">The file password.</param>
        /// <returns>The loaded certificate.</returns>
        private static X509Certificate2 LoadPkcs12(string certificatePath, string password)
        {
            X509KeyStorageFlags[] flagSets =
            [
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet,
            ];

            List<string> errors = [];

            foreach (X509KeyStorageFlags flags in flagSets)
            {
                try
                {
                    return X509CertificateLoader.LoadPkcs12FromFile(certificatePath, password, flags);
                }
                catch (UnauthorizedAccessException)
                {
                    throw new UnauthorizedAccessException(
                        $"Access to '{certificatePath}' was denied. Grant the IIS app pool identity Read permission on App_Data and the PFX file.");
                }
                catch (CryptographicException exception)
                {
                    errors.Add($"{flags}: {exception.Message}");
                }
            }

            throw new CryptographicException(
                "Could not open the PFX. Ensure MqttBroker:Tls:CertificatePassword matches the file. "
                + string.Join(" | ", errors));
        }

        /// <summary>
        /// Exports a PKCS#12 blob; Windows often rejects a direct export of <see cref="CertificateRequest.CreateSelfSigned"/> results.
        /// </summary>
        /// <param name="certificate">The certificate to export.</param>
        /// <param name="privateKey">The private key.</param>
        /// <param name="password">The export password.</param>
        /// <returns>The PKCS#12 bytes.</returns>
        private static byte[] ExportPfx(X509Certificate2 certificate, RSA privateKey, string password)
        {
            try
            {
                return certificate.Export(X509ContentType.Pfx, password);
            }
            catch (CryptographicException)
            {
                using X509Certificate2 exportable = certificate.CopyWithPrivateKey(privateKey);
                return exportable.Export(X509ContentType.Pfx, password);
            }
        }

        /// <summary>
        /// Adds DNS and IP names so clients can check the certificate against this computer.
        /// </summary>
        /// <returns>The subject alternative name extension.</returns>
        private static X509Extension BuildAlternativeNames()
        {
            SubjectAlternativeNameBuilder names = new();
            names.AddDnsName("localhost");
            names.AddDnsName(Dns.GetHostName());
            names.AddIpAddress(IPAddress.Loopback);

            foreach (IPAddress address in Dns.GetHostAddresses(Dns.GetHostName()))
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    names.AddIpAddress(address);
                }
            }

            return names.Build();
        }

        #endregion
    }
}
