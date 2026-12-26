using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountProfilePhotoStorage(
    IOptions<AccountProfilePhotoOptions> options)
    : IAccountProfilePhotoStorage
{
    private readonly string _storagePath =
        Path.GetFullPath(options.Value.StoragePath);

    public async Task SaveAsync(
        Guid photoId,
        ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken = default)
    {
        ValidatePhotoId(photoId);

        if (content.IsEmpty)
            throw new ArgumentException("Photo content cannot be empty.");

        Directory.CreateDirectory(_storagePath);
        RestrictDirectoryPermissions();

        var destination = GetPhotoPath(photoId);
        var temporary = Path.Combine(
            _storagePath,
            $"{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                temporary,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            RestrictFilePermissions(temporary);

            cancellationToken.ThrowIfCancellationRequested();

            File.Move(temporary, destination, overwrite: false);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public ValueTask<Stream?> OpenReadAsync(
        Guid photoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidatePhotoId(photoId);

        var path = GetPhotoPath(photoId);

        try
        {
            Stream stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            return ValueTask.FromResult<Stream?>(stream);
        }
        catch (FileNotFoundException)
        {
            return ValueTask.FromResult<Stream?>(null);
        }
        catch (DirectoryNotFoundException)
        {
            return ValueTask.FromResult<Stream?>(null);
        }
    }

    public Task DeleteAsync(
        Guid photoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidatePhotoId(photoId);

        var path = GetPhotoPath(photoId);

        if (File.Exists(path))
            File.Delete(path);

        return Task.CompletedTask;
    }

    private string GetPhotoPath(Guid photoId) =>
        Path.Combine(_storagePath, $"{photoId:N}.jpg");

    private static void ValidatePhotoId(Guid photoId)
    {
        if (photoId == Guid.Empty)
            throw new ArgumentException("Invalid photo identifier.");
    }

    private void RestrictDirectoryPermissions()
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                _storagePath,
                UnixFileMode.UserRead |
                UnixFileMode.UserWrite |
                UnixFileMode.UserExecute);
        }
    }

    private static void RestrictFilePermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                path,
                UnixFileMode.UserRead |
                UnixFileMode.UserWrite);
        }
    }
}
