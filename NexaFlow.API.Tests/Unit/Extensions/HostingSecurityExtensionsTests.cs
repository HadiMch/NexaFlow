using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using NexaFlow.API.Extensions;

namespace NexaFlow.API.Tests.Unit.Extensions;

public sealed class HostingSecurityExtensionsTests
{
    private static WebApplicationBuilder CreateBuilder(
        string environment,
        string[]? origins,
        string? allowedHosts)
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                EnvironmentName = environment
            });

        var settings = new Dictionary<string, string?>();

        if (allowedHosts is not null)
            settings["AllowedHosts"] = allowedHosts;

        if (origins is not null)
        {
            for (var i = 0; i < origins.Length; i++)
                settings[$"Cors:AllowedOrigins:{i}"] = origins[i];
        }

        builder.Configuration.AddInMemoryCollection(settings);

        return builder;
    }

    [Fact]
    public void Development_AllowsLocalhostHttpOrigin()
    {
        var builder = CreateBuilder(
            Environments.Development,
            ["http://localhost:5173"],
            "localhost");

        var result = builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        Assert.Same(builder.Services, result);
    }

    [Fact]
    public void Production_RejectsMissingOrigins()
    {
        var builder = CreateBuilder(
            Environments.Production,
            [],
            "api.example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Production_RejectsHttpOrigin()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["http://app.example.com"],
            "app.example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Production_RejectsWildcardAllowedHosts()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "*");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

        [Fact]
    public void Production_AcceptsFrontendOriginSeparateFromApiAllowedHost()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "api.example.com");

        var result = builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        Assert.Same(builder.Services, result);
    }

    [Fact]
    public void Production_AcceptsMatchingHttpsOriginAndHost()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "app.example.com;api.example.com");

        var result = builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        Assert.Same(builder.Services, result);
    }

    [Fact]
    public void Production_RejectsLocalhost()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "localhost;app.example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Production_RejectsMissingAllowedHosts()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            null);

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Production_RejectsLoopbackHttpsOrigin()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://localhost"],
            "app.example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Development_RejectsRemoteHttpOrigin()
    {
        var builder = CreateBuilder(
            Environments.Development,
            ["http://example.com"],
            "example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void Production_RejectsWildcardSubdomainHost()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "app.example.com;*.example.com");

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }

    [Fact]
    public void ForwardedHeaders_UsesOnlyExplicitlyConfiguredProxies()
    {
        var builder = CreateBuilder(
            Environments.Development,
            ["http://localhost:5173"],
            "localhost");

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.10"
            });

        builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        using var provider = builder.Services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto,
            options.ForwardedHeaders);

        Assert.Equal(1, options.ForwardLimit);
        Assert.Single(options.KnownProxies);
        Assert.Contains(IPAddress.Parse("10.0.0.10"), options.KnownProxies);
        Assert.Empty(options.KnownIPNetworks);
    }

    [Fact]
    public void ProductionForwardedHeaders_AcceptsOnlyConfiguredProtocolPolicy()
    {
        var builder = CreateBuilder(
            Environments.Production,
            ["https://app.example.com"],
            "api.example.com");

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.10"
            });

        builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        using var provider = builder.Services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(
            ForwardedHeaders.XForwardedProto,
            options.ForwardedHeaders);

        Assert.Equal(1, options.ForwardLimit);
        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownIPNetworks);
    }
    [Fact]
    public void ForwardedHeaders_TrustsNoProxyByDefault()
    {
        var builder = CreateBuilder(
            Environments.Development,
            ["http://localhost:5173"],
            "localhost");

        builder.Services.AddNexaFlowHostingSecurity(
            builder.Configuration,
            builder.Environment);

        using var provider = builder.Services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(ForwardedHeaders.None, options.ForwardedHeaders);
        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownIPNetworks);
    }

    [Fact]
    public void ForwardedHeaders_RejectsInvalidConfiguredProxy()
    {
        var builder = CreateBuilder(
            Environments.Development,
            ["http://localhost:5173"],
            "localhost");

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownProxies:0"] = "not-an-ip-address"
            });

        Assert.Throws<InvalidOperationException>(() =>
            builder.Services.AddNexaFlowHostingSecurity(
                builder.Configuration,
                builder.Environment));
    }
}