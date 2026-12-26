using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using SkiaSharp;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountProfilePhotoImageProcessorTests
{
    private static AccountProfilePhotoImageProcessor CreateProcessor() =>
        new(Microsoft.Extensions.Options.Options.Create(new AccountProfilePhotoOptions()));

    [Fact]
    public void Process_ValidPng_ReturnsNormalizedJpeg()
    {
        var bytes = CreatePng(256, 192);
        using var input = new MemoryStream(bytes);

        var result = CreateProcessor().Process(input, bytes.Length);

        using var output = new MemoryStream(result);
        using var codec = SKCodec.Create(output);

        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        Assert.Equal(512, codec.Info.Width);
        Assert.Equal(512, codec.Info.Height);
    }

    [Fact]
    public void Process_InvalidImage_Throws()
    {
        using var input = new MemoryStream(
            "not an image"u8.ToArray());

        Assert.Throws<InvalidProfilePhotoException>(
            () => CreateProcessor().Process(input, input.Length));
    }

    [Fact]
    public void Process_ExcessiveUploadLength_RejectsBeforeDecoding()
    {
        using var input = new MemoryStream(new byte[] { 1 });

        Assert.Throws<InvalidProfilePhotoException>(
            () => CreateProcessor().Process(
                input,
                5 * 1024 * 1024 + 1));
    }

    [Fact]
    public void Process_ImageBelowMinimumDimensions_Throws()
    {
        var bytes = CreatePng(32, 32);
        using var input = new MemoryStream(bytes);

        Assert.Throws<InvalidProfilePhotoException>(
            () => CreateProcessor().Process(input, bytes.Length));
    }


    private static byte[] CreatePng(int width, int height)
    {
        using var bitmap = new SKBitmap(
            new SKImageInfo(width, height));

        bitmap.Erase(SKColors.CornflowerBlue);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(
            SKEncodedImageFormat.Png,
            100);

        return data.ToArray();
    }

    [Theory]
    [InlineData(SkiaSharp.SKEncodedOrigin.TopLeft, 0, 1, 2, 3, 4, 5)]
    [InlineData(SkiaSharp.SKEncodedOrigin.TopRight, 2, 1, 0, 5, 4, 3)]
    [InlineData(SkiaSharp.SKEncodedOrigin.BottomRight, 5, 4, 3, 2, 1, 0)]
    [InlineData(SkiaSharp.SKEncodedOrigin.BottomLeft, 3, 4, 5, 0, 1, 2)]
    [InlineData(SkiaSharp.SKEncodedOrigin.LeftTop, 0, 3, 1, 4, 2, 5)]
    [InlineData(SkiaSharp.SKEncodedOrigin.RightTop, 3, 0, 4, 1, 5, 2)]
    [InlineData(SkiaSharp.SKEncodedOrigin.RightBottom, 5, 2, 4, 1, 3, 0)]
    [InlineData(SkiaSharp.SKEncodedOrigin.LeftBottom, 2, 5, 1, 4, 0, 3)]
    public void Orientation_TransformsPixelsCorrectly(
        SkiaSharp.SKEncodedOrigin origin,
        int p0, int p1, int p2,
        int p3, int p4, int p5)
    {
        using var source = new SkiaSharp.SKBitmap(3, 2);

        SkiaSharp.SKColor[] colors =
        [
            SkiaSharp.SKColors.Red,
            SkiaSharp.SKColors.Green,
            SkiaSharp.SKColors.Blue,
            SkiaSharp.SKColors.Yellow,
            SkiaSharp.SKColors.Magenta,
            SkiaSharp.SKColors.Cyan
        ];

        for (var i = 0; i < colors.Length; i++)
            source.SetPixel(i % 3, i / 3, colors[i]);

        var method = typeof(
            NexaFlow.API.Services.Account.AccountProfilePhotoImageProcessor)
            .GetMethod(
                "ApplyOrientation",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static);

        Assert.NotNull(method);

        using var output = Assert.IsType<SkiaSharp.SKBitmap>(
            method.Invoke(null, [source, origin]));

        int[] expected = [p0, p1, p2, p3, p4, p5];

        var swapsDimensions = (int)origin >= 5;

        Assert.Equal(swapsDimensions ? 2 : 3, output.Width);
        Assert.Equal(swapsDimensions ? 3 : 2, output.Height);

        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(
                colors[expected[i]],
                output.GetPixel(i % output.Width, i / output.Width));
        }
    }
}
