
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using Npgsql;

namespace NexaFlow.API.Development;

public static class DevelopmentAccountProvisioner
{
    public static async Task RunAsync(WebApplication app)
    {

        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Account provisioning is Development-only.");
        }

        await using var scope = app.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Refuse remote databases and unexpected databases.
        var connection = new NpgsqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
        var localHost = connection.Host is "localhost" or "127.0.0.1" or "::1";

        if (!localHost || connection.Database != "nexaflow_db")
        {
            throw new InvalidOperationException("Provisioning requires the local nexaflow_db database.");
        }

        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException("Cannot connect to the development database.");
        }

        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException("Apply database migrations before provisioning.");
        }

        if (Console.IsInputRedirected)
        {
            throw new InvalidOperationException("Interactive console input is required.");
        }

        Console.Write("Development account email: ");
        var email = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("An email address is required.");
        }

        if (await users.FindByEmailAsync(email) is not null)
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        Console.Write("Password: ");
        var password = ReadHiddenPassword();

        Console.Write("Confirm password: ");
        var confirmation = ReadHiddenPassword();

        if (password != confirmation)
        {
            throw new InvalidOperationException("Passwords do not match.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true,
            LockoutEnabled = true
        };

        var result = await users.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Errors.Select(error => error.Description)));
        }

        var workspaceA = new Workspace
        {
            Name = "NexaFlow Demo A"
        };

        var workspaceB = new Workspace
        {
            Name = "NexaFlow Demo B"
        };

        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.WorkspaceMemberships.AddRange(new WorkspaceMembership
        {
            UserId = user.Id,
            Workspace = workspaceA,
            NormalizedWorkspaceName = NexaFlow.API.Services.Workspaces.WorkspaceNameNormalizer.Normalize(workspaceA.Name),
            Role = WorkspaceRole.Owner
        },
            new WorkspaceMembership
            {
                UserId = user.Id,
                Workspace = workspaceB,
                NormalizedWorkspaceName = NexaFlow.API.Services.Workspaces.WorkspaceNameNormalizer.Normalize(workspaceB.Name),
                Role = WorkspaceRole.Owner
            });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine();
        Console.WriteLine("Development account created successfully.");
        Console.WriteLine("Two isolated demo workspaces created.");
    }

    private static string ReadHiddenPassword()
    {
        var characters = new List<char>();

        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (characters.Count > 0)
                {
                    characters.RemoveAt(characters.Count - 1);
                }
                continue;
            }

            if (char.IsControl(key.KeyChar))
            {
                continue;
            }

            if (characters.Count >= 128)
            {
                continue;
            }
            characters.Add(key.KeyChar);
        }
        return new string(characters.ToArray());
    }
}