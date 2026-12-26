using Microsoft.AspNetCore.Identity;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountProfileService(
    UserManager<ApplicationUser> userManager)
{
    public AccountProfileDto GetProfile(ApplicationUser user)
    {
        return MapProfile(user);
    }

    public async Task<IdentityResult> UpdateProfileAsync(
        ApplicationUser user,
        UpdateAccountProfileDto request)
    {
        var displayName = request.DisplayName?.Trim();
        var firstName = request.FirstName?.Trim();
        var lastName = request.LastName?.Trim();

        static bool IsValidName(string? value) =>
            !string.IsNullOrWhiteSpace(value) &&
            value.Length <= 100 &&
            !value.Any(char.IsControl);

        var updatesNames =
            request.FirstName is not null ||
            request.LastName is not null;

        if ((updatesNames &&
             (!IsValidName(firstName) || !IsValidName(lastName))) ||
            (request.DisplayName is not null &&
             !IsValidName(displayName)) ||
            (!updatesNames && request.DisplayName is null))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidProfileName",
                Description = "Valid profile information is required."
            });
        }

        if (updatesNames)
        {
            user.FirstName = firstName;
            user.LastName = lastName;
        }

        if (request.DisplayName is not null)
        {
            user.DisplayName = displayName;
        }

        return await userManager.UpdateAsync(user);
    }

    private static AccountProfileDto MapProfile(
        ApplicationUser user)
    {
        return new AccountProfileDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            DisplayName = user.DisplayName,
            HasProfilePhoto = user.ProfilePhotoId.HasValue,
            ProfilePhotoUpdatedAt = user.ProfilePhotoUpdatedAt,
            EmailConfirmed = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }
}
