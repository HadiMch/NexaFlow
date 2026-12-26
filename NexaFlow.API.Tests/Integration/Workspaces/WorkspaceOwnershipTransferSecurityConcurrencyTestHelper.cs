using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferSecurityConcurrencyTestHelper
{
    public static AppDbContext CreateContext(
        AppDbContext source,
        WorkspaceOwnershipTransferSecurityConcurrencyInterceptor interceptor)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(source.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        return new AppDbContext(options);
    }

    public static async Task<T> InterleaveAsync<T>(
        Task<T> operation,
        WorkspaceOwnershipTransferSecurityConcurrencyInterceptor interceptor,
        Func<Task> competingOperation,
        CancellationToken ct)
    {
        try
        {
            await interceptor.WaitUntilReadyAsync(ct);

            await competingOperation();
        }
        finally
        {
            interceptor.Release();
            await operation;
        }

        return await operation;
    }
}
