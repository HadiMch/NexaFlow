using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationAvailabilityTests
{
    [Theory]
    [InlineData("Production", false, false, false)]
    [InlineData("Production", false, true, false)]
    [InlineData("Production", true, false, true)]
    [InlineData("Development", false, false, false)]
    [InlineData("Development", false, true, false)]
    [InlineData("Development", true, false, true)]
    [InlineData("Staging", false, true, false)]
    [InlineData("Testing", false, false, false)]
    [InlineData("Testing", false, true, true)]
    [InlineData("Testing", true, false, true)]
    public void IssuanceAvailability_EnforcesEnvironmentRestrictions(
        string environmentName,
        bool deliveryEnabled,
        bool allowTestQueue,
        bool expected)
    {
        var settings = new WorkspaceInvitationDeliveryOptions
        {
            Enabled = deliveryEnabled
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["WorkspaceInvitations:AllowTestQueue"] =
                        allowTestQueue.ToString()
                })
            .Build();

        var environment = new TestEnvironment
        {
            EnvironmentName = environmentName
        };

        var service =
            new WorkspaceInvitationAvailabilityService(
                Microsoft.Extensions.Options.Options.Create(settings),
                environment,
                configuration);

        Assert.Equal(expected, service.CanIssue());
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } =
            "Testing";

        public string ApplicationName { get; set; } =
            "NexaFlow.Tests";

        public string ContentRootPath { get; set; } =
            AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }
}
