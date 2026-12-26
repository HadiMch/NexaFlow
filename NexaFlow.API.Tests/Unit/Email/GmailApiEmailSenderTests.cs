using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using NexaFlow.API.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class GmailApiEmailSenderTests
{
    private const string GmailScope =
        "https://www.googleapis.com/auth/gmail.send";

    private const string ValidToken =
        """
        {"access_token":"test-access-token","token_type":"Bearer","scope":"https://www.googleapis.com/auth/gmail.send"}
        """;

    [Fact]
    public async Task ValidMessage_UsesHttpsAndPreservesMimeContent()
    {
        using var handler = new RecordingHandler(
            (HttpStatusCode.OK, ValidToken),
            (HttpStatusCode.OK, """{"id":"test-message-id"}"""));

        using var client = new HttpClient(handler);

        await CreateSender(client).SendAsync(CreateMessage());

        Assert.Equal(2, handler.Requests.Count);

        var refresh = handler.Requests[0];

        Assert.Equal(HttpMethod.Post, refresh.Method);
        Assert.Equal("https://oauth2.googleapis.com/token", refresh.Url);
        Assert.Null(refresh.Authorization);
        Assert.Contains("grant_type=refresh_token", refresh.Body);
        Assert.Contains("refresh_token=test-refresh-token", refresh.Body);

        var send = handler.Requests[1];

        Assert.Equal(HttpMethod.Post, send.Method);
        Assert.Equal(
            "https://gmail.googleapis.com/gmail/v1/users/me/messages/send",
            send.Url);

        Assert.Equal("Bearer test-access-token", send.Authorization);

        using var json = JsonDocument.Parse(send.Body);

        var raw = json.RootElement.GetProperty("raw").GetString()!;

        raw = raw.Replace('-', '+').Replace('_', '/');
        raw += new string('=', (4 - raw.Length % 4) % 4);

        using var stream = new MemoryStream(Convert.FromBase64String(raw));

        var mime = MimeMessage.Load(stream);

        Assert.Equal("sender@example.com", mime.From.Mailboxes.Single().Address);
        Assert.Equal("recipient@example.com", mime.To.Mailboxes.Single().Address);
        Assert.Equal("NexaFlow test", mime.Subject);
        Assert.Contains("test-text", mime.TextBody ?? "");
        Assert.Contains("test-html", mime.HtmlBody ?? "");
    }

    [Theory]
    [InlineData(401, true)]
    [InlineData(429, true)]
    [InlineData(401, false)]
    [InlineData(429, false)]
    [InlineData(503, false)]
    public async Task ProviderFailure_IsSanitized(int status, bool tokenFailure)
    {
        var failure = ((HttpStatusCode)status,
            """{"error":"private-provider-response"}""");

        using var handler = tokenFailure
            ? new RecordingHandler(failure)
            : new RecordingHandler((HttpStatusCode.OK, ValidToken), failure);

        using var client = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => CreateSender(client).SendAsync(CreateMessage()));

        Assert.Equal(tokenFailure ? 1 : 2, handler.Requests.Count);

        Assert.DoesNotContain("private-provider-response", exception.ToString());
        Assert.DoesNotContain("test-refresh-token", exception.ToString());
        Assert.DoesNotContain("test-client-secret", exception.ToString());
        Assert.DoesNotContain("test-access-token", exception.ToString());
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public async Task ExcessiveOAuthScope_IsRejectedBeforeTransmission()
    {
        var payload =
            """
            {"access_token":"test-access-token","token_type":"Bearer","scope":"https://mail.google.com/"}
            """;

        using var handler = new RecordingHandler(
            (HttpStatusCode.OK, payload));

        using var client = new HttpClient(handler);

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => CreateSender(client).SendAsync(CreateMessage()));

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task InvalidRecipient_DoesNotContactGoogle()
    {
        using var handler = new RecordingHandler();
        using var client = new HttpClient(handler);

        var message = CreateMessage() with
        {
            ToAddress = "invalid-recipient"
        };

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => CreateSender(client).SendAsync(message));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CancelledRequest_DoesNotContactGoogle()
    {
        using var handler = new RecordingHandler();
        using var client = new HttpClient(handler);
        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateSender(client).SendAsync(
                CreateMessage(), cancellation.Token));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task MissingProviderMessageId_IsNotReportedAsSuccess()
    {
        using var handler = new RecordingHandler(
            (HttpStatusCode.OK, ValidToken),
            (HttpStatusCode.OK, "{}"));

        using var client = new HttpClient(handler);

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => CreateSender(client).SendAsync(CreateMessage()));
    }

    [Fact]
    public void GmailConfiguration_DoesNotRequireSmtpCredentials()
    {
        var result = new EmailOptionsValidator().Validate(null, CreateOptions());
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void MissingGmailRefreshToken_IsRejected()
    {
        var options = CreateOptions();
        options.GmailRefreshToken = "";

        Assert.True(new EmailOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void UnsupportedTransport_IsRejected()
    {
        var options = CreateOptions();
        options.Transport = "Unknown";

        Assert.True(new EmailOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void GmailTransport_IsSelectedByDependencyInjection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Enabled"] = "true",
                ["Email:Transport"] = EmailOptions.GmailApiTransport,
                ["Email:GmailClientId"] = "test-client-id",
                ["Email:GmailClientSecret"] = "test-client-secret",
                ["Email:GmailRefreshToken"] = "test-refresh-token",
                ["Email:FromAddress"] = "sender@example.com"
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddEmailModule(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        Assert.IsType<GmailApiEmailSender>(sender);
        Assert.Same(
            sender,
            scope.ServiceProvider.GetRequiredService<IEmailSender>());
    }

    private static EmailOptions CreateOptions() => new()
    {
        Enabled = true,
        Transport = EmailOptions.GmailApiTransport,
        GmailClientId = "test-client-id",
        GmailClientSecret = "test-client-secret",
        GmailRefreshToken = "test-refresh-token",
        FromAddress = "sender@example.com",
        FromName = "NexaFlow",
        TimeoutSeconds = 5
    };

    private static GmailApiEmailSender CreateSender(HttpClient client) => new(
        client,
        Microsoft.Extensions.Options.Options.Create(CreateOptions()),
        NullLogger<GmailApiEmailSender>.Instance);

    private static EmailMessage CreateMessage() => new(
        "recipient@example.com",
        "NexaFlow test",
        "test-text",
        "<p>test-html</p>");

    private sealed record CapturedRequest(
        HttpMethod Method,
        string Url,
        string? Authorization,
        string Body);

    private sealed class RecordingHandler(
        params (HttpStatusCode Status, string Body)[] responses)
        : HttpMessageHandler
    {
        public List<CapturedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? ""
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new CapturedRequest(
                request.Method,
                request.RequestUri!.AbsoluteUri,
                request.Headers.Authorization?.ToString(),
                body));

            var response = responses[Requests.Count - 1];

            return new HttpResponseMessage(response.Status)
            {
                Content = new StringContent(
                    response.Body, Encoding.UTF8, "application/json")
            };
        }
    }
}
