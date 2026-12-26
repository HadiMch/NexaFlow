using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Passkeys;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/passkeys")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountPasskeyManagementController(
    IOptions<AccountPasskeyOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    IAntiforgery antiforgery,
    AccountPasskeyManagementService management)
    : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(AccountRateLimitingExtensions.PasskeyReadPolicy)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!options.Value.Enabled)
            return NotFound();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext, users, identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var result = await management.ListAsync(context.UserId, ct);

        return Ok(result);
    }

    [HttpPut("{passkeyId:guid}")]
    [EnableRateLimiting(AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> Rename(
        Guid passkeyId,
        [FromBody] AccountPasskeyRenameRequest request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext, users, identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var renamed = await management.RenameAsync(
            context.UserId,
            passkeyId,
            request.Name,
            ct);

        if (!renamed)
            return NotFound();

        return NoContent();
    }
    [HttpDelete("{passkeyId:guid}")]
    [EnableRateLimiting(AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> Revoke(
        Guid passkeyId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext, users, identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var result = await management.RevokeWithResultAsync(
            context.UserId, passkeyId, ct);

        return result switch
        {
            AccountPasskeyRevokeResult.Success => NoContent(),

            AccountPasskeyRevokeResult.LastAuthenticationMethod =>
                Conflict(new
                {
                    code = "LastAuthenticationMethod",
                    message = "Add another sign-in method before removing this passkey."
                }),

            AccountPasskeyRevokeResult.AccountUnavailable =>
                Unauthorized(),

            _ => NotFound()
        };
    }
}
