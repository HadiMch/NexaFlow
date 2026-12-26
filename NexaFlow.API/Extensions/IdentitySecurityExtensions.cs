
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Extensions;

public static class IdentitySecurityExtensions
{
    public static IServiceCollection AddIdentitySecurity(
        this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            // Password security.
            options.Password.RequiredLength = 14;
            options.Password.RequiredUniqueChars = 4;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;

            // Account lockout.
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // Identity requirements.
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = true;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-NexaFlow.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";

            options.ExpireTimeSpan = AccountSessionAuthentication.Lifetime;
            options.SlidingExpiration = false;

            options.Events.OnValidatePrincipal =
                AccountSessionCookieValidator.ValidateAsync;

            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;

                return Task.CompletedTask;
            };

            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;

                return Task.CompletedTask;
            };
        });

        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            // Check revocation on every authenticated request.
            options.ValidationInterval = TimeSpan.Zero;
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";

            options.Cookie.Name = "__Host-NexaFlow.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy =
                new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            options.AddPolicy(
                SystemRoles.AdministratorPolicy,
                policy => policy.RequireRole(
                    SystemRoles.Administrator));
        });

        // Server-side workspace authorization.
        services.AddScoped<WorkspaceAccessService>();

        services.AddHttpContextAccessor();
        services.AddScoped<WorkspaceRequestContext>();
        services.AddScoped<WorkspaceMembershipService>();
        services.AddScoped<WorkspaceService>();
        services.AddScoped<WorkspaceDeletionRequestService>();
        services.AddScoped<WorkspaceRestorationService>();
        services.AddScoped<WorkspacePurgeService>();

        services.AddSessionModule();

        services.AddScoped<AccountRememberedTicketReader>();
        services.AddScoped<AccountRememberedSessionService>();
        services.AddAccountMfaModule();
        services.AddExternalAuthenticationModule(configuration);

        return services;
    }
}
