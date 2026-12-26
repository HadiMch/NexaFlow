using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class WorkspaceInvitationOptionsValidator
    : IValidateOptions<WorkspaceInvitationOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        WorkspaceInvitationOptions options)
    {
        var errors = new List<string>();

        if (options.ExpirationHours is < 1 or > 168)
        {
            errors.Add(
                "Invitation expiration must be between 1 and 168 hours.");
        }

        if (options.ResendCooldownMinutes is < 1 or > 60)
        {
            errors.Add(
                "Invitation resend cooldown must be between 1 and 60 minutes.");
        }

        if (options.MaximumPendingPerWorkspace is < 1 or > 500)
        {
            errors.Add(
                "Maximum pending invitations must be between 1 and 500.");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
