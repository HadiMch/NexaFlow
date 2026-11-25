using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace NexaFlow.API.Tests.Helpers.Email;

internal sealed class LocalSmtpTestServer : IAsyncDisposable
{
    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly ConcurrentQueue<string> commands = new();
    private readonly Task serverTask;

    public int Port { get; }

    public string[] Commands => commands.ToArray();

    public LocalSmtpTestServer()
    {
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

            using var reader = new StreamReader(
                stream,
                Encoding.ASCII,
                leaveOpen: true);

            using var writer = new StreamWriter(
                stream,
                Encoding.ASCII,
                leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\r\n"
            };

            await writer.WriteLineAsync(
                "220 localhost NexaFlow SMTP test server");

            while (!token.IsCancellationRequested)
            {
                var command = await reader.ReadLineAsync(token);

                if (command is null)
                {
                    break;
                }

                commands.Enqueue(command);

                if (command.StartsWith(
                    "EHLO ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    // Deliberately omit STARTTLS support.
                    await writer.WriteLineAsync("250-localhost");
                    await writer.WriteLineAsync("250 AUTH PLAIN LOGIN");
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
            cancellation.Dispose();
        }
    }
}