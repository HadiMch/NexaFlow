using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/deactivation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountDeactivationPasskeyController(
    IOptions<AccountPasskeyOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    IAntiforgery antiforgery,
    AccountPasskeyDeactivationChallengeService challenges)
    : ControllerBase
{
    [HttpPost("passkey/options")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.AccountDeactivationPolicy)]
    public async Task<IActionResult> Begin(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var account = await users.FindByIdAsync(context.UserId);

        if (account is null)
            return Unauthorized();

        var result = await challenges.BeginAsync(
            account,
            context.SessionId,
            context.SecurityStamp,
            ct);

        if (result is null)
        {
            return Conflict(new
            {
                code = "passkey_deactivation_unavailable",
                message = "No eligible passkey is available."
            });
        }

        return Ok(new
        {
            ceremonyId = result.Value.CeremonyId,
            publicKey = result.Value.PublicKey
        });
    }
}
