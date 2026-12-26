using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Extensions;

public static class ExternalAuthenticationOidcConfiguration
{
    public static void Configure(
        OpenIdConnectOptions options,
        ExternalAuthenticationProviderOptions provider,
        string authority,
        string callbackPath)
    {
        options.Authority = authority;
        options.ClientId = provider.ClientId;
        options.ClientSecret = provider.ClientSecret;

        options.SignInScheme =
            ExternalAuthenticationSchemes.TemporaryCookie;

        options.CallbackPath = callbackPath;

        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;

        options.RequireHttpsMetadata = true;
        options.MapInboundClaims = false;

        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;

        // ASP.NET Core registers DeleteClaim("iss") by default.
        // The validated issuer is required for external identity keys.
        // Retain it after token validation for the temporary auth ticket.
        options.ClaimActions.Remove("iss");

        options.RemoteAuthenticationTimeout =
            ExternalAuthenticationSecurity.ChallengeLifetime;

        options.ProtocolValidator.RequireNonce = true;

        options.ProtocolValidator.NonceLifetime =
            ExternalAuthenticationSecurity.ChallengeLifetime;

        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateLifetime = true;
        options.TokenValidationParameters.RequireExpirationTime = true;
        options.TokenValidationParameters.RequireSignedTokens = true;
        options.TokenValidationParameters.ValidateIssuerSigningKey = true;

        options.TokenValidationParameters.ValidAudience =
            provider.ClientId;

        options.TokenValidationParameters.ClockSkew =
            TimeSpan.FromMinutes(1);

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.CorrelationCookie.HttpOnly = true;
        options.CorrelationCookie.SecurePolicy =
            CookieSecurePolicy.Always;
        options.CorrelationCookie.SameSite = SameSiteMode.None;
        options.CorrelationCookie.IsEssential = true;

        options.NonceCookie.HttpOnly = true;
        options.NonceCookie.SecurePolicy =
            CookieSecurePolicy.Always;
        options.NonceCookie.SameSite = SameSiteMode.None;
        options.NonceCookie.IsEssential = true;

        // The validated JWT issuer is authoritative. The OIDC principal
        // does not necessarily contain an ordinary "iss" claim.
        options.Events.OnTokenValidated = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("NexaFlow.ExternalAuthentication.Oidc");

            var validatedIssuer = context.SecurityToken?.Issuer;
            var principal = context.Principal;

            context.HttpContext.Items[
                "NexaFlow.Oidc.ValidatedPrincipal"] = principal;

            context.HttpContext.Items[
                "NexaFlow.Oidc.ValidatedIssuer"] = validatedIssuer;

            logger.LogInformation(
                "[ExternalAuth][OIDC-DIAG-PRINCIPAL-01] TokenValidated. Trace={Trace}; Scheme={Scheme}; Path={Path}; PrincipalPresent={PrincipalPresent}",
                context.HttpContext.TraceIdentifier,
                context.Scheme.Name,
                context.HttpContext.Request.Path,
                principal is not null);

            logger.LogInformation(
                "[ExternalAuth][OIDC-01] OnTokenValidated executed. HasValidatedIssuer={HasIssuer}; HasPrincipal={HasPrincipal}",
                !string.IsNullOrWhiteSpace(validatedIssuer),
                principal is not null);

            if (string.IsNullOrWhiteSpace(validatedIssuer) ||
                principal is null)
            {
                context.Fail(
                    "The validated external identity has no issuer.");

                return Task.CompletedTask;
            }

            var identity = principal.Identities.FirstOrDefault(
                candidate => candidate.IsAuthenticated);

            if (identity is null)
            {
                context.Fail(
                    "The validated external identity has no authenticated identity.");

                return Task.CompletedTask;
            }

            context.HttpContext.Items[
                "NexaFlow.Oidc.ValidatedIdentity"] = identity;

            context.HttpContext.Items[
                "NexaFlow.Oidc.ValidatedIdentityIssuers"] =
                    identity.FindAll("iss")
                        .Select(claim => claim.Value)
                        .Distinct(StringComparer.Ordinal)
                        .ToArray();

            var existingIssuers = principal
                .FindAll("iss")
                .Select(claim => claim.Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (existingIssuers.Any(existing =>
                    !string.Equals(
                        existing,
                        validatedIssuer,
                        StringComparison.Ordinal)))
            {
                context.Fail(
                    "The external identity issuer does not match the validated token issuer.");

                return Task.CompletedTask;
            }

            // The principal can contain multiple identities.
            // The temporary cookie must retain the issuer on the
            // authenticated identity selected for this OIDC scheme.
            var identityIssuers = identity
                .FindAll("iss")
                .Select(claim => claim.Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (identityIssuers.Any(existing =>
                    !string.Equals(
                        existing,
                        validatedIssuer,
                        StringComparison.Ordinal)))
            {
                context.Fail(
                    "The authenticated external identity issuer does not match the validated token issuer.");

                return Task.CompletedTask;
            }

            if (identityIssuers.Length == 0)
            {
                identity.AddClaim(
                    new Claim(
                        "iss",
                        validatedIssuer,
                        ClaimValueTypes.String,
                        validatedIssuer));

                logger.LogInformation(
                    "[ExternalAuth][OIDC-02] Trusted issuer added to authenticated identity.");
            }
            else
            {
                logger.LogInformation(
                    "[ExternalAuth][OIDC-02] Authenticated identity already contains matching issuer.");
            }

            logger.LogInformation(
                "[ExternalAuth][OIDC-03] Authenticated identity verified. HasIssuer={HasIssuer}; HasSubject={HasSubject}",
                identity.FindFirst("iss") is not null,
                identity.FindFirst("sub") is not null);

            return Task.CompletedTask;
        };
        options.Events.OnTicketReceived = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("NexaFlow.ExternalAuthentication.Oidc");

            var principal = context.Principal;
            var identities = principal?.Identities.ToArray();

            var validatedPrincipal =
                context.HttpContext.Items.TryGetValue(
                    "NexaFlow.Oidc.ValidatedPrincipal",
                    out var principalValue)
                    ? principalValue as ClaimsPrincipal
                    : null;

            var validatedIdentity =
                context.HttpContext.Items.TryGetValue(
                    "NexaFlow.Oidc.ValidatedIdentity",
                    out var identityValue)
                    ? identityValue as ClaimsIdentity
                    : null;

            var validatedIssuer =
                context.HttpContext.Items.TryGetValue(
                    "NexaFlow.Oidc.ValidatedIssuer",
                    out var issuerValue)
                    ? issuerValue as string
                    : null;

            var validatedIdentityIssuers =
                context.HttpContext.Items.TryGetValue(
                    "NexaFlow.Oidc.ValidatedIdentityIssuers",
                    out var issuerArrayValue)
                    ? issuerArrayValue as string[]
                    : null;

            var ticketIdentity =
                identities?.FirstOrDefault(identity => identity.IsAuthenticated);

            var ticketIssuers =
                (identities ?? Array.Empty<ClaimsIdentity>())
                    .SelectMany(identity => identity.FindAll("iss"))
                    .Select(claim => claim.Value)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

            logger.LogInformation(
                "[ExternalAuth][OIDC-DIAG-PRINCIPAL-02] TicketReceived. Trace={Trace}; Scheme={Scheme}; Path={Path}; ValidatedPrincipalPresent={ValidatedPrincipalPresent}; SamePrincipal={SamePrincipal}; ValidatedIdentityPresent={ValidatedIdentityPresent}; SameIdentity={SameIdentity}; ValidatedIssuer={ValidatedIssuer}; ValidatedIdentityIssuers={ValidatedIdentityIssuers}; TicketIssuers={TicketIssuers}",
                context.HttpContext.TraceIdentifier,
                context.Scheme.Name,
                context.HttpContext.Request.Path,
                validatedPrincipal is not null,
                ReferenceEquals(validatedPrincipal, principal),
                validatedIdentity is not null,
                ReferenceEquals(validatedIdentity, ticketIdentity),
                validatedIssuer,
                string.Join(",", validatedIdentityIssuers ?? Array.Empty<string>()),
                string.Join(",", ticketIssuers));

            logger.LogInformation(
                "[ExternalAuth][OIDC-04] Ticket received. HasPrincipal={HasPrincipal}; IdentityCount={IdentityCount}; HasIssuer={HasIssuer}; HasSubject={HasSubject}",
                principal is not null,
                identities?.Length ?? 0,
                principal?.FindFirst("iss") is not null,
                principal?.FindFirst("sub") is not null);

            if (identities is not null)
            {
                for (var i = 0; i < identities.Length; i++)
                {
                    var identity = identities[i];

                    logger.LogInformation(
                        "[ExternalAuth][OIDC-04A] Ticket identity. Index={Index}; Authenticated={Authenticated}; AuthenticationType={AuthenticationType}; HasIssuer={HasIssuer}; HasSubject={HasSubject}",
                        i,
                        identity.IsAuthenticated,
                        identity.AuthenticationType,
                        identity.FindFirst("iss") is not null,
                        identity.FindFirst("sub") is not null);
                }
            }

            return Task.CompletedTask;
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();

            context.Response.Headers.CacheControl = "no-store";

            context.Response.Redirect(
                ExternalAuthenticationPaths.Failure);

            return Task.CompletedTask;
        };
    }
}
