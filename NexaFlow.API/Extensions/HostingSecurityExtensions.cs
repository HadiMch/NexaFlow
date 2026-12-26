using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Hosting;

namespace NexaFlow.API.Extensions;

public static class HostingSecurityExtensions
{
    public const string CorsPolicyName = "ConfiguredFrontend";

    public static IServiceCollection AddNexaFlowHostingSecurity(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var configuredOrigins =
            configuration.GetSection("Cors:AllowedOrigins")
                .Get<string[]>() ?? [];

        var origins = configuredOrigins
            .Select(ValidateOrigin)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (environment.IsProduction())
        {
            ValidateProductionOrigins(origins);
            ValidateProductionHosts(configuration);
        }

        var configuredProxies =
            configuration.GetSection("ForwardedHeaders:KnownProxies")
                .Get<string[]>() ?? [];

        var trustedProxies = configuredProxies
            .Select(value =>
            {
                if (string.IsNullOrWhiteSpace(value) ||
                    !IPAddress.TryParse(value, out var address))
                {
                    throw new InvalidOperationException(
                        "A configured forwarded-header proxy address is invalid.");
                }

                return address.IsIPv4MappedToIPv6
                    ? address.MapToIPv4()
                    : address;
            })
            .Distinct()
            .ToArray();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardLimit = 1;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            if (environment.IsProduction())
            {
                // Railway's public edge overwrites X-Forwarded-Proto.
                // Trust the production environment boundary, but never
                // accept forwarded client IP or forwarded host headers.
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedProto;

                return;
            }

            options.ForwardedHeaders = trustedProxies.Length == 0
                ? ForwardedHeaders.None
                : (ForwardedHeaders.XForwardedFor |
                   ForwardedHeaders.XForwardedProto);

            foreach (var proxy in trustedProxies)
                options.KnownProxies.Add(proxy);
        });

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                if (origins.Length == 0)
                    return;

                policy
                    .WithOrigins(origins)
                    .WithMethods(
                        "GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                    .AllowAnyHeader()
                    .AllowCredentials();
            });
        });

        return services;
    }

    private static string ValidateOrigin(string origin)
    {
        var normalized = origin?.Trim().TrimEnd('/');

        if (string.IsNullOrWhiteSpace(normalized) ||
            !Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            uri.UserInfo.Length > 0 ||
            uri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            Uri.CheckHostName(uri.Host) == UriHostNameType.Unknown)
        {
            throw new InvalidOperationException(
                "A configured CORS origin is invalid.");
        }

        if (uri.Scheme != Uri.UriSchemeHttps &&
            !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        {
            throw new InvalidOperationException(
                "HTTP CORS origins are permitted only for localhost.");
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }

    private static void ValidateProductionOrigins(string[] origins)
    {
        if (origins.Length == 0 ||
            origins.Any(origin =>
                !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.IsLoopback))
        {
            throw new InvalidOperationException(
                "Production requires explicit HTTPS frontend origins.");
        }
    }

    private static void ValidateProductionHosts(
        IConfiguration configuration)
    {
        var hosts = (configuration["AllowedHosts"] ?? string.Empty)
            .Split(
                ';',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        if (hosts.Length == 0 ||
            hosts.Any(host =>
                host.Contains('*') ||
                Uri.CheckHostName(host) == UriHostNameType.Unknown ||
                host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                (IPAddress.TryParse(host, out var ip) &&
                 IPAddress.IsLoopback(ip))))
        {
            throw new InvalidOperationException(
                "Production requires explicit public AllowedHosts entries.");
        }

        var allowedHosts = hosts.ToHashSet(
            StringComparer.OrdinalIgnoreCase);


    }
}