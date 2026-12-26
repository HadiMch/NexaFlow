using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Options;

public sealed class AccountProfilePhotoOptions
{
    public const string SectionName = "AccountProfilePhoto";

    public string StoragePath { get; set; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NexaFlow",
            "ProfilePhotos");

    public long MaxUploadBytes { get; set; } = 5 * 1024 * 1024;

    public int MinDimension { get; set; } = 64;

    public int MaxDimension { get; set; } = 4096;

    public long MaxPixels { get; set; } = 16_777_216;

    public int OutputSize { get; set; } = 512;

    public int JpegQuality { get; set; } = 88;
}
