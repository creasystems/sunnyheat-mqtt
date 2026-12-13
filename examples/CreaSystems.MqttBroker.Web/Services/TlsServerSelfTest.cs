//-------------------------------------------------------------------------------------------------------
// <copyright file="TlsServerSelfTest.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Validates that a certificate can be used as a TLS server certificate on Windows.
    /// </summary>
    internal static class TlsServerSelfTest
    {
        #region Methods

        /// <summary>
        /// Runs a loopback TLS handshake using the supplied server certificate.
        /// </summary>
        /// <param name="serverCertificate">The certificate to test.</param>
        /// <param name="logger">The logger.</param>
        /// <returns><see langword="true"/> when the handshake succeeds.</returns>
        public static async Task<bool> TryValidateAsync(X509Certificate2 serverCertificate, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(serverCertificate);
            ArgumentNullException.ThrowIfNull(logger);

            using TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));

            try
            {
                Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync(timeout.Token).AsTask();
                Task clientTask = RunClientHandshakeAsync(port, timeout.Token);
                using TcpClient serverTcp = await acceptTask.ConfigureAwait(false);
                using SslStream serverSsl = new(serverTcp.GetStream(), leaveInnerStreamOpen: false);
                SslServerAuthenticationOptions serverOptions = new()
                {
                    ServerCertificate = serverCertificate,
                    ClientCertificateRequired = false,
                    EnabledSslProtocols = SslProtocols.Tls12,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                };

                await serverSsl.AuthenticateAsServerAsync(serverOptions, timeout.Token).ConfigureAwait(false);

                await clientTask.ConfigureAwait(false);
                return true;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "MQTT TLS server certificate self-test failed.");
                return false;
            }
            finally
            {
                listener.Stop();
            }
        }

        /// <summary>
        /// Runs the client side of the loopback TLS handshake.
        /// </summary>
        /// <param name="port">The local port the server listens on.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private static async Task RunClientHandshakeAsync(int port, CancellationToken cancellationToken)
        {
            await Task.Delay(50, cancellationToken).ConfigureAwait(false);
            using TcpClient clientTcp = new();
            await clientTcp.ConnectAsync(IPAddress.Loopback, port, cancellationToken).ConfigureAwait(false);
            using SslStream clientSsl = new(clientTcp.GetStream(), leaveInnerStreamOpen: false, (_, _, _, _) => true);
            await clientSsl.AuthenticateAsClientAsync(
                "sunnyheat-mqtt",
                clientCertificates: null,
                enabledSslProtocols: SslProtocols.Tls12,
                checkCertificateRevocation: false).ConfigureAwait(false);
        }

        #endregion
    }
}
