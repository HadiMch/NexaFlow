using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.DTOs.Mfa;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/auth/mfa")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountMfaLoginController(
    IOptions<AccountMfaOptions> options,
    IAntiforgery antiforgery,
    SignInManager<ApplicationUser> signInManager,
    AuthenticatedUserResponseService userResponse,
    AccountSessionRevocationService revocation)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("complete")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.MfaLoginPolicy)]
    public async Task<ActionResult<AuthenticatedUserDto>> Complete(
        [FromBody] AccountMfaLoginRequest request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest(new
            {
                message = "Invalid or missing CSRF token."
            });
        }

        if (!options.Value.Enabled)
            return NotFound();

        var service = HttpContext.RequestServices
            .GetRequiredService<AccountMfaLoginCompletionService>();

        var result = await service.CompleteAsync(
            request.ChallengeToken,
            request.Code,
            request.UseRecoveryCode,
            Request.Headers.UserAgent.ToString(),
            ct);

        if (result.Status == AccountMfaOperationStatus.LockedOut)
        {
            var remainingSeconds = result.RetryAfterSeconds ?? 900;

            Response.Headers.RetryAfter =
                remainingSeconds.ToString(
                    System.Globalization.CultureInfo.InvariantCulture);

            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                new
                {
                    code = "account_locked",
                    message = "Too many unsuccessful attempts. Your account is temporarily locked.",
                    retryAfterSeconds = remainingSeconds
                });
        }

        if (result.Value is not { } verified)
        {
            return Unauthorized(new
            {
                code = "invalid_mfa_verification",
                message = "Unable to verify authentication."
            });
        }

        AuthenticatedUserDto response;

        try
        {
            response = await userResponse.BuildAsync(
                verified.Account, ct);
        }
        catch
        {
            await revocation.RevokeAsync(
                verified.Account.Id,
                verified.Session.Id,
                AccountSessionRevocationReasons.SecurityChange,
                CancellationToken.None);

            throw;
        }

        try
        {
            await AccountSessionSignInCookieIssuer.IssueAsync(
                verified.Account,
                verified.Session,
                signInManager,
                revocation);
        }
        catch (AccountSessionCookieBudgetException)
        {
            return Conflict(new
            {
                code = "session_capacity_reached",
                message = "Sign out of an existing session before continuing."
            });
        }

        response.SessionId = verified.Session.Id.ToString("N");

        return Ok(response);
    }
}
