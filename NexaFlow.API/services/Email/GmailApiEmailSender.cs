using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MimeKit;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Email;

public sealed class GmailApiEmailSender(
    HttpClient httpClient,
    IOptions<EmailOptions> emailOptions,
    ILogger<GmailApiEmailSender> logger) : IEmailSender
{
    private const string TokenEndpoint =
        "https://oauth2.googleapis.com/token";

    private const string SendEndpoint =
        "https://gmail.googleapis.com/gmail/v1/users/me/messages/send";

    private const string SendScope =
        "https://www.googleapis.com/auth/gmail.send";

    private readonly EmailOptions options = emailOptions.Value;

    public async Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!options.Enabled)
        {
            throw new EmailDeliveryException();
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));

        var token = timeout.Token;
        var stage = "Message composition";

        try
        {
            var email = EmailMessageBuilder.Build(message, options);

            using var stream = new MemoryStream();

            var format = FormatOptions.Default.Clone();
            format.NewLineFormat = NewLineFormat.Dos;

            await email.WriteToAsync(format, stream, token);

            var raw = Convert.ToBase64String(stream.ToArray())
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            stage = "Gmail OAuth token refresh";

            using var form = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["client_id"] = options.GmailClientId,
                    ["client_secret"] = options.GmailClientSecret,
                    ["refresh_token"] = options.GmailRefreshToken,
                    ["grant_type"] = "refresh_token"
                });

            using var tokenResponse = await httpClient.PostAsync(
                TokenEndpoint, form, token);

            if (!tokenResponse.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Gmail OAuth endpoint returned HTTP {StatusCode}.",
                    (int)tokenResponse.StatusCode);

                throw new EmailDeliveryException();
            }

            using var tokenDocument = JsonDocument.Parse(
                await tokenResponse.Content.ReadAsStringAsync(token));

            var root = tokenDocument.RootElement;

            var accessToken = root.GetProperty("access_token").GetString();

            if (string.IsNullOrWhiteSpace(accessToken) ||
                !string.Equals(
                    root.GetProperty("token_type").GetString(),
                    "Bearer",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new EmailDeliveryException();
            }

            if (root.TryGetProperty("scope", out var scope) &&
                !string.Equals(
                    scope.GetString(),
                    SendScope,
                    StringComparison.Ordinal))
            {
                throw new EmailDeliveryException();
            }

            stage = "Gmail message transmission";

            using var request = new HttpRequestMessage(
                HttpMethod.Post, SendEndpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            request.Content = JsonContent.Create(new { raw });

            using var response = await httpClient.SendAsync(request, token);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Gmail send endpoint returned HTTP {StatusCode}.",
                    (int)response.StatusCode);

                throw new EmailDeliveryException();
            }

            using var delivered = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(token));

            if (!delivered.RootElement.TryGetProperty("id", out var id) ||
                string.IsNullOrWhiteSpace(id.GetString()))
            {
                throw new EmailDeliveryException();
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Email delivery failed during {DeliveryStage}. Exception type: {ExceptionType}.",
                stage,
                exception.GetType().Name);

            throw new EmailDeliveryException();
        }
    }
}
