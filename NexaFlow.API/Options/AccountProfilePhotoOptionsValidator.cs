using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Options;

public sealed class AccountProfilePhotoOptionsValidator(
    IWebHostEnvironment environment)
    : IValidateOptions<AccountProfilePhotoOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountProfilePhotoOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.StoragePath) ||
            !Path.IsPathRooted(options.StoragePath))
        {
            failures.Add("Profile photo storage path must be absolute.");
        }
        else
        {
            try
            {
                var path = Path.GetFullPath(options.StoragePath);

                if (IsInside(path, environment.ContentRootPath) ||
                    (environment.WebRootPath is not null &&
                     IsInside(path, environment.WebRootPath)))
                {
                    failures.Add(
                        "Profile photo storage must be outside the application and web roots.");
                }
            }
            catch (Exception exception) when (
                exception is ArgumentException or
                NotSupportedException or
                PathTooLongException)
            {
                failures.Add("Profile photo storage path is invalid.");
            }
        }

        if (options.MaxUploadBytes is < 1024 or > 10 * 1024 * 1024)
            failures.Add("Maximum upload size must be between 1 KB and 10 MB.");

        if (options.MinDimension < 1 ||
            options.MaxDimension < options.MinDimension ||
            options.MaxDimension > 8192)
            failures.Add("Image dimension limits are invalid.");

        if (options.MaxPixels < 1 ||
            options.MaxPixels > 40_000_000)
            failures.Add("Maximum image pixel count is invalid.");

        if (options.OutputSize is < 64 or > 1024)
            failures.Add("Output image size must be between 64 and 1024 pixels.");

        if (options.JpegQuality is < 60 or > 95)
            failures.Add("JPEG quality must be between 60 and 95.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsInside(string path, string root)
    {
        var fullPath = Path.GetFullPath(path)
            .TrimEnd(Path.DirectorySeparatorChar,
                     Path.AltDirectorySeparatorChar);

        var fullRoot = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar,
                     Path.AltDirectorySeparatorChar);

        var relative = Path.GetRelativePath(fullRoot, fullPath);

        return relative == "." ||
               (!Path.IsPathRooted(relative) &&
                relative != ".." &&
                !relative.StartsWith(
                    ".." + Path.DirectorySeparatorChar,
                    StringComparison.Ordinal) &&
                !relative.StartsWith(
                    ".." + Path.AltDirectorySeparatorChar,
                    StringComparison.Ordinal));
    }
}
