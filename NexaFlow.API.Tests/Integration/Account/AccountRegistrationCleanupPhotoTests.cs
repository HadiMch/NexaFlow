using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupPhotoTests
{
    [Fact]
    public async Task ExpiredRegistration_RemovesAssociatedPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var storage = new TrackingPhotoStorage();

        await SubmitAsync(test, storage);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        Assert.True(
            await test.CreateCleanup(
                    now, photoStorage: storage)
                .DeleteEligibleAccountAsync(user.Id));

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Id == user.Id));

        Assert.Equal(
            user.ProfilePhotoId,
            storage.DeletedId);

        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task UnexpiredRegistration_PreservesPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var storage = new TrackingPhotoStorage();

        await SubmitAsync(test, storage);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(
            await test.CreateCleanup(
                    user.CreatedAt,
                    photoStorage: storage)
                .DeleteEligibleAccountAsync(user.Id));

        Assert.Null(storage.DeletedId);
        Assert.Single(storage.Files);

        Assert.True(await test.Db.Users.AnyAsync(
            item => item.Id == user.Id));
    }

    [Fact]
    public async Task CommitFailure_PreservesPhoto()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var storage = new TrackingPhotoStorage();

        await SubmitAsync(test, storage);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var interceptor =
            new AccountRegistrationCommitFailureInterceptor();

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateCleanup(now, scope.Db, storage)
                .DeleteEligibleAccountAsync(user.Id));

        Assert.Null(storage.DeletedId);
        Assert.Single(storage.Files);

        Assert.True(await test.Db.Users.AnyAsync(
            item => item.Id == user.Id));
    }

    [Fact]
    public async Task PhotoDeletionFailure_DoesNotUndoAccountDeletion()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var storage = new TrackingPhotoStorage
        {
            FailDeletion = true
        };

        await SubmitAsync(test, storage);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        Assert.True(
            await test.CreateCleanup(
                    now, photoStorage: storage)
                .DeleteEligibleAccountAsync(user.Id));

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Id == user.Id));

        Assert.Single(storage.Files);
        Assert.Equal(user.ProfilePhotoId, storage.DeletedId);
    }

    private static async Task SubmitAsync(
        AccountRegistrationSubmissionTestHelper test,
        TrackingPhotoStorage storage)
    {
        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await test.CreateService().SubmitAsync(
                test.CreateRequest(),
                profilePhoto: new byte[] { 1, 2, 3 },
                photoStorage: storage));

        Assert.Single(storage.Files);
    }

    private sealed class TrackingPhotoStorage
        : IAccountProfilePhotoStorage
    {
        public Dictionary<Guid, byte[]> Files { get; } = new();

        public Guid? DeletedId { get; private set; }

        public bool FailDeletion { get; init; }

        public Task SaveAsync(
            Guid photoId,
            ReadOnlyMemory<byte> content,
            CancellationToken cancellationToken = default)
        {
            Files.Add(photoId, content.ToArray());
            return Task.CompletedTask;
        }

        public ValueTask<Stream?> OpenReadAsync(
            Guid photoId,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult<Stream?>(
                Files.TryGetValue(photoId, out var content)
                    ? new MemoryStream(content)
                    : null);
        }

        public Task DeleteAsync(
            Guid photoId,
            CancellationToken cancellationToken = default)
        {
            DeletedId = photoId;

            if (FailDeletion)
                throw new IOException("Simulated deletion failure.");

            Files.Remove(photoId);
            return Task.CompletedTask;
        }
    }
}
