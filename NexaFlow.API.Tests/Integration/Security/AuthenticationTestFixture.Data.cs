
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public async Task AssertDatabaseReadyAsync()
    {
        Assert.Empty(
            await Db.Database.GetPendingMigrationsAsync());
    }

    public async Task<ApplicationUser> CreateUserAsync(
        string prefix,
        bool emailConfirmed = true,
        bool isActive = true)
    {
        var email =
            $"{prefix}-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = emailConfirmed,
            IsActive = isActive,
            LockoutEnabled = true
        };

        var result = await Users.CreateAsync(
            user,
            Password);

        Assert.True(
            result.Succeeded,
            string.Join(", ",
                result.Errors.Select(e => e.Description)));

        _createdUserIds.Add(user.Id);

        return user;
    }

    public async Task<Workspace> CreateWorkspaceAsync(
        ApplicationUser user)
    {
        if (!_createdUserIds.Contains(user.Id))
        {
            throw new InvalidOperationException(
                "The workspace user must belong to this test.");
        }

        var workspace = new Workspace
        {
            Name = $"Authentication Test {Guid.NewGuid():N}"
        };

        Db.Workspaces.Add(workspace);

        Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                UserId = user.Id,
                Workspace = workspace,
                Role = WorkspaceRole.Member
            });

        await Db.SaveChangesAsync();

        _createdWorkspaceIds.Add(workspace.Id);

        return workspace;
    }
}
