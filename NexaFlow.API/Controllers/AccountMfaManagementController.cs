using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Mfa;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/mfa")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
[EnableRateLimiting(
    AccountRateLimitingExtensions.MfaManagementPolicy)]
public sealed class AccountMfaManagementController(
    IOptions<AccountMfaOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    IAntiforgery antiforgery)
    : ControllerBase
{
    [HttpPost("disable")]
    public Task<IActionResult> Disable(
        [FromBody] AccountMfaManagementRequest request,
        CancellationToken ct) =>
        ExecuteAsync(
            request,
            AccountMfaManagementAction.Disable,
            ct);

    [HttpPost("recovery-codes/regenerate")]
    public Task<IActionResult> Regenerate(
        [FromBody] AccountMfaManagementRequest request,
        CancellationToken ct) =>
        ExecuteAsync(
            request,
            AccountMfaManagementAction.RegenerateRecoveryCodes,
            ct);

    private async Task<IActionResult> ExecuteAsync(
        AccountMfaManagementRequest request,
        AccountMfaManagementAction action,
        CancellationToken ct)
    {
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

        var service = HttpContext.RequestServices
            .GetRequiredService<AccountMfaManagementService>();

        var result = await service.ExecuteAsync(
            context.UserId,
            context.SessionId,
            context.SecurityStamp,
            request.Password,
            request.Code,
            request.UseRecoveryCode,
            action,
            ct);

        if (result.Value is null)
            return AccountMfaHttpResult.Failure(result.Status, Response, result.RetryAfterSeconds);

        await signInManager.SignOutAsync();

        if (action == AccountMfaManagementAction.Disable)
            return NoContent();

        return Ok(result.Value);
    }
}
