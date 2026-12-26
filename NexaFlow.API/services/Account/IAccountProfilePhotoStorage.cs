namespace NexaFlow.API.Services.Account;

public interface IAccountProfilePhotoStorage
{
    Task SaveAsync(
        Guid photoId,
        ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken = default);

    ValueTask<Stream?> OpenReadAsync(
        Guid photoId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid photoId,
        CancellationToken cancellationToken = default);
}
