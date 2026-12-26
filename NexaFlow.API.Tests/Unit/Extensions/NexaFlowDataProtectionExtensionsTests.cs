using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using NexaFlow.API.Extensions;

namespace NexaFlow.API.Tests.Unit.Extensions;

public sealed class NexaFlowDataProtectionExtensionsTests
{
    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "NexaFlow.Tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }

    private static IConfiguration CreateConfiguration(
        string directory,
        string certificate,
        string password)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataProtection:KeyDirectory"] = directory,
                ["DataProtection:CertificatePath"] = certificate,
                ["DataProtection:CertificatePassword"] = password
            })
            .Build();
    }

    private static string CreateCertificate(string directory, string password)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=NexaFlow Production Data Protection Tests",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddYears(1));

        var path = Path.Combine(directory, "test-dataprotection.pfx");

        File.WriteAllBytes(
            path,
            certificate.Export(X509ContentType.Pfx, password));

        return path;
    }

    [Fact]
    public void Development_DoesNotRequireProductionConfiguration()
    {
        var services = new ServiceCollection();
        var environment = new TestEnvironment
        {
            EnvironmentName = Environments.Development
        };

        var result = services.AddNexaFlowDataProtection(
            new ConfigurationBuilder().Build(),
            environment);

        Assert.Same(services, result);
    }

    [Fact]
    public void Production_RejectsMissingConfiguration()
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() =>
            services.AddNexaFlowDataProtection(
                new ConfigurationBuilder().Build(),
                new TestEnvironment()));
    }

    [Fact]
    public void Production_RejectsMissingKeyDirectory()
    {
        using var temp = new TemporaryDirectory();
        var configuration = CreateConfiguration(
            Path.Combine(temp.Path, "missing"),
            Path.Combine(temp.Path, "certificate.pfx"),
            "test-password");

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddNexaFlowDataProtection(
                configuration,
                new TestEnvironment()));
    }

    [Fact]
    public void Production_RejectsMissingCertificate()
    {
        using var temp = new TemporaryDirectory();
        var directory = Directory.CreateDirectory(
            Path.Combine(temp.Path, "keys")).FullName;

        var configuration = CreateConfiguration(
            directory,
            Path.Combine(temp.Path, "missing.pfx"),
            "test-password");

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddNexaFlowDataProtection(
                configuration,
                new TestEnvironment()));
    }

    [Fact]
    public void Production_RejectsIncorrectCertificatePassword()
    {
        using var temp = new TemporaryDirectory();
        var directory = Directory.CreateDirectory(
            Path.Combine(temp.Path, "keys")).FullName;

        var certificate = CreateCertificate(temp.Path, "correct-password");

        var configuration = CreateConfiguration(
            directory,
            certificate,
            "incorrect-password");

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddNexaFlowDataProtection(
                configuration,
                new TestEnvironment()));
    }

    [Fact]
    public void Production_EncryptsAndDecryptsAcrossProviderRestarts()
    {
        using var temp = new TemporaryDirectory();

        var directory = Directory.CreateDirectory(
            Path.Combine(temp.Path, "keys")).FullName;

        var certificate = CreateCertificate(temp.Path, "test-password");

        var configuration = CreateConfiguration(
            directory,
            certificate,
            "test-password");

        const string purpose = "NexaFlow.Production.Persistence.Tests";
        const string plaintext = "NexaFlow persistent encryption verification";

        string protectedValue;

        var firstServices = new ServiceCollection();
        firstServices.AddLogging();

        firstServices.AddNexaFlowDataProtection(
            configuration,
            new TestEnvironment());

        using (var firstProvider = firstServices.BuildServiceProvider())
        {
            var dataProtection = firstProvider
                .GetRequiredService<IDataProtectionProvider>();

            protectedValue = dataProtection
                .CreateProtector(purpose)
                .Protect(plaintext);
        }

        Assert.NotEmpty(Directory.GetFiles(directory, "*.xml"));

        var secondServices = new ServiceCollection();
        secondServices.AddLogging();

        secondServices.AddNexaFlowDataProtection(
            configuration,
            new TestEnvironment());

        using var secondProvider = secondServices.BuildServiceProvider();

        var restored = secondProvider
            .GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(purpose)
            .Unprotect(protectedValue);

        Assert.Equal(plaintext, restored);
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "NexaFlow-DataProtection-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}