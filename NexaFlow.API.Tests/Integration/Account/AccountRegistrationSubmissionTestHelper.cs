using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationSubmissionTestHelper
    : IAsyncDisposable
{
    private readonly AccountRegistrationDeliveryClaimTestHelper queue =
        new();

    private readonly IServiceScope scope;

    public AppDbContext Db { get; }

    public UserManager<ApplicationUser> Users { get; }

    public AccountRegistrationOptions Settings { get; } =
        new() { Enabled = true };

    public AccountRegistrationDeliveryOptions DeliverySettings { get; } =
        new() { Enabled = true };

    public AccountRegistrationTokenService Tokens { get; } =
        new(new AccountVerificationTokenService());

    public AccountRegistrationTokenProtector Protector { get; }

    public string Email { get; } =
        $"registration-{Guid.NewGuid():N}@example.com";

    public AccountRegistrationSubmissionTestHelper()
    {
        scope = queue.Fixture.CreateIndependentScope();

        Db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Users = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        Protector = new AccountRegistrationTokenProtector(
            new EphemeralDataProtectionProvider(),
            Tokens);
    }

    public RegisterRequestDto CreateRequest()
    {
        return new RegisterRequestDto
        {
            Email = Email,
            DisplayName = "Registration Test User",
            Password = "Synthetic-registration-password-123!",
            ConfirmPassword = "Synthetic-registration-password-123!",
            WorkspaceName = "Initial workspace"
        };
    }

    public IServiceScope CreateIndependentScope()
    {
        return queue.Fixture.CreateIndependentScope();
    }

    public AccountRegistrationSubmissionService CreateService(
        IServiceScope? independentScope = null)
    {
        var db = independentScope is null
            ? Db
            : independentScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

        var users = independentScope is null
            ? Users
            : independentScope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

        return CreateService(db, users);
    }

    public AccountRegistrationSubmissionService CreateService(
        AppDbContext db,
        UserManager<ApplicationUser> users)
    {
        var clock = TimeProvider.System;

        var options =
            Microsoft.Extensions.Options.Options.Create(Settings);

        return new AccountRegistrationSubmissionService(
            db,
            users,
            new AccountRegistrationUserFactory(clock),
            new PendingAccountRegistrationFactory(
                Tokens, options, clock),
            Tokens,
            new AccountRegistrationDeliveryWriter(
                db, Tokens, Protector, clock),
            options,
            Microsoft.Extensions.Options.Options.Create(
                DeliverySettings),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AccountRegistrationSubmissionService>.Instance,
            new AlreadyRegisteredNotificationService(
                db,
                new AccountSecurityNotificationOutboxWriter(db, clock),
                clock));
    }


    public AccountRegistrationConfirmationService CreateConfirmation(
        AppDbContext? db = null,
        UserManager<ApplicationUser>? users = null,
        DateTime? now = null)
    {
        db ??= Db;
        users ??= Users;

        TimeProvider clock = now.HasValue
            ? new ResendFixedClock(new DateTimeOffset(now.Value))
            : TimeProvider.System;

        return new AccountRegistrationConfirmationService(
            db,
            new AccountRegistrationConfirmationValidator(
                users, Tokens, clock),
            new AccountRegistrationRequestConsumer(db, clock),
            new AccountRegistrationIdentityUpdater(db, users),
            new AccountRegistrationWorkspaceProvisioner(db, clock),
            new AccountRegistrationDeliveryCancellationService(
                db, clock),
            new AccountVerificationInvalidationService(db, clock),
            Tokens,
            Microsoft.Extensions.Options.Options.Create(Settings),
            Microsoft.Extensions.Options.Options.Create(
                DeliverySettings),
            clock);
    }


    public async Task<ConfirmRegistrationRequestDto>
        SubmitAndCreateConfirmationAsync()
    {
        var request = CreateRequest();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await CreateService().SubmitAsync(request));

        var registration = await Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Email == Email);

        var delivery = await Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.RegistrationId == registration.Id);

        Assert.True(Protector.TryUnprotect(
            registration.Id,
            delivery.ProtectedToken,
            out var token));

        return new ConfirmRegistrationRequestDto
        {
            RequestId = registration.Id,
            Token = token,
            Password = request.Password
        };
    }

    public AccountRegistrationResendService CreateResend(
        DateTime? now = null,
        AppDbContext? db = null,
        UserManager<ApplicationUser>? users = null)
    {
        db ??= Db;
        users ??= Users;

        TimeProvider clock = now.HasValue
            ? new ResendFixedClock(new DateTimeOffset(now.Value))
            : TimeProvider.System;

        var options =
            Microsoft.Extensions.Options.Options.Create(Settings);

        return new AccountRegistrationResendService(
            db,
            users,
            Tokens,
            new PendingAccountRegistrationFactory(
                Tokens, options, clock),
            new AccountRegistrationRequestReplacementService(
                db, clock),
            new AccountRegistrationDeliveryCancellationService(
                db, clock),
            new AccountRegistrationDeliveryWriter(
                db, Tokens, Protector, clock),
            options,
            Microsoft.Extensions.Options.Options.Create(
                DeliverySettings),
            clock);
    }

    private sealed class ResendFixedClock(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public AccountRegistrationCleanupService CreateCleanup(
        DateTime now,
        AppDbContext? db = null,
        IAccountProfilePhotoStorage? photoStorage = null)
    {
        return new AccountRegistrationCleanupService(
            db ?? Db,
            Microsoft.Extensions.Options.Options.Create(Settings),
            Microsoft.Extensions.Options.Options.Create(
                DeliverySettings),
            new ResendFixedClock(new DateTimeOffset(now)),
            photoStorage ?? scope.ServiceProvider
                .GetRequiredService<IAccountProfilePhotoStorage>(),
            Microsoft.Extensions.Logging.Abstractions
                .NullLogger<AccountRegistrationCleanupService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            Db.ChangeTracker.Clear();

            var normalizedEmail = Users.NormalizeEmail(Email);

            await Db.Users
                .Where(user =>
                    user.NormalizedEmail == normalizedEmail)
                .ExecuteDeleteAsync();
        }
        finally
        {
            scope.Dispose();

            await queue.DisposeAsync();
        }
    }
}
