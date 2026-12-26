using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using SkiaSharp;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationPhotoSubmissionTests
{
    [Fact]
    public async Task RegistrationWithPhoto_PersistsAccountAndPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowRegistrationPhotos",
            Guid.NewGuid().ToString("N"));

        try
        {
            var storage = CreateStorage(directory);
            var request = test.CreateRequest();

            request.WorkspaceName = "";

            var image = CreatePhoto();

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await test.CreateService().SubmitAsync(
                    request,
                    profilePhoto: image,
                    photoStorage: storage));

            var user = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Email == test.Email);

            Assert.False(user.EmailConfirmed);
            Assert.NotNull(user.ProfilePhotoId);
            Assert.NotNull(user.ProfilePhotoUpdatedAt);

            var registration = await test.Db
                .PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item => item.UserId == user.Id);

            await using var stream =
                await storage.OpenReadAsync(user.ProfilePhotoId.Value);

            Assert.NotNull(stream);

            using var output = new MemoryStream();
            await stream.CopyToAsync(output);

            Assert.Equal(image, output.ToArray());

            Assert.Single(Directory.GetFiles(directory, "*.jpg"));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task DuplicateRegistration_CannotReplaceExistingPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowRegistrationPhotos",
            Guid.NewGuid().ToString("N"));

        try
        {
            var storage = CreateStorage(directory);
            var request = test.CreateRequest();
            var service = test.CreateService();

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(
                    request,
                    profilePhoto: CreatePhoto(),
                    photoStorage: storage));

            var original = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Email == test.Email);

            Assert.NotNull(original.ProfilePhotoId);

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(
                    request,
                    profilePhoto: CreatePhoto(),
                    photoStorage: storage));

            var current = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Email == test.Email);

            Assert.Equal(
                original.ProfilePhotoId,
                current.ProfilePhotoId);

            Assert.Equal(
                original.ProfilePhotoUpdatedAt,
                current.ProfilePhotoUpdatedAt);

            Assert.Single(Directory.GetFiles(directory, "*.jpg"));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task InvalidRegistration_DoesNotStorePhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowRegistrationPhotos",
            Guid.NewGuid().ToString("N"));

        try
        {
            var storage = CreateStorage(directory);
            var request = test.CreateRequest();

            request.Email = "invalid-email";

            Assert.Equal(
                AccountRegistrationSubmissionStatus.InvalidRequest,
                await test.CreateService().SubmitAsync(
                    request,
                    profilePhoto: CreatePhoto(),
                    photoStorage: storage));

            Assert.False(await test.Db.Users.AnyAsync(
                item => item.Email == test.Email));

            if (Directory.Exists(directory))
                Assert.Empty(Directory.GetFiles(directory, "*.jpg"));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static AccountProfilePhotoStorage CreateStorage(
        string directory)
    {
        return new AccountProfilePhotoStorage(
            Microsoft.Extensions.Options.Options.Create(
                new AccountProfilePhotoOptions
                {
                    StoragePath = directory
                }));
    }

    private static byte[] CreatePhoto()
    {
        using var bitmap = new SKBitmap(512, 512);
        bitmap.Erase(SKColors.SteelBlue);

        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(
            SKEncodedImageFormat.Jpeg, 90);

        return encoded.ToArray();
    }

    [Fact]
    public async Task StorageFailure_RollsBackAccountAndPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var storage = new FailingPhotoStorage();

        await Assert.ThrowsAsync<IOException>(() =>
            test.CreateService().SubmitAsync(
                test.CreateRequest(),
                profilePhoto: CreatePhoto(),
                photoStorage: storage));

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Email == test.Email));

        Assert.NotNull(storage.WrittenId);
        Assert.Equal(storage.WrittenId, storage.DeletedId);
        Assert.Null(test.Db.Database.CurrentTransaction);
        Assert.False(test.Db.ChangeTracker.HasChanges());
    }

    private sealed class FailingPhotoStorage
        : IAccountProfilePhotoStorage
    {
        public Guid? WrittenId { get; private set; }

        public Guid? DeletedId { get; private set; }

        public Task SaveAsync(
            Guid photoId,
            ReadOnlyMemory<byte> image,
            CancellationToken ct = default)
        {
            WrittenId = photoId;

            throw new IOException(
                "Simulated profile photo storage failure.");
        }

        public ValueTask<Stream?> OpenReadAsync(
            Guid photoId,
            CancellationToken ct = default)
        {
            return ValueTask.FromResult<Stream?>(null);
        }

        public Task DeleteAsync(
            Guid photoId,
            CancellationToken ct = default)
        {
            DeletedId = photoId;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Confirmation_PreservesRegistrationPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowRegistrationPhotos",
            Guid.NewGuid().ToString("N"));



        try
        {
            var storage = CreateStorage(directory);
            var request = test.CreateRequest();

            var image = CreatePhoto();

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await test.CreateService().SubmitAsync(
                    request,
                    profilePhoto: image,
                    photoStorage: storage));

            var before = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Email == test.Email);

            Assert.NotNull(before.ProfilePhotoId);

            var registration = await test.Db
                .PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item => item.UserId == before.Id);

            var delivery = await test.Db
                .AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == registration.Id);

            Assert.True(test.Protector.TryUnprotect(
                registration.Id,
                delivery.ProtectedToken,
                out var token));

            var confirmation =
                new NexaFlow.API.DTOs.Auth.ConfirmRegistrationRequestDto
                {
                    RequestId = registration.Id,
                    Token = token,
                    Password = request.Password
                };

            await test.CreateConfirmation()
                .ConfirmAsync(confirmation);

            test.Db.ChangeTracker.Clear();

            var after = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Id == before.Id);

            Assert.True(after.EmailConfirmed);
            Assert.True(after.IsActive);

            Assert.Equal(
                before.ProfilePhotoId,
                after.ProfilePhotoId);

            Assert.Equal(
                before.ProfilePhotoUpdatedAt,
                after.ProfilePhotoUpdatedAt);

            await using var stream =
                await storage.OpenReadAsync(
                    after.ProfilePhotoId!.Value);

            Assert.NotNull(stream);

            using var output = new MemoryStream();
            await stream.CopyToAsync(output);

            Assert.Equal(image, output.ToArray());

            var membership = await test.Db.WorkspaceMemberships
                .AsNoTracking()
                .SingleAsync(item => item.UserId == after.Id);

            Assert.Single(
                Directory.GetFiles(directory, "*.jpg"));
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            var ids = await test.Db.Users
                .Where(item => item.Email == test.Email)
                .Select(item => item.Id)
                .ToListAsync();

            foreach (var userId in ids)
            {
                var workspaceIds = await test.Db
                    .WorkspaceMemberships
                    .Where(item => item.UserId == userId)
                    .Select(item => item.WorkspaceId)
                    .ToListAsync();

                await test.Db.WorkspaceMemberships
                    .Where(item => item.UserId == userId)
                    .ExecuteDeleteAsync();

                foreach (var workspaceId in workspaceIds)
                {
                    await test.Db.Workspaces
                        .Where(item =>
                            item.Id == workspaceId &&
                            !test.Db.WorkspaceMemberships.Any(
                                member =>
                                    member.WorkspaceId == item.Id))
                        .ExecuteDeleteAsync();
                }

                await test.Db.AccountSecurityNotifications
                    .Where(item => item.UserId == userId)
                    .ExecuteDeleteAsync();
            }

            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
