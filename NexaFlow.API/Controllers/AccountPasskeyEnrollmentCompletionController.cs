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
public sealed class AccountPasskeyEnrollmentCompletionController(
    IOptions<AccountPasskeyOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    IAntiforgery antiforgery,
    AccountPasskeyEnrollmentCompletionService completion)
    : ControllerBase
{
    [HttpPost("enrollment/complete")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> Complete(
        [FromBody] AccountPasskeyEnrollmentCompletionRequest request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        if (request.CeremonyId == Guid.Empty ||
            request.AttestationResponse is null ||
            string.IsNullOrWhiteSpace(request.Name) ||
            request.Name.Trim().Length > 100)
            return BadRequest();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var result = await completion.CompleteAsync(
            context.UserId,
            context.SessionId,
            context.SecurityStamp,
            request.CeremonyId,
            request.Name,
            request.AttestationResponse,
            ct);

        if (result is null)
            return Conflict(new
            {
                code = "passkey_enrollment_rejected",
                message = "Passkey enrollment could not be completed. Start again."
            });

        return Ok(new AccountPasskeyEnrollmentResult(
            result.Id,
            result.Name,
            result.CreatedAt));
    }
}
