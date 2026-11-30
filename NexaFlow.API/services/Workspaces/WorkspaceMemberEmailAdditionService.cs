using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceMemberEmailAdditionService(
    AppDbContext db)
{
    public async Task<WorkspaceMemberResponseDto?> AddAsync(
        Guid workspaceId,
        string actorUserId,
        string normalizedEmail,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(actorUserId) ||
            string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var role = WorkspaceRole.Member.ToString();

        var insertedUsers = await db.Database.SqlQuery<string>(
            $@"
            INSERT INTO ""WorkspaceMemberships""
                (""WorkspaceId"", ""UserId"", ""Role"", ""CreatedAt"")
            SELECT {workspaceId}, target.""Id"", {role}, {now}
            FROM ""AspNetUsers"" AS target
            WHERE target.""NormalizedEmail"" = {normalizedEmail}
              AND target.""Id"" <> {actorUserId}
              AND target.""IsActive"" = TRUE
              AND target.""EmailConfirmed"" = TRUE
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
            DO NOTHING
            RETURNING ""UserId"" AS ""Value""")
            .ToListAsync(ct);

        if (insertedUsers.Count != 1)
        {
            return null;
        }

        var targetUserId = insertedUsers[0];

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
