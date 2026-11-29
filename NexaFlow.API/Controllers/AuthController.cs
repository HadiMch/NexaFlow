using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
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
    AppDbContext db,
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
            await signInManager.SignOutAsync();

            return StatusCode(500, new
            {
                message = "Unable to complete sign-in."
            });
        }

        var response = await BuildUserResponseAsync(user, ct);

        var signedIn = await sessionSignIn.SignInAsync(
            user,
            Request.Headers.UserAgent.ToString(),
            ct);

        if (!signedIn)
        {
            return Unauthorized(new
            {
                code = "invalid_credentials",
                message = "Invalid email or password."
            });
        }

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

        return Ok(await BuildUserResponseAsync(user, ct));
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

    private async Task<AuthenticatedUserDto> BuildUserResponseAsync(
        ApplicationUser user,
        CancellationToken ct)
    {
        var memberships = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(membership =>
                membership.UserId == user.Id)
            .Select(membership => new
            {
                membership.WorkspaceId,
                membership.Workspace.Name,
                membership.Role
            })
            .OrderBy(membership => membership.Name)
            .ToListAsync(ct);

        return new AuthenticatedUserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Workspaces = memberships
                .Select(membership => new UserWorkspaceDto
                {
                    Id = membership.WorkspaceId,
                    Name = membership.Name,
                    Role = membership.Role.ToString()
                })
                .ToList()
        };
    }
}