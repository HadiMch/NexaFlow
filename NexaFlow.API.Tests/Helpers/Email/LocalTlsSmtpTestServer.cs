using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace NexaFlow.API.Tests.Helpers.Email;

internal sealed class LocalTlsSmtpTestServer : IAsyncDisposable
{
    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly X509Certificate2 certificate;
    private readonly Task serverTask;

    public int Port { get; }
    public string CertificateThumbprint => certificate.Thumbprint;

    public LocalTlsSmtpTestServer()
    {
        certificate = CreateCertificate();

        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        Port = ((IPEndPoint)listener.LocalEndpoint).Port;

        serverTask = RunAsync(cancellation.Token);
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            using var client =
                await listener.AcceptTcpClientAsync(token);

            using var stream = client.GetStream();

            using var sslStream = new SslStream(stream);

            await sslStream.AuthenticateAsServerAsync(
                new SslServerAuthenticationOptions
                {
                    ServerCertificate = certificate,
                    EnabledSslProtocols =
                        SslProtocols.Tls12 |
                        SslProtocols.Tls13
                },
                token);
        }
        catch (AuthenticationException)
        {
            // Expected when the client rejects the certificate.
        }
        catch (IOException)
        {
            // Expected when the client terminates the handshake.
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
        }
        catch (SocketException)
            when (token.IsCancellationRequested)
        {
        }
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            "CN=localhost",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        var subjectAlternativeName =
            new SubjectAlternativeNameBuilder();

        subjectAlternativeName.AddDnsName("localhost");
        subjectAlternativeName.AddIpAddress(IPAddress.Loopback);

        request.CertificateExtensions.Add(
            subjectAlternativeName.Build());

        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(
                false,
                false,
                0,
                true));

        request.CertificateExtensions.Add(
            new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature |
                X509KeyUsageFlags.KeyEncipherment,
                true));

        request.CertificateExtensions.Add(
            new X509EnhancedKeyUsageExtension(
                new OidCollection
                {
                    new Oid("1.3.6.1.5.5.7.3.1")
                },
                false));

        using var generatedCertificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddHours(1));

        if (!OperatingSystem.IsWindows())
        {
            return new X509Certificate2(generatedCertificate);
        }

        var password = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var certificateData = generatedCertificate.Export(
            X509ContentType.Pkcs12,
            password);

        try
        {
            return X509CertificateLoader.LoadPkcs12(
                certificateData,
                password,
                X509KeyStorageFlags.UserKeySet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(certificateData);
        }
    }

    public async ValueTask DisposeAsync()
    {
        cancellation.Cancel();
        listener.Stop();

        try
        {
            await serverTask;
        }
        finally
        {
            certificate.Dispose();
            cancellation.Dispose();
        }
    }
}