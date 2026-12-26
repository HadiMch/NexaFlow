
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
    public async ValueTask DisposeAsync()
    {
        try
        {
            Db.ChangeTracker.Clear();

            foreach (var workspaceId in _createdWorkspaceIds)
            {
                await Db.Customers
                    .Where(item => item.WorkspaceId == workspaceId)
                    .ExecuteDeleteAsync();

                await Db.Products
                    .Where(item => item.WorkspaceId == workspaceId)
                    .ExecuteDeleteAsync();

                await Db.BusinessTasks
                    .Where(item => item.WorkspaceId == workspaceId)
                    .ExecuteDeleteAsync();


                await Db.WorkspaceMemberships
                    .Where(m => m.WorkspaceId == workspaceId)
                    .ExecuteDeleteAsync();

                await Db.Workspaces
                    .Where(w => w.Id == workspaceId)
                    .ExecuteDeleteAsync();
            }

            foreach (var userId in _createdUserIds)
            {
                await Db.AccountSecurityNotifications
                    .Where(item => item.UserId == userId)
                    .ExecuteDeleteAsync();

                var user = await Users.FindByIdAsync(userId);

                if (user is null)
                {
                    continue;
                }

                var result = await Users.DeleteAsync(user);

                Assert.True(
                    result.Succeeded,
                    string.Join(", ",
                        result.Errors.Select(
                            e => e.Description)));
            }
        }
        finally
        {
            Client.Dispose();
            _scope.Dispose();
            _factory.Dispose();

            if (System.IO.Directory.Exists(_factory.ProfilePhotoStoragePath))
            {
                System.IO.Directory.Delete(
                    _factory.ProfilePhotoStoragePath,
                    recursive: true);
            }
        }
    }
}
