
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using NexaFlow.API.Data;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Development;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile(
        "/run/secrets/nexaflow-secrets.json",
        optional: !builder.Environment.IsProduction(),
        reloadOnChange: false)
    .AddEnvironmentVariables()
    .AddCommandLine(args);
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(180);
    options.IncludeSubDomains = true;
});

// ==================================================
// 1. DATABASE
// ==================================================

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// ==================================================
// 2. BUSINESS SERVICES
// ==================================================

builder.Services.AddBusinessTaskModule();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddScoped<TaskTrendService>();

// ==================================================
// 3. AI SERVICES
// ==================================================

builder.Services.AddScoped<AiAssistantService>();
builder.Services.AddHttpClient<GroqService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// ==================================================
// 4. IDENTITY AND AUTHENTICATION
// ==================================================

builder.Services.AddNexaFlowDataProtection(
    builder.Configuration,
    builder.Environment);

builder.Services.AddIdentitySecurity(builder.Configuration);

builder.Services.AddAccountPasskeyModule(builder.Configuration);
builder.Services.AddMultiAccountAuthentication();
builder.Services.AddSecurityActivityModule();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<
        NexaFlow.API.Services.SecurityActivity.AccountSecurityEventRetentionWorker>();
}

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<
        AccountSessionRetentionWorker>();
}
builder.Services.AddAccountModule(builder.Configuration);
builder.Services.AddAccountRegistrationModule(builder.Configuration);
builder.Services.AddWorkspaceInvitationModule(builder.Configuration);
builder.Services.AddWorkspaceOwnershipTransferModule();
builder.Services.AddEmailModule(builder.Configuration);
builder.Services.AddAccountSecurityNotificationModule(
    builder.Configuration);

// ==================================================
// 5. API CONTROLLERS AND DOCUMENTATION
// ==================================================

builder.Services.AddControllers();
builder.Services.AddCustomerModule();
builder.Services.AddCustomerActivityModule();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "NexaFlow API",
        Version = "v1",
        Description =
            "NexaFlow is a full-stack business management " +
            "application providing APIs for customer management, " +
            "inventory, CRM activities, business tasks, " +
            "analytics, and an AI assistant."
    });

    var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// ==================================================
// 6. GLOBAL ERROR HANDLING
// ==================================================

builder.Services.AddProblemDetails();

// ==================================================
// 7. DEVELOPMENT CORS
// ==================================================

builder.Services.AddNexaFlowHostingSecurity(
    builder.Configuration,
    builder.Environment);


// ==================================================
// 8. AI RATE LIMITING
// ==================================================

builder.Services.AddAiRateLimiting();
builder.Services.AddAiConversations();
builder.Services.AddGlobalSearchRateLimiting();
builder.Services.AddAccountRateLimiting();
builder.Services.AddWorkspaceInvitationRateLimiting();
builder.Services.AddWorkspaceOwnershipTransferRateLimiting();

// ==================================================
// 9. BUILD APPLICATION
// ==================================================
builder.Services.AddExceptionHandler<WorkspaceExceptionHandler>();
builder.Services.AddProductModule();
builder.Services.AddScoped<NexaFlow.API.Services.Search.GlobalSearchService>();

var app = builder.Build();

// PASSKEY_AUTH_NO_STORE_MIDDLEWARE
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments(
        "/api/auth/passkeys"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
    }

    await next();
});

app.UseExceptionHandler();

// ==================================================
// 10. DEVELOPMENT API DOCUMENTATION
// ==================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "NexaFlow API v1");
        options.DocumentTitle = "NexaFlow API Documentation";
    });

    app.MapOpenApi();
}

// ==================================================
// 11. HTTP PIPELINE
// ==================================================

app.UseForwardedHeaders();

if (!app.Environment.IsEnvironment("Testing"))
{
    if (app.Environment.IsProduction())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors(HostingSecurityExtensions.CorsPolicyName);

// Authentication must run before authorization.
app.UseAuthentication();

// Remove cookies belonging to expired or revoked account sessions.
app.UseAccountSessionCookieCleanup();

// Validate CSRF for state-changing requests
// authenticated with the Identity application cookie.
app.UseCookieCsrfProtection();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapGet("/healthz", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

// ==================================================
// 12. START APPLICATION
// ==================================================

if (args.Contains("--grant-dev-administrator", StringComparer.Ordinal))
{
    await DevelopmentAdministratorProvisioner.RunAsync(app);
    return;
}
if (args.Contains("--provision-dev-account", StringComparer.Ordinal))
{
    await DevelopmentAccountProvisioner.RunAsync(app);
    return;
}

app.Run();

public partial class Program { }