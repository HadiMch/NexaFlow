using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using SkiaSharp;

namespace NexaFlow.API.Services.Account;

public sealed class AccountProfilePhotoImageProcessor(
    IOptions<AccountProfilePhotoOptions> options)
{
    private readonly AccountProfilePhotoOptions _options = options.Value;

    public byte[] Process(Stream source, long uploadedLength)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (uploadedLength <= 0 ||
            uploadedLength > _options.MaxUploadBytes)
        {
            throw new InvalidProfilePhotoException(
                "The image must be smaller than the maximum upload size.");
        }

        try
        {
            using var codec = SKCodec.Create(source);

            if (codec is null)
            {
                throw new InvalidProfilePhotoException(
                    "The uploaded file is not a supported image.");
            }

            if (codec.EncodedFormat is not (
                SKEncodedImageFormat.Jpeg or
                SKEncodedImageFormat.Png or
                SKEncodedImageFormat.Webp))
            {
                throw new InvalidProfilePhotoException(
                    "Only JPEG, PNG and WebP images are supported.");
            }

            var info = codec.Info;

            if (info.Width < _options.MinDimension ||
                info.Height < _options.MinDimension ||
                info.Width > _options.MaxDimension ||
                info.Height > _options.MaxDimension ||
                (long)info.Width * info.Height > _options.MaxPixels)
            {
                throw new InvalidProfilePhotoException(
                    "The image dimensions exceed the permitted limits.");
            }

            if (codec.FrameCount > 1)
            {
                throw new InvalidProfilePhotoException(
                    "Animated profile photos are not supported.");
            }

            var decodeInfo = new SKImageInfo(
                info.Width,
                info.Height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using var decoded = new SKBitmap(decodeInfo);

            var decodeResult = codec.GetPixels(
                decodeInfo,
                decoded.GetPixels());

            if (decodeResult != SKCodecResult.Success)
            {
                throw new InvalidProfilePhotoException(
                    "The uploaded image could not be decoded completely.");
            }

            using var oriented = ApplyOrientation(
                decoded,
                codec.EncodedOrigin);

            var side = Math.Min(oriented.Width, oriented.Height);

            var left = (oriented.Width - side) / 2;
            var top = (oriented.Height - side) / 2;

            var sourceRect = new SKRect(
                left,
                top,
                left + side,
                top + side);

            var outputInfo = new SKImageInfo(
                _options.OutputSize,
                _options.OutputSize,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using var surface = SKSurface.Create(outputInfo);

            if (surface is null)
            {
                throw new InvalidProfilePhotoException(
                    "Unable to process the uploaded image.");
            }

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            var sampling = new SKSamplingOptions(
                SKFilterMode.Linear,
                SKMipmapMode.None);

            var destinationRect = new SKRect(
                0,
                0,
                _options.OutputSize,
                _options.OutputSize);

            canvas.DrawBitmap(oriented, sourceRect, destinationRect, sampling);

            using var image = surface.Snapshot();
            using var encoded = image.Encode(
                SKEncodedImageFormat.Jpeg,
                _options.JpegQuality);

            if (encoded is null || encoded.Size == 0)
            {
                throw new InvalidProfilePhotoException(
                    "Unable to encode the processed profile photo.");
            }

            return encoded.ToArray();
        }
        catch (InvalidProfilePhotoException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is not OutOfMemoryException)
        {
            throw new InvalidProfilePhotoException(
                "The uploaded file is not a valid supported image.",
                exception);
        }
    }

    private static SKBitmap ApplyOrientation(
        SKBitmap source,
        SKEncodedOrigin origin)
    {
        var swapDimensions = origin is
            SKEncodedOrigin.LeftTop or
            SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or
            SKEncodedOrigin.LeftBottom;

        var result = new SKBitmap(
            swapDimensions ? source.Height : source.Width,
            swapDimensions ? source.Width : source.Height,
            SKColorType.Rgba8888,
            SKAlphaType.Premul);

        using var canvas = new SKCanvas(result);

        var width = source.Width;
        var height = source.Height;

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Translate(width, 0);
                canvas.Scale(-1, 1);
                break;

            case SKEncodedOrigin.BottomRight:
                canvas.Translate(width, height);
                canvas.RotateDegrees(180);
                break;

            case SKEncodedOrigin.BottomLeft:
                canvas.Translate(0, height);
                canvas.Scale(1, -1);
                break;

            case SKEncodedOrigin.LeftTop:
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;

            case SKEncodedOrigin.RightTop:
                canvas.Translate(height, 0);
                canvas.RotateDegrees(90);
                break;

            case SKEncodedOrigin.RightBottom:
                canvas.Translate(height, width);
                canvas.RotateDegrees(90);
                canvas.Scale(-1, 1);
                break;

            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, width);
                canvas.RotateDegrees(-90);
                break;
        }

        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None));
        canvas.Flush();

        return result;
    }
}
