using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationSubmissionInterceptedScope
    : IAsyncDisposable
{
    private readonly IServiceScope scope;

    public AppDbContext Db { get; }

    public UserManager<ApplicationUser> Users { get; }

    public AccountRegistrationSubmissionInterceptedScope(
        AccountRegistrationSubmissionTestHelper test,
        params IInterceptor[] interceptors)
    {
        scope = test.CreateIndependentScope();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(test.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptors)
            .Options;

        Db = new AppDbContext(options);

        var store = new UserStore<
            ApplicationUser, IdentityRole, AppDbContext>(Db);

        Users = ActivatorUtilities.CreateInstance<
            UserManager<ApplicationUser>>(
            scope.ServiceProvider, store);
    }

    public async ValueTask DisposeAsync()
    {
        Users.Dispose();

        await Db.DisposeAsync();

        scope.Dispose();
    }
}
