using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using Npgsql;

namespace NexaFlow.API.Development;

public static class DevelopmentAdministratorProvisioner
{
    public static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Administrator provisioning is Development-only.");
        }

        await using var scope = app.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var connection = new NpgsqlConnectionStringBuilder(
            db.Database.GetDbConnection().ConnectionString);

        var localHost = connection.Host is
            "localhost" or "127.0.0.1" or "::1";

        if (!localHost || connection.Database != "nexaflow_db")
        {
            throw new InvalidOperationException(
                "Provisioning requires the local nexaflow_db database.");
        }

        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Cannot connect to the development database.");
        }

        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException(
                "Apply database migrations before provisioning.");
        }

        if (Console.IsInputRedirected)
        {
            throw new InvalidOperationException(
                "Interactive console input is required.");
        }

        Console.Write("Existing account email: ");
        var email = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "An email address is required.");
        }

        var user = await users.FindByEmailAsync(email);

        if (user is null)
        {
            throw new InvalidOperationException(
                "The specified account does not exist.");
        }

        if (!user.IsActive || !user.EmailConfirmed)
        {
            throw new InvalidOperationException(
                "The account must be active and email-confirmed.");
        }

        if (await users.IsInRoleAsync(user, SystemRoles.Administrator))
        {
            Console.WriteLine(
                "The account already has administrator privileges.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("TARGET ACCOUNT: " + user.Email);
        Console.WriteLine("ROLE: " + SystemRoles.Administrator);
        Console.WriteLine("DATABASE: " + connection.Database);
        Console.WriteLine();

        Console.Write("Confirm target email: ");
        var confirmation = Console.ReadLine()?.Trim();

        if (!string.Equals(
            email,
            confirmation,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Target email confirmation failed.");
        }

        Console.Write("Type GRANT SYSTEM ADMINISTRATOR: ");
        var approval = Console.ReadLine();

        if (!string.Equals(
            approval,
            "GRANT SYSTEM ADMINISTRATOR",
            StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Administrator provisioning was not confirmed.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        if (!await roles.RoleExistsAsync(SystemRoles.Administrator))
        {
            var roleResult = await roles.CreateAsync(
                new IdentityRole(SystemRoles.Administrator));

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(
                        Environment.NewLine,
                        roleResult.Errors.Select(error => error.Description)));
            }
        }

        var assignment = await users.AddToRoleAsync(
            user,
            SystemRoles.Administrator);

        if (!assignment.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(
                    Environment.NewLine,
                    assignment.Errors.Select(error => error.Description)));
        }

        await transaction.CommitAsync();

        Console.WriteLine();
        Console.WriteLine(
            "Development administrator role assigned successfully.");
        Console.WriteLine("Account: " + user.Email);
    }
}