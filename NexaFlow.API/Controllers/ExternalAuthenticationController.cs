using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/auth/external")]
public sealed class ExternalAuthenticationController(
    ExternalAuthenticationOperationIssuer operationIssuer,
    ExternalAuthenticationOperationConsumer operationConsumer,
    ExternalAuthenticationStartTicketService ticketService,
    ExternalAuthenticationProviderAvailability availability,
    ExternalAuthenticationLoginService loginService,
    AccountMfaChallengeIssuanceService mfaChallenges,
    UserManager<ApplicationUser> users,
    IOptions<IdentityOptions> identityOptions,
    ExternalAuthenticationAccountManagementService accountManagement,
    AccountSessionSignInService sessionSignIn,
    AccountSessionValidationService sessionValidation,
    IAntiforgery antiforgery,
    ExternalAuthenticationFrontendRedirect frontendRedirect,
    ILogger<ExternalAuthenticationController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet("linked")]
    public async Task<IActionResult> ListLinkedAccounts(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var accounts = await accountManagement.ListAsync(context.UserId);

        return Ok(accounts);
    }

    [Authorize]
    [HttpDelete("{provider}/link")]
    public async Task<IActionResult> UnlinkAccount(
        string provider,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        try
        {
            await antiforgery.ValidateRequestAsync(HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return BadRequest();
        }

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var result = await accountManagement.UnlinkAsync(context.UserId, provider, context.SessionId, context.SecurityStamp, ct);

        return result switch
        {
            ExternalAuthenticationUnlinkResult.Success =>
                NoContent(),

            ExternalAuthenticationUnlinkResult.NotFound =>
                NotFound(),

            ExternalAuthenticationUnlinkResult.LastAuthenticationMethod =>
                Conflict(new
                {
                    code = "LastAuthenticationMethod",
                    message = "Add another sign-in method before disconnecting this account."
                }),

            ExternalAuthenticationUnlinkResult.AccountUnavailable =>
                Unauthorized(),

            _ => StatusCode(500)
        };
    }
    [AllowAnonymous]
    [HttpGet("providers")]
    public ActionResult<ExternalAuthenticationProvidersResponse>
        GetProviders()
    {
        Response.Headers.CacheControl = "no-store";

        return Ok(new ExternalAuthenticationProvidersResponse(
            availability.IsEnabled(ExternalAuthenticationProviders.Google),
            availability.IsEnabled(ExternalAuthenticationProviders.Microsoft)));
    }

    [AllowAnonymous]
    [HttpGet("{provider}/start")]
    public async Task<IActionResult> Start(
        string provider,
        [FromQuery] bool rememberMe = false,
        [FromQuery] string returnPath = "/dashboard",
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "no-store";

        if (User.Identity?.IsAuthenticated == true)
            return Conflict();

        var normalizedProvider = NormalizeProvider(provider);

        if (normalizedProvider is null ||
            !availability.IsEnabled(normalizedProvider))
            return NotFound();

        var scheme =
            ExternalAuthenticationSchemes.ResolveProviderScheme(
                normalizedProvider);

        if (scheme is null ||
            !ExternalAuthenticationReturnPath.IsAllowed(returnPath))
            return BadRequest();

        var issued = await operationIssuer.IssueAsync(
            normalizedProvider,
            ExternalAuthenticationPurpose.SignIn,
            rememberMe,
            returnPath,
            ct);

        return ChallengeProvider(
            scheme,
            issued,
            normalizedProvider,
            ExternalAuthenticationPurpose.SignIn,
            rememberMe,
            returnPath);
    }

    [Authorize]
    [HttpPost("{provider}/link")]
    public async Task<IActionResult> Link(
        string provider,
        [FromQuery] string returnPath = "/account",
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "no-store";

        try
        {
            await antiforgery.ValidateRequestAsync(HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return BadRequest();
        }

        var normalizedProvider = NormalizeProvider(provider);

        if (normalizedProvider is null ||
            !availability.IsEnabled(normalizedProvider))
            return NotFound();

        if (!ExternalAuthenticationReturnPath.IsAllowed(returnPath))
            return BadRequest();

        var user = await users.GetUserAsync(User);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed)
            return Unauthorized();

        if (!AccountSessionAuthenticatedContext.TryGetSessionId(
                HttpContext,
                out var sessionId))
            return Unauthorized();

        if (!await sessionValidation.IsValidAsync(
                sessionId,
                user.Id,
                ct))
            return Unauthorized();

        var securityStamp = await users.GetSecurityStampAsync(user);

        if (string.IsNullOrWhiteSpace(securityStamp))
            return Unauthorized();

        var scheme =
            ExternalAuthenticationSchemes.ResolveProviderScheme(
                normalizedProvider);

        if (scheme is null)
            return NotFound();

        var issued = await operationIssuer.IssueAsync(
            normalizedProvider,
            ExternalAuthenticationPurpose.LinkAccount,
            false,
            returnPath,
            ct,
            user.Id,
            sessionId,
            securityStamp);

        var ticket = new ExternalAuthenticationStartTicket(
            issued.OperationId,
            normalizedProvider,
            issued.State,
            ExternalAuthenticationPurpose.LinkAccount,
            false,
            returnPath);

        var protectedTicket = ticketService.Protect(ticket);

        Response.Cookies.Append(
            ExternalAuthenticationCookieNames.BrowserBinding(
                issued.OperationId),
            issued.BrowserBinding,
            ExternalAuthenticationCookieNames.BindingOptions(
                issued.ExpiresAt));

        Response.Cookies.Append(
            ExternalAuthenticationCookieNames.LaunchTicket(
                issued.OperationId),
            protectedTicket,
            ExternalAuthenticationCookieNames.LaunchTicketOptions(
                issued.ExpiresAt));

        return Ok(new
        {
            launchUrl =
                $"/api/auth/external/{provider.ToLowerInvariant()}/link/launch/{issued.OperationId:N}"
        });
    }

    [AllowAnonymous]
    [HttpGet("{provider}/link/launch/{operationId:guid}")]
    public IActionResult LaunchLink(
        string provider,
        Guid operationId)
    {
        Response.Headers.CacheControl = "no-store";

        var normalizedProvider = NormalizeProvider(provider);

        if (normalizedProvider is null ||
            !availability.IsEnabled(normalizedProvider))
            return NotFound();

        var cookieName =
            ExternalAuthenticationCookieNames.LaunchTicket(operationId);

        if (!Request.Cookies.TryGetValue(
                cookieName,
                out var protectedTicket) ||
            !ticketService.TryUnprotect(
                protectedTicket,
                out var ticket) ||
            ticket is null ||
            ticket.OperationId != operationId ||
            ticket.Provider != normalizedProvider ||
            ticket.Purpose != ExternalAuthenticationPurpose.LinkAccount ||
            ticket.RememberMe)
        {
            Response.Cookies.Delete(
                cookieName,
                ExternalAuthenticationCookieNames.LaunchTicketDeletionOptions());

            return FailureRedirect();
        }

        Response.Cookies.Delete(
            cookieName,
            ExternalAuthenticationCookieNames.LaunchTicketDeletionOptions());

        var bindingCookieName =
            ExternalAuthenticationCookieNames.BrowserBinding(operationId);

        if (!Request.Cookies.TryGetValue(
                bindingCookieName,
                out var browserBinding) ||
            string.IsNullOrWhiteSpace(browserBinding))
            return FailureRedirect();

        var scheme =
            ExternalAuthenticationSchemes.ResolveProviderScheme(
                normalizedProvider);

        if (scheme is null)
            return NotFound();

        var properties = new AuthenticationProperties
        {
            RedirectUri =
                ExternalAuthenticationPaths.TemporaryCompletion
        };

        properties.Items[
            ExternalAuthenticationCookieNames.StartTicketProperty] =
                protectedTicket;

        return Challenge(properties, scheme);
    }
    [AllowAnonymous]
    [HttpGet("complete")]
    public async Task<IActionResult> Complete(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        logger.LogInformation(
            "[ExternalAuth][01] Completion endpoint reached. CookieCount={CookieCount}",
            Request.Cookies.Count);

        var temporary = await HttpContext.AuthenticateAsync(
            ExternalAuthenticationSchemes.TemporaryCookie);

        if (temporary.Principal is not null)
        {
            var identityIndex = 0;

            foreach (var identity in temporary.Principal.Identities)
            {
                logger.LogInformation(
                    "[ExternalAuth][02A] Temporary identity. Index={Index}; Authenticated={Authenticated}; AuthenticationType={AuthenticationType}; HasIssuer={HasIssuer}; HasSubject={HasSubject}; ClaimTypes={ClaimTypes}",
                    identityIndex++,
                    identity.IsAuthenticated,
                    identity.AuthenticationType,
                    identity.FindFirst("iss") is not null,
                    identity.FindFirst("sub") is not null,
                    string.Join(
                        ",",
                        identity.Claims
                            .Select(claim => claim.Type)
                            .Distinct()));
            }
        }
        var hasStartTicket = temporary.Properties?.Items.ContainsKey(
            ExternalAuthenticationCookieNames.StartTicketProperty) == true;

        logger.LogInformation(
            "[ExternalAuth][02] Temporary authentication inspected. Succeeded={Succeeded}; HasPrincipal={HasPrincipal}; HasProperties={HasProperties}; HasStartTicket={HasStartTicket}; FailureType={FailureType}",
            temporary.Succeeded,
            temporary.Principal is not null,
            temporary.Properties is not null,
            hasStartTicket,
            temporary.Failure?.GetType().Name);

        if (!temporary.Succeeded ||
            temporary.Principal is null ||
            temporary.Properties is null ||
            !temporary.Properties.Items.TryGetValue(
                ExternalAuthenticationCookieNames.StartTicketProperty,
                out var protectedTicket) ||
            !ticketService.TryUnprotect(
                protectedTicket,
                out var ticket) ||
            ticket is null)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT] Temporary authentication or start-ticket validation failed.");

            return await RejectAsync();
        }

        logger.LogInformation(
            "[ExternalAuth][03] Start ticket validated. Provider={Provider}; Purpose={Purpose}",
            ticket.Provider,
            ticket.Purpose);

        var cookieName =
            ExternalAuthenticationCookieNames.BrowserBinding(
                ticket.OperationId);

        if (!Request.Cookies.TryGetValue(
                cookieName,
                out var browserBinding))
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT] Browser-binding cookie missing.");

            return await RejectAsync();
        }

        logger.LogInformation(
            "[ExternalAuth][04] Browser-binding cookie found.");

        var operation = await operationConsumer.ConsumeAsync(
            ticket.Provider,
            ticket.State,
            browserBinding,
            ct);

        logger.LogInformation(
            "[ExternalAuth][05] Operation consumption completed. Found={Found}",
            operation is not null);

        Response.Cookies.Delete(
            cookieName,
            ExternalAuthenticationCookieNames.DeletionOptions());

        await HttpContext.SignOutAsync(
            ExternalAuthenticationSchemes.TemporaryCookie);

        var operationMatchesTicket = operation is not null &&
            operation.Id == ticket.OperationId &&
            operation.Provider == ticket.Provider &&
            operation.Purpose == ticket.Purpose &&
            operation.RememberMe == ticket.RememberMe &&
            operation.ReturnPath == ticket.ReturnPath;

        if (operation is null || !operationMatchesTicket)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT] Operation mismatch. Found={Found}; Id={Id}; Provider={Provider}; Purpose={Purpose}; ReturnPath={ReturnPath}",
                operation is not null,
                operation?.Id == ticket.OperationId,
                operation?.Provider == ticket.Provider,
                operation?.Purpose == ticket.Purpose,
                operation?.ReturnPath == ticket.ReturnPath);

            return FailureRedirect();
        }

        logger.LogInformation(
            "[ExternalAuth][06] Operation matches protected ticket.");

        if (ticket.Purpose == ExternalAuthenticationPurpose.LinkAccount)
        {
            logger.LogInformation(
                "[ExternalAuth][07] Entering account-linking workflow. Provider={Provider}",
                ticket.Provider);

            return await CompleteLinkAsync(
                operation,
                temporary.Principal,
                ct);
        }

        if (ticket.Purpose != ExternalAuthenticationPurpose.SignIn)
            return FailureRedirect();

        return await CompleteSignInAsync(
            ticket,
            temporary.Principal,
            ct);
    }

    private async Task<IActionResult> CompleteLinkAsync(
        ExternalAuthenticationOperation operation,
        System.Security.Claims.ClaimsPrincipal externalPrincipal,
        CancellationToken ct)
    {
        logger.LogInformation(
            "[ExternalAuth][08] Link completion started. Provider={Provider}",
            operation.Provider);

        if (string.IsNullOrWhiteSpace(operation.UserId) ||
            operation.SessionId is not Guid expectedSessionId ||
            expectedSessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(operation.SecurityStamp))
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-08] Invalid stored linking context. HasUserId={HasUserId}; HasSessionId={HasSessionId}; HasSecurityStamp={HasSecurityStamp}",
                !string.IsNullOrWhiteSpace(operation.UserId),
                operation.SessionId.HasValue,
                !string.IsNullOrWhiteSpace(operation.SecurityStamp));

            return FailureRedirect();
        }

        logger.LogInformation(
            "[ExternalAuth][09] Linking context validated.");

        var currentUser = await users.FindByIdAsync(operation.UserId);

        if (currentUser is null ||
            !currentUser.IsActive ||
            !currentUser.EmailConfirmed)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-09] Account eligibility failed. UserFound={UserFound}; IsActive={IsActive}; EmailConfirmed={EmailConfirmed}",
                currentUser is not null,
                currentUser?.IsActive,
                currentUser?.EmailConfirmed);

            return FailureRedirect();
        }

        logger.LogInformation(
            "[ExternalAuth][10] Account found and eligible.");

        var sessionIsValid = await sessionValidation.IsValidAsync(
            expectedSessionId,
            operation.UserId,
            ct);

        logger.LogInformation(
            "[ExternalAuth][11] Original session validation completed. Valid={Valid}",
            sessionIsValid);

        if (!sessionIsValid)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-11] Original account session is invalid.");

            return FailureRedirect();
        }

        var currentStamp =
            await users.GetSecurityStampAsync(currentUser);

        var currentStampMatches = string.Equals(
            currentStamp,
            operation.SecurityStamp,
            StringComparison.Ordinal);

        logger.LogInformation(
            "[ExternalAuth][12] Initial security-stamp validation completed. Matches={Matches}",
            currentStampMatches);

        if (!currentStampMatches)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-12] Initial security-stamp mismatch.");

            return FailureRedirect();
        }

        var refreshedUser =
            await users.FindByIdAsync(operation.UserId);

        if (refreshedUser is null ||
            !refreshedUser.IsActive ||
            !refreshedUser.EmailConfirmed)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-13] Refreshed account eligibility failed. UserFound={UserFound}; IsActive={IsActive}; EmailConfirmed={EmailConfirmed}",
                refreshedUser is not null,
                refreshedUser?.IsActive,
                refreshedUser?.EmailConfirmed);

            return FailureRedirect();
        }

        var refreshedStamp =
            await users.GetSecurityStampAsync(refreshedUser);

        var refreshedStampMatches = string.Equals(
            refreshedStamp,
            operation.SecurityStamp,
            StringComparison.Ordinal);

        logger.LogInformation(
            "[ExternalAuth][14] Refreshed security-stamp validation completed. Matches={Matches}",
            refreshedStampMatches);

        if (!refreshedStampMatches)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-14] Refreshed security-stamp mismatch.");

            return FailureRedirect();
        }

        logger.LogInformation(
            "[ExternalAuth][15] Calling external login linking service. Provider={Provider}",
            operation.Provider);

        var result = await loginService.LinkAsync(
            refreshedUser,
            operation.Provider,
            externalPrincipal,
            expectedSessionId,
            operation.SecurityStamp,
            ct);

        if (!result.Succeeded)
        {
            var errorCodes = string.Join(
                ",",
                result.Errors.Select(error => error.Code));

            logger.LogWarning(
                "[ExternalAuth][REJECT-15] Linking service rejected operation. ErrorCodes={ErrorCodes}",
                errorCodes);

            return FailureRedirect();
        }

        logger.LogInformation(
            "[ExternalAuth][16] External account linked successfully. Provider={Provider}",
            operation.Provider);

        return Redirect(
            frontendRedirect.Build(operation.ReturnPath));
    }
    private async Task<IActionResult> CompleteSignInAsync(
        ExternalAuthenticationStartTicket ticket,
        System.Security.Claims.ClaimsPrincipal externalPrincipal,
        CancellationToken ct)
    {
        var user = await loginService.FindLinkedUserAsync(
            ticket.Provider,
            externalPrincipal);

        if (user is null)
        {
            return Redirect(frontendRedirect.Build(
                ExternalAuthenticationPaths.NotLinked));
        }

        if (!user.IsActive || !user.EmailConfirmed)
            return FailureRedirect();

        if (await users.IsLockedOutAsync(user))
        {
            return Redirect(frontendRedirect.Build(
                ExternalAuthenticationPaths.LockedOut));
        }

        if (user.TwoFactorEnabled)
        {
            var challenge =
                await mfaChallenges.IssueAfterExternalAuthenticationAsync(
                    user.Id,
                    ticket.RememberMe,
                    ct);

            if (challenge.Status ==
                AccountMfaOperationStatus.LockedOut)
            {
                return Redirect(frontendRedirect.Build(
                    ExternalAuthenticationPaths.LockedOut));
            }

            if (challenge.Value is not { } issuedChallenge)
                return FailureRedirect();

            Response.Cookies.Append(
                ExternalAuthenticationMfaCookie.Name,
                issuedChallenge.ChallengeToken,
                ExternalAuthenticationMfaCookie.CreateOptions(
                    issuedChallenge.ExpiresAt));

            return Redirect(frontendRedirect.Build(
                ExternalAuthenticationPaths.MfaRequired));
        }

        var signedInSessionId =
            await sessionSignIn.SignInWithSessionAsync(
                user,
                Request.Headers.UserAgent.ToString(),
                ct,
                ticket.RememberMe);

        if (signedInSessionId is not Guid sessionId)
            return FailureRedirect();

        var redirectUrl =
            frontendRedirect.Build(ticket.ReturnPath);

        return Redirect(
            $"{redirectUrl}#nexaflow-session={sessionId:N}");
    }

    private IActionResult ChallengeProvider(
        string scheme,
        ExternalAuthenticationIssuedOperation issued,
        string provider,
        ExternalAuthenticationPurpose purpose,
        bool rememberMe,
        string returnPath)
    {
        var ticket = new ExternalAuthenticationStartTicket(
            issued.OperationId,
            provider,
            issued.State,
            purpose,
            rememberMe,
            returnPath);

        var protectedTicket = ticketService.Protect(ticket);

        Response.Cookies.Append(
            ExternalAuthenticationCookieNames.BrowserBinding(
                issued.OperationId),
            issued.BrowserBinding,
            ExternalAuthenticationCookieNames.BindingOptions(
                issued.ExpiresAt));

        var properties = new AuthenticationProperties
        {
            RedirectUri =
                ExternalAuthenticationPaths.TemporaryCompletion
        };

        properties.Items[
            ExternalAuthenticationCookieNames.StartTicketProperty] =
                protectedTicket;

        return Challenge(properties, scheme);
    }

    private IActionResult FailureRedirect()
    {
        return Redirect(
            frontendRedirect.Build(
                ExternalAuthenticationPaths.Failure));
    }

    private async Task<IActionResult> RejectAsync()
    {
        await HttpContext.SignOutAsync(
            ExternalAuthenticationSchemes.TemporaryCookie);

        return FailureRedirect();
    }

    private static string? NormalizeProvider(string? provider)
    {
        if (string.Equals(
                provider, "google",
                StringComparison.OrdinalIgnoreCase))
            return ExternalAuthenticationProviders.Google;

        if (string.Equals(
                provider, "microsoft",
                StringComparison.OrdinalIgnoreCase))
            return ExternalAuthenticationProviders.Microsoft;

        return null;
    }
}
