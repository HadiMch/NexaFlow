using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Extensions;

public static class EmailModuleExtensions
{
    public static IServiceCollection AddEmailModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<EmailOptions>,
            EmailOptionsValidator>();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateOnStart();

        services.AddScoped<SmtpEmailSender>();

        services.AddHttpClient<GmailApiEmailSender>(client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.MaxResponseContentBufferSize = 65536;
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        })
        .RemoveAllLoggers();

        services.AddScoped<IEmailSender>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<EmailOptions>>().Value;

            if (string.Equals(
                options.Transport,
                EmailOptions.GmailApiTransport,
                StringComparison.OrdinalIgnoreCase))
            {
                return provider.GetRequiredService<GmailApiEmailSender>();
            }

            return provider.GetRequiredService<SmtpEmailSender>();
        });

        return services;
    }
}
