using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class EmailModuleExtensionsTests
{
    [Fact]
    public void EmailModule_RegistersEmailSender()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddEmailModule(CreateConfiguration());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var sender = scope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        Assert.IsType<SmtpEmailSender>(sender);
    }

    [Fact]
    public void EmailSender_UsesScopedLifetime()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddEmailModule(CreateConfiguration());

        using var provider = services.BuildServiceProvider();

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        var same = firstScope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        Assert.Same(first, same);
        Assert.NotSame(first, second);
    }

    [Fact]
    public void EmailConfiguration_IsBoundCorrectly()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddEmailModule(CreateConfiguration());

        using var provider = services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptions<EmailOptions>>()
            .Value;

        Assert.False(options.Enabled);
        Assert.Equal("smtp.example.com", options.Host);
        Assert.Equal(587, options.Port);
        Assert.Equal("NexaFlow", options.FromName);
        Assert.Equal(30, options.TimeoutSeconds);
    }

    [Fact]
    public async Task InvalidEnabledConfiguration_PreventsStartup()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Email:Enabled"] = "true",
                ["Email:Host"] = "",
                ["Email:Username"] = "",
                ["Email:Password"] = "",
                ["Email:FromAddress"] = ""
            });

        builder.Services.AddEmailModule(
            builder.Configuration);

        using var host = builder.Build();

        await Assert.ThrowsAsync<OptionsValidationException>(
            () => host.StartAsync());
    }

    [Fact]
    public async Task DisabledEmail_AllowsApplicationStartup()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Email:Enabled"] = "false"
            });

        builder.Services.AddEmailModule(
            builder.Configuration);

        using var host = builder.Build();

        await host.StartAsync();
        await host.StopAsync();
    }

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Email:Enabled"] = "false",
                    ["Email:Host"] = "smtp.example.com",
                    ["Email:Port"] = "587",
                    ["Email:FromName"] = "NexaFlow",
                    ["Email:TimeoutSeconds"] = "30"
                })
            .Build();
    }
}