using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AuthenticatedUserResponseService userResponse,
    IAntiforgery antiforgery,
    AccountSessionSignInService sessionSignIn,
    AccountSessionAuditedRevocationService sessionRevocation,
    AccountFailedSignInEventService failedSignInEvents,
    AccountLockoutEventService lockoutEvents,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>
    /// Obtains an antiforgery request token.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult GetCsrfToken()
    {
        Response.Headers.CacheControl = "no-store";

        var tokens = antiforgery.GetAndStoreTokens(HttpContext);

        return Ok(new
        {
            token = tokens.RequestToken
        });
    }

    /// <summary>
    /// Authenticates an existing, confirmed account.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]

    public async Task<ActionResult<AuthenticatedUserDto>> Login(
        [FromBody] LoginRequestDto request,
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

        var user = await userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user is null || !user.IsActive)
            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });

        if (user.TwoFactorEnabled)
        {
            var mfaOptions = HttpContext.RequestServices
                .GetRequiredService<IOptions<AccountMfaOptions>>();

            if (!mfaOptions.Value.Enabled)
            {
                return Unauthorized(new
                {
                    code = "invalid_credentials",
                    message = "Invalid email or password."
                });
            }

            var issuance = HttpContext.RequestServices
                .GetRequiredService<AccountMfaChallengeIssuanceService>();

            var challenge = await issuance.IssueAsync(
                user.Id,
                request.Password,
                ct, rememberMe: request.RememberMe);

            if (challenge.Status == AccountMfaOperationStatus.LockedOut)
            {
                var remainingSeconds = challenge.RetryAfterSeconds ?? 900;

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

            if (challenge.Value is not null)
                return Accepted(challenge.Value);

            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });
        }

        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            try
            {
                await failedSignInEvents.RecordAsync(
                    user.Id,
                    Request.Headers.UserAgent.ToString(),
                    ct);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "Unable to record failed sign-in activity.");
            }

            var isLockedOut =
                result.IsLockedOut ||
                await userManager.IsLockedOutAsync(user);

            if (isLockedOut)
            {
                var lockoutEnd =
                    await userManager.GetLockoutEndDateAsync(user);

                if (lockoutEnd.HasValue)
                {
                    try
                    {
                        await lockoutEvents.RecordAsync(
                            user.Id,
                            lockoutEnd.Value,
                            Request.Headers.UserAgent.ToString(),
                            ct);
                    }
                    catch (OperationCanceledException)
                        when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception)
                    {
                        logger.LogWarning(
                            "Unable to record account lockout activity.");
                    }
                }

                var remainingSeconds = lockoutEnd.HasValue
                    ? Math.Max(
                        1,
                        (int)Math.Ceiling(
                            (lockoutEnd.Value - DateTimeOffset.UtcNow)
                            .TotalSeconds))
                    : 900;

                Response.Headers.RetryAfter =
                    remainingSeconds.ToString(
                        System.Globalization.CultureInfo.InvariantCulture);

                return StatusCode(
                    StatusCodes.Status429TooManyRequests,
                    new
                    {
                        code = "account_locked",
                        message = "Too many unsuccessful sign-in attempts. Please wait before trying again.",
                        retryAfterSeconds = remainingSeconds
                    });
            }

            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });
        }

        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });
        }

        user.LastLoginAt = DateTime.UtcNow;

        var updateResult = await userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            return StatusCode(500, new
            {
                message = "Unable to complete sign-in."
            });
        }

        var response = await userResponse.BuildAsync(user, ct);

        bool signedIn;

        try
        {
            signedIn = await sessionSignIn.SignInAsync(
                user,
                Request.Headers.UserAgent.ToString(),
                ct, rememberMe: request.RememberMe);
        }
        catch (AccountSessionCookieBudgetException)
        {
            return Conflict(new
            {
                code = "session_capacity_reached",
                message = "The browser session limit has been reached. Sign out of an existing session before continuing."
            });
        }

        if (!signedIn)
        {
            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });
        }

        if (!AccountSessionCookieIssuance.TryGetSessionId(
                HttpContext,
                out var sessionId))
        {
            throw new InvalidOperationException(
                "Successful sign-in requires a session identifier.");
        }

        response.SessionId = sessionId.ToString("N");

        return Ok(response);
    }

    /// <summary>
    /// Returns the authenticated user and accessible workspaces.
    /// </summary>
    [HttpGet("me")]
    public async Task<ActionResult<AuthenticatedUserDto>> Me(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
            return Unauthorized();

        if (!AccountSessionAuthenticatedContext.TryGetSessionId(
                HttpContext,
                out var sessionId))
        {
            return Unauthorized();
        }

        var response = await userResponse.BuildAsync(user, ct);

        response.SessionId = sessionId.ToString("N");

        return Ok(response);
    }

    /// <summary>
    /// Signs out the authenticated user.
    /// </summary>

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest(new
            {
                message = "Invalid or missing CSRF token."
            });
        }

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var authentication = await HttpContext.AuthenticateAsync(
            IdentityConstants.ApplicationScheme);

        if (!authentication.Succeeded ||
            !AccountSessionAuthentication.TryGetSessionId(
                authentication.Properties,
                out var sessionId))
        {
            return Unauthorized();
        }

        await sessionRevocation.RevokeAsync(
            user.Id,
            sessionId,
            AccountSessionRevocationReasons.Logout,
            HttpContext.RequestAborted);

        await signInManager.SignOutAsync();

        return NoContent();
    }

}
