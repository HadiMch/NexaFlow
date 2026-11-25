using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Helpers;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Npgsql;

namespace NexaFlow.API.Tests.Integration;

public sealed class TestDatabaseMigrationTests
{
    [Fact]
    public async Task Factory_InitializesTestDatabase()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var scope =
            factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var connectionString =
            TestDatabaseSafety.ValidateConnection(
                db.Database.GetConnectionString());

        var settings =
            new NpgsqlConnectionStringBuilder(connectionString);

        Assert.True(
            settings.Host is "localhost" or "127.0.0.1");

        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "SELECT current_database()",
            connection);

        var actualDatabase =
            (string?)await command.ExecuteScalarAsync();

        Assert.Equal("nexaflow_test_db", actualDatabase);

        Assert.Empty(
            await db.Database.GetPendingMigrationsAsync());
    }
}