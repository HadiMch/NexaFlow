using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceMemberAdditionService(
    AppDbContext db)
{
    public async Task<WorkspaceMemberResponseDto?> AddAsync(
        Guid workspaceId,
        string actorUserId,
        string targetUserId,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(actorUserId) ||
            string.IsNullOrWhiteSpace(targetUserId) ||
            actorUserId == targetUserId)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var role = WorkspaceRole.Member.ToString();

        // PostgreSQL: authorization and insertion occur
        // in the same statement.
        // Parameters are supplied by EF Core.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync(
            $@"
            INSERT INTO ""WorkspaceMemberships""
                (""WorkspaceId"", ""UserId"", ""Role"", ""CreatedAt"")
            SELECT {workspaceId}, target.""Id"", {role}, {now}
            FROM ""AspNetUsers"" AS target
            WHERE target.""Id"" = {targetUserId}
              AND target.""IsActive"" = TRUE
              AND EXISTS (
                  SELECT 1
                  FROM ""WorkspaceMemberships"" AS actor
                  JOIN ""AspNetUsers"" AS owner
                    ON owner.""Id"" = actor.""UserId""
                  WHERE actor.""WorkspaceId"" = {workspaceId}
                    AND actor.""UserId"" = {actorUserId}
                    AND actor.""Role"" = 'Owner'
                    AND owner.""IsActive"" = TRUE
              )
            ON CONFLICT (""WorkspaceId"", ""UserId"")
            DO NOTHING",
            ct);

        if (inserted != 1)
        {
            return null;
        }

        return await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == targetUserId)
            .Select(m => new WorkspaceMemberResponseDto
            {
                UserId = m.UserId,
                Email = m.User.Email ?? string.Empty,
                Role = m.Role.ToString(),
                JoinedAt = m.CreatedAt
            })
            .SingleOrDefaultAsync(ct);
    }
}
