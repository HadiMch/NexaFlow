using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationWorkspaceProvisioner(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> ProvisionAsync(
        ApplicationUser user,
        PendingAccountRegistration registration,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(registration);

        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Initial workspace provisioning requires a transaction.");
        }

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            user.Id != registration.UserId ||
            !AccountRegistrationValidation.IsValidWorkspaceName(
                registration.WorkspaceName))
        {
            return false;
        }

        if (await db.WorkspaceMemberships.AnyAsync(
                item => item.UserId == user.Id, ct))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = registration.WorkspaceName.Trim(),
            CreatedAt = now
        };

        var membership = new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = user.Id,
            Role = WorkspaceRole.Owner,
            NormalizedWorkspaceName = NexaFlow.API.Services.Workspaces.WorkspaceNameNormalizer.Normalize(workspace.Name),
            CreatedAt = now
        };

        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(membership);

        await db.SaveChangesAsync(ct);

        return true;
    }
}
