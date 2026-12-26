using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/auth/remembered-sessions")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountRememberedSessionsController(
    IAntiforgery antiforgery,
    AccountRememberedSessionService sessions)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("list")]
    [EnableRateLimiting(AccountRateLimitingExtensions.RememberedSessionPolicy)]
    public async Task<ActionResult<
        IReadOnlyList<RememberedAccountSessionDto>>> List(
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

        var result = await sessions.ListAsync(HttpContext, ct);

        return Ok(result);
    }
}
