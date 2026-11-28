using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Sessions;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/sessions")]
public sealed class AccountSessionsController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AccountSessionReadService sessionRead,
    AccountSessionRevocationService sessionRevocation)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AccountSessionResponseDto>>> List(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var userId = userManager.GetUserId(User);
        var currentSessionId = await GetCurrentSessionIdAsync();

        if (userId is null || currentSessionId is null)
        {
            return Unauthorized();
        }

        return Ok(await sessionRead.ListAsync(
            userId,
            currentSessionId.Value,
            ct));
    }

    [HttpDelete("{sessionId:guid}")]
    public async Task<IActionResult> Revoke(
        Guid sessionId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var userId = userManager.GetUserId(User);
        var currentSessionId = await GetCurrentSessionIdAsync();

        if (userId is null || currentSessionId is null)
        {
            return Unauthorized();
        }

        var revoked = await sessionRevocation.RevokeAsync(
            userId,
            sessionId,
            AccountSessionRevocationReasons.UserRequested,
            ct);

        if (!revoked)
        {
            return NotFound();
        }

        if (sessionId == currentSessionId.Value)
        {
            await signInManager.SignOutAsync();
        }

        return NoContent();
    }

    [HttpPost("revoke-others")]
    public async Task<IActionResult> RevokeOthers(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var userId = userManager.GetUserId(User);
        var currentSessionId = await GetCurrentSessionIdAsync();

        if (userId is null || currentSessionId is null)
        {
            return Unauthorized();
        }

        await sessionRevocation.RevokeAllAsync(
            userId,
            AccountSessionRevocationReasons.RevokeOthers,
            currentSessionId,
            ct);

        return NoContent();
    }

    private async Task<Guid?> GetCurrentSessionIdAsync()
    {
        var authentication = await HttpContext.AuthenticateAsync(
            IdentityConstants.ApplicationScheme);

        return authentication.Succeeded &&
            AccountSessionAuthentication.TryGetSessionId(
                authentication.Properties,
                out var sessionId)
            ? sessionId
            : null;
    }
}
