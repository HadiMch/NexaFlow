using System.Reflection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class VerificationPersistenceAccessTests
{
    [Theory]
    [InlineData(typeof(PendingEmailChangeStore), "ReplaceAsync")]
    [InlineData(typeof(PendingPasswordResetStore), "ReplaceAsync")]
    [InlineData(typeof(PendingPasswordResetStore), "TryCreateAsync")]
    public void UnprotectedMethods_AreNotPublic(
        Type serviceType,
        string methodName)
    {
        Assert.Null(serviceType.GetMethod(
            methodName,
            BindingFlags.Public | BindingFlags.Instance));

        var method = serviceType.GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.NotNull(method);
        Assert.True(method.IsAssembly);
    }

    [Theory]
    [InlineData(
        typeof(PendingEmailChangeStore),
        "ReplaceForAccountAsync")]
    [InlineData(
        typeof(PendingPasswordResetStore),
        "TryCreateForAccountAsync")]
    public void ProtectedMethods_RemainPublic(
        Type serviceType,
        string methodName)
    {
        var method = serviceType.GetMethod(
            methodName,
            BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(method);

        Assert.Contains(
            method.GetParameters(),
            parameter =>
                parameter.Name == "expectedSecurityStamp" &&
                parameter.ParameterType == typeof(string));
    }
}
