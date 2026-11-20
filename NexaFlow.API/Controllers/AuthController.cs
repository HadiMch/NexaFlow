using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AppDbContext db,
    IAntiforgery antiforgery) : ControllerBase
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
                message = "Invalid email or password."
            });

        var result = await signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized(new
            {
                message = "Unable to sign in with these credentials."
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

        return Ok(await BuildUserResponseAsync(user, ct));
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

        // Invalidate previously issued cookies for this account.
        var result = await userManager.UpdateSecurityStampAsync(user);

        if (!result.Succeeded)
        {
            return StatusCode(500, new
            {
                message = "Unable to revoke authentication sessions."
            });
        }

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