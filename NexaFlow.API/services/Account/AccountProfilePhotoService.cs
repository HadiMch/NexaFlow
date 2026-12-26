using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountProfilePhotoService(
    UserManager<ApplicationUser> userManager,
    AccountProfilePhotoImageProcessor processor,
    IAccountProfilePhotoStorage storage,
    TimeProvider timeProvider,
    ILogger<AccountProfilePhotoService> logger)
{
    public async Task<IdentityResult> UploadAsync(
        ApplicationUser user,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(file);

        await using var input = file.OpenReadStream();

        var image = processor.Process(input, file.Length);
        var newPhotoId = Guid.NewGuid();
        var previousPhotoId = user.ProfilePhotoId;

        await storage.SaveAsync(
            newPhotoId,
            image,
            cancellationToken);

        user.ProfilePhotoId = newPhotoId;
        user.ProfilePhotoUpdatedAt =
            timeProvider.GetUtcNow().UtcDateTime;

        IdentityResult result;

        try
        {
            result = await userManager.UpdateAsync(user);
        }
        catch (Exception exception)
        {
            // The database commit outcome may be uncertain.
            // Preserve the file until safe reconciliation is possible.
            logger.LogWarning(
                exception,
                "Profile photo update outcome is uncertain for photo {PhotoId}.",
                newPhotoId);

            throw;
        }

        if (!result.Succeeded)
        {
            await TryDeleteAsync(newPhotoId);
            return result;
        }

        if (previousPhotoId.HasValue)
        {
            await TryDeleteAsync(previousPhotoId.Value);
        }

        return IdentityResult.Success;
    }

    public async Task<IdentityResult> RemoveAsync(
        ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var previousPhotoId = user.ProfilePhotoId;

        if (!previousPhotoId.HasValue)
            return IdentityResult.Success;

        user.ProfilePhotoId = null;
        user.ProfilePhotoUpdatedAt = null;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
            return result;

        await TryDeleteAsync(previousPhotoId.Value);

        return IdentityResult.Success;
    }

    public ValueTask<Stream?> OpenReadAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.ProfilePhotoId.HasValue)
            return ValueTask.FromResult<Stream?>(null);

        return storage.OpenReadAsync(
            user.ProfilePhotoId.Value,
            cancellationToken);
    }

    private async Task TryDeleteAsync(Guid photoId)
    {
        try
        {
            await storage.DeleteAsync(
                photoId,
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to clean up profile photo {PhotoId}.",
                photoId);
        }
    }
}
