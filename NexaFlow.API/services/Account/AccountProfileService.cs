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
        var firstName = request.FirstName?.Trim();
        var lastName = request.LastName?.Trim();

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            firstName.Length > 100 ||
            lastName.Length > 100 ||
            firstName.Any(char.IsControl) ||
            lastName.Any(char.IsControl))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidProfileName",
                Description = "Valid first and last names are required."
            });
        }

        user.FirstName = firstName;
        user.LastName = lastName;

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
            EmailConfirmed = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }
}