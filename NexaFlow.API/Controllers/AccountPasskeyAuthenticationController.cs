using Fido2NetLib;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.DTOs.Passkeys;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth/passkeys")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountPasskeyAuthenticationController(
    IOptions<AccountPasskeyOptions> options,
    IAntiforgery antiforgery,
    SignInManager<ApplicationUser> signInManager,
    AuthenticatedUserResponseService userResponse,
    AccountSessionRevocationService revocation,
    AccountPasskeyAuthenticationChallengeService challenges,
    AccountPasskeyAuthenticationService authentication)
    : ControllerBase
{
    [HttpPost("options")]
    [EnableRateLimiting(AccountRateLimitingExtensions.PasskeyLoginPolicy)]
    public async Task<IActionResult> Begin(
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)]
        AccountPasskeyAuthenticationOptionsRequest? request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var result = await challenges.BeginAsync(ct, rememberMe: request?.RememberMe == true);

        if (result is null)
            return Unauthorized();

        return Ok(new
        {
            ceremonyId = result.Value.CeremonyId,
            publicKey = result.Value.PublicKey
        });
    }

    [HttpPost("complete")]
    [EnableRateLimiting(AccountRateLimitingExtensions.PasskeyLoginPolicy)]
    public async Task<ActionResult<AuthenticatedUserDto>> Complete(
        [FromBody] AccountPasskeyAuthenticationRequest request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        if (request.CeremonyId == Guid.Empty ||
            request.AssertionResponse is null)
            return BadRequest();

        try
        {
            var verified = await authentication.CompleteAsync(
                request.CeremonyId,
                request.AssertionResponse,
                Request.Headers.UserAgent.ToString(),
                ct);

            if (verified is null)
            {
                return Unauthorized(new
                {
                    code = "passkey_authentication_failed",
                    message = "Unable to authenticate with this passkey."
                });
            }

            AuthenticatedUserDto response;

            try
            {
                response = await userResponse.BuildAsync(
                    verified.Account,
                    ct);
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

            await AccountSessionSignInCookieIssuer.IssueAsync(
                verified.Account,
                verified.Session,
                signInManager,
                revocation);

            response.SessionId = verified.Session.Id.ToString("N");

            return Ok(response);
        }
        catch (AccountSessionCookieBudgetException)
        {
            return Conflict(new
            {
                code = "session_capacity_reached",
                message = "Sign out of an existing session before continuing."
            });
        }
        catch (Fido2VerificationException)
        {
            return Unauthorized(new
            {
                code = "passkey_authentication_failed",
                message = "Unable to authenticate with this passkey."
            });
        }
    }
}
