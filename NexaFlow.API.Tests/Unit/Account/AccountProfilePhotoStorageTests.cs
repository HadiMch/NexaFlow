using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountProfilePhotoStorageTests
{
    [Fact]
    public async Task SaveAndRead_ThenDelete_CompletesLifecycle()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowProfilePhotoTests",
            Guid.NewGuid().ToString("N"));

        try
        {
            var storage = new AccountProfilePhotoStorage(
                Microsoft.Extensions.Options.Options.Create(new AccountProfilePhotoOptions
                {
                    StoragePath = directory
                }));

            var photoId = Guid.NewGuid();
            var expected = new byte[] { 10, 20, 30, 40, 50 };

            await storage.SaveAsync(photoId, expected);

            await using (var opened =
                await storage.OpenReadAsync(photoId))
            {
                Assert.NotNull(opened);

                using var actual = new MemoryStream();
                await opened.CopyToAsync(actual);

                Assert.Equal(expected, actual.ToArray());
            }

            await storage.DeleteAsync(photoId);

            Assert.Null(await storage.OpenReadAsync(photoId));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Save_EmptyContent_IsRejected()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowProfilePhotoTests",
            Guid.NewGuid().ToString("N"));

        var storage = new AccountProfilePhotoStorage(
            Microsoft.Extensions.Options.Options.Create(new AccountProfilePhotoOptions
            {
                StoragePath = directory
            }));

        await Assert.ThrowsAsync<ArgumentException>(
            () => storage.SaveAsync(
                Guid.NewGuid(),
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task OpenRead_EmptyIdentifier_IsRejected()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowProfilePhotoTests",
            Guid.NewGuid().ToString("N"));

        var storage = new AccountProfilePhotoStorage(
            Microsoft.Extensions.Options.Options.Create(new AccountProfilePhotoOptions
            {
                StoragePath = directory
            }));

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await storage.OpenReadAsync(Guid.Empty));
    }

    [Fact]
    public async Task OpenPhoto_RemainsReadableDuringDeletion()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowPhotoTests",
            Guid.NewGuid().ToString("N"));

        try
        {
            var options =
                Microsoft.Extensions.Options.Options.Create(
                    new NexaFlow.API.Options.AccountProfilePhotoOptions
                    {
                        StoragePath = directory
                    });

            var storage = new
                NexaFlow.API.Services.Account.AccountProfilePhotoStorage(
                    options);

            var photoId = Guid.NewGuid();
            byte[] expected = [10, 20, 30, 40, 50];

            await storage.SaveAsync(photoId, expected);

            await using var stream =
                await storage.OpenReadAsync(photoId);

            Assert.NotNull(stream);

            await storage.DeleteAsync(photoId);

            using var output = new MemoryStream();

            await stream.CopyToAsync(output);

            Assert.Equal(expected, output.ToArray());

            Assert.Null(await storage.OpenReadAsync(photoId));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
