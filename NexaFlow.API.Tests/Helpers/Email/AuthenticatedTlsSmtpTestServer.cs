using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace NexaFlow.API.Tests.Helpers.Email;

internal sealed class AuthenticatedTlsSmtpTestServer : IAsyncDisposable
{
    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly X509Certificate2 certificate;
    private readonly Task serverTask;

    private readonly ConcurrentQueue<string> commands = new();

    public int Port { get; }

    public string CertificateThumbprint => certificate.Thumbprint;

    public string[] Commands => commands.ToArray();

    public bool Authenticated { get; private set; }

    public bool Encrypted { get; private set; }

    public string? ReceivedMessage { get; private set; }

    public AuthenticatedTlsSmtpTestServer()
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
            using var tls = new SslStream(stream);

            await tls.AuthenticateAsServerAsync(
                new SslServerAuthenticationOptions
                {
                    ServerCertificate = certificate,
                    EnabledSslProtocols =
                        SslProtocols.Tls12 |
                        SslProtocols.Tls13
                },
                token);

            Encrypted = tls.IsEncrypted;

            using var reader = new StreamReader(
                tls,
                Encoding.ASCII,
                leaveOpen: true);

            using var writer = new StreamWriter(
                tls,
                Encoding.ASCII,
                leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\r\n"
            };

            await writer.WriteLineAsync(
                "220 localhost NexaFlow TLS SMTP server");

            while (!token.IsCancellationRequested)
            {
                var command = await reader.ReadLineAsync(token);

                if (command is null)
                {
                    break;
                }

                if (command.StartsWith(
                    "AUTH ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    commands.Enqueue("AUTH");

                    Authenticated =
                        await AuthenticateAsync(
                            command,
                            reader,
                            writer,
                            token);

                    await writer.WriteLineAsync(
                        Authenticated
                            ? "235 Authentication successful"
                            : "535 Authentication failed");

                    continue;
                }

                commands.Enqueue(command);

                if (command.StartsWith(
                    "EHLO ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250-localhost");
                    await writer.WriteLineAsync("250 AUTH PLAIN");
                }
                else if (command.StartsWith(
                    "MAIL FROM:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync(
                        Authenticated
                            ? "250 Sender accepted"
                            : "530 Authentication required");
                }
                else if (command.StartsWith(
                    "RCPT TO:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync(
                        Authenticated
                            ? "250 Recipient accepted"
                            : "530 Authentication required");
                }
                else if (command.Equals(
                    "DATA",
                    StringComparison.OrdinalIgnoreCase))
                {
                    if (!Authenticated)
                    {
                        await writer.WriteLineAsync(
                            "530 Authentication required");

                        continue;
                    }

                    await writer.WriteLineAsync(
                        "354 End message with a single dot");

                    ReceivedMessage =
                        await ReadMessageAsync(reader, token);

                    await writer.WriteLineAsync(
                        "250 Message accepted");
                }
                else if (command.Equals(
                    "QUIT",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 Goodbye");
                    break;
                }
                else
                {
                    await writer.WriteLineAsync(
                        "502 Command not supported");
                }
            }
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
        }
        catch (SocketException)
            when (token.IsCancellationRequested)
        {
        }
        catch (IOException)
            when (token.IsCancellationRequested)
        {
        }
    }

    private static async Task<bool> AuthenticateAsync(
        string command,
        StreamReader reader,
        StreamWriter writer,
        CancellationToken token)
    {
        var parts = command.Split(' ', 3);

        if (parts.Length < 2 ||
            !parts[1].Equals(
                "PLAIN",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string? payload;

        if (parts.Length == 3)
        {
            payload = parts[2];
        }
        else
        {
            await writer.WriteLineAsync("334 ");

            payload = await reader.ReadLineAsync(token);
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        try
        {
            var decoded = Encoding.UTF8.GetString(
                Convert.FromBase64String(payload));

            return decoded == "\0test-user\0test-password";
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static async Task<string> ReadMessageAsync(
        StreamReader reader,
        CancellationToken token)
    {
        var message = new StringBuilder();

        while (true)
        {
            var line = await reader.ReadLineAsync(token);

            if (line is null)
            {
                throw new IOException(
                    "SMTP message transmission was interrupted.");
            }

            if (line == ".")
            {
                break;
            }

            if (line.StartsWith("..", StringComparison.Ordinal))
            {
                line = line[1..];
            }

            message.Append(line).Append("\r\n");
        }

        return message.ToString();
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            "CN=localhost",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        var san = new SubjectAlternativeNameBuilder();

        san.AddDnsName("localhost");
        san.AddIpAddress(IPAddress.Loopback);

        request.CertificateExtensions.Add(san.Build());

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