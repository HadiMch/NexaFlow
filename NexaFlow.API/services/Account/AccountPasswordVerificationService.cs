using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountPasswordVerificationService(
    SignInManager<ApplicationUser> signInManager)
{
    public async Task<SignInResult> VerifyAsync(
        ApplicationUser user,
        string password)
    {
        if (!user.IsActive ||
            string.IsNullOrEmpty(password) ||
            password.Length > 256)
        {
            return SignInResult.Failed;
        }

        return await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);
    }
}