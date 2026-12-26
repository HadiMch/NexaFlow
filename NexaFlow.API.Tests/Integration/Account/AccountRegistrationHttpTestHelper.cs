using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationHttpTestHelper
    : IAsyncDisposable
{
    public const string RegisterEndpoint =
        "/api/auth/register";

    public const string ConfirmEndpoint =
        "/api/auth/register/confirm";

    public const string ResendEndpoint =
        "/api/auth/register/resend";

    public const string Password =
        "Synthetic-registration-password-123!";

    public string Email { get; } =
        $"registration-http-{Guid.NewGuid():N}@example.com";

    public AuthenticationTestFixture Fixture { get; }

    public AccountRegistrationHttpTestHelper(
        bool enabled = true)
    {
        Fixture = new AuthenticationTestFixture(
            enableAccountRegistration: enabled);
    }

    public RegisterRequestDto CreateRequest()
    {
        return new RegisterRequestDto
        {
            Email = Email,
            DisplayName = "Registration Test User",
            Password = Password,
            ConfirmPassword = Password,
            WorkspaceName = "HTTP registration workspace"
        };
    }

    public async Task<ConfirmRegistrationRequestDto>
        SubmitAndCreateConfirmationAsync()
    {
        var csrf = await Fixture.GetCsrfAsync();

        using var response = await Fixture.PostWithCsrfAsync(
            RegisterEndpoint,
            csrf,
            CreateRequest());

        Assert.Equal(
            System.Net.HttpStatusCode.Accepted,
            response.StatusCode);

        return await CreateConfirmationAsync();
    }

    public async Task<ConfirmRegistrationRequestDto>
        CreateConfirmationAsync()
    {
        var registration =
            await Fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Email == Email &&
                    item.ConsumedAt == null &&
                    item.CancelledAt == null);

        var delivery =
            await Fixture.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == registration.Id);

        using var scope = Fixture.CreateIndependentScope();

        var protector = Microsoft.Extensions.DependencyInjection
            .ServiceProviderServiceExtensions
            .GetRequiredService<
                NexaFlow.API.Services.Account.AccountRegistrationTokenProtector>(
                    scope.ServiceProvider);

        Assert.True(protector.TryUnprotect(
            registration.Id,
            delivery.ProtectedToken,
            out var token));

        return new ConfirmRegistrationRequestDto
        {
            RequestId = registration.Id,
            Token = token,
            Password = Password
        };
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            var db = Fixture.Db;

            db.ChangeTracker.Clear();

            var normalized =
                Fixture.Users.NormalizeEmail(Email);

            var ids = await db.Users
                .Where(item =>
                    item.NormalizedEmail == normalized)
                .Select(item => item.Id)
                .ToListAsync();

            foreach (var userId in ids)
            {
                var workspaceIds =
                    await db.WorkspaceMemberships
                        .Where(item =>
                            item.UserId == userId)
                        .Select(item => item.WorkspaceId)
                        .ToListAsync();

                await db.WorkspaceMemberships
                    .Where(item =>
                        item.UserId == userId)
                    .ExecuteDeleteAsync();

                foreach (var workspaceId in workspaceIds)
                {
                    await db.Workspaces
                        .Where(item =>
                            item.Id == workspaceId &&
                            item.Name ==
                                "HTTP registration workspace" &&
                            !db.WorkspaceMemberships.Any(
                                membership =>
                                    membership.WorkspaceId ==
                                    item.Id))
                        .ExecuteDeleteAsync();
                }

                await db.AccountSecurityNotifications
                    .Where(item =>
                        item.UserId == userId)
                    .ExecuteDeleteAsync();

                await db.Users
                    .Where(item => item.Id == userId)
                    .ExecuteDeleteAsync();
            }
        }
        finally
        {
            await Fixture.DisposeAsync();
        }
    }

    public const string RegisterWithPhotoEndpoint =
        "/api/auth/register/with-photo";

    public MultipartFormDataContent CreatePhotoRequest(
        byte[] image,
        string contentType = "image/jpeg",
        string fileName = "profile-photo.jpg",
        RegisterRequestDto? request = null)
    {
        request ??= CreateRequest();

        var form = new MultipartFormDataContent();

        form.Add(new StringContent(request.Email), "email");
        form.Add(new StringContent(request.DisplayName), "displayName");
        form.Add(new StringContent(request.Password), "password");
        form.Add(new StringContent(request.ConfirmPassword), "confirmPassword");

        form.Add(
            new StringContent(request.WorkspaceName ?? ""),
            "workspaceName");

        var photo = new ByteArrayContent(image);

        photo.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(
                contentType);

        form.Add(photo, "photo", fileName);

        return form;
    }
}
