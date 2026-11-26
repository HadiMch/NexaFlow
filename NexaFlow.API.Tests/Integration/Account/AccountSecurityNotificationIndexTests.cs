using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationIndexTests
{
    [Theory]
    [InlineData("DeliveryQueue", "Status,NextAttemptAt,CreatedAt,Id")]
    [InlineData("ExpiredLease", "Status,LeaseExpiresAt,Id")]
    [InlineData("DeliveredRetention", "Status,DeliveredAt,Id")]
    [InlineData("FailedRetention", "Status,FailedAt,Id")]
    public async Task DatabaseIndex_HasExpectedColumns(
        string suffix,
        string expectedColumns)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var indexName =
            $"IX_AccountSecurityNotifications_{suffix}";

        var columns = await fixture.Db.Database
            .SqlQuery<string>($"""
                SELECT a.attname::text AS "Value"
                FROM pg_index i
                JOIN pg_class idx ON idx.oid = i.indexrelid
                JOIN pg_class tbl ON tbl.oid = i.indrelid
                JOIN pg_namespace ns ON ns.oid = tbl.relnamespace
                CROSS JOIN LATERAL
                    unnest(i.indkey) WITH ORDINALITY AS k(attnum, ord)
                JOIN pg_attribute a
                    ON a.attrelid = tbl.oid
                    AND a.attnum = k.attnum
                WHERE idx.relname = {indexName}
                    AND tbl.relname = 'AccountSecurityNotifications'
                    AND ns.nspname = current_schema()
                    AND i.indisvalid
                    AND i.indisready
                ORDER BY k.ord
                """)
            .ToListAsync();

        Assert.Equal(expectedColumns.Split(','), columns);
    }
}
