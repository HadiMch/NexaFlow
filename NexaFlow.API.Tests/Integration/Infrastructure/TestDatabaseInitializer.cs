using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Helpers;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

internal static class TestDatabaseInitializer
{
    private static readonly object SyncRoot = new();

    private static readonly HashSet<string> InitializedConnections =
        new(StringComparer.Ordinal);

    public static void Initialize(IServiceProvider services)
    {
        lock (SyncRoot)
        {
            using var scope = services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var connectionString =
                TestDatabaseSafety.ValidateConnection(
                    db.Database.GetConnectionString());

            var settings =
                new NpgsqlConnectionStringBuilder(connectionString);

            if (settings.Host is not ("localhost" or "127.0.0.1"))
            {
                throw new InvalidOperationException(
                    "Integration tests require local PostgreSQL.");
            }

            if (InitializedConnections.Contains(connectionString))
            {
                return;
            }

            using var connection =
                new NpgsqlConnection(connectionString);

            connection.Open();

            using var command = new NpgsqlCommand(
                "SELECT current_database()",
                connection);

            var actualDatabase = (string?)command.ExecuteScalar();

            if (actualDatabase != "nexaflow_test_db")
            {
                throw new InvalidOperationException(
                    "Unexpected integration test database.");
            }

            db.Database.Migrate();

            if (db.Database.GetPendingMigrations().Any())
            {
                throw new InvalidOperationException(
                    "The test database has pending migrations.");
            }

            InitializedConnections.Add(connectionString);
        }
    }
}