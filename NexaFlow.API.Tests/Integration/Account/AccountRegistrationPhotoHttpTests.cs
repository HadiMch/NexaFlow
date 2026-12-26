using System.Net;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationPhotoHttpTests
{
    [Fact]
    public async Task ValidMultipartRegistration_PersistsPhoto()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var csrf = await test.Fixture.GetCsrfAsync();

        using var response = await SubmitAsync(
            test, CreateImage(), csrf);

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);

        var user = await test.Fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);
        Assert.NotNull(user.ProfilePhotoId);
        Assert.NotNull(user.ProfilePhotoUpdatedAt);

        var path = Path.Combine(
            test.Fixture.ProfilePhotoStoragePath,
            $"{user.ProfilePhotoId.Value:N}.jpg");

        Assert.True(File.Exists(path));

        using var bitmap = SKBitmap.Decode(path);

        Assert.NotNull(bitmap);
        Assert.Equal(512, bitmap.Width);
        Assert.Equal(512, bitmap.Height);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-csrf-token")]
    public async Task InvalidCsrf_DoesNotCreateAccountOrPhoto(
        string? csrf)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        await test.Fixture.GetCsrfAsync();

        using var response = await SubmitAsync(
            test, CreateImage(), csrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        await AssertNothingCreatedAsync(test);
    }

    [Fact]
    public async Task InvalidImage_IsRejected()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var csrf = await test.Fixture.GetCsrfAsync();

        using var response = await SubmitAsync(
            test, new byte[] { 1, 2, 3, 4 }, csrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        await AssertNothingCreatedAsync(test);
    }

    [Fact]
    public async Task DisabledRegistration_DoesNotStorePhoto()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper(
                enabled: false);

        var csrf = await test.Fixture.GetCsrfAsync();

        using var response = await SubmitAsync(
            test, CreateImage(), csrf);

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        await AssertNothingCreatedAsync(test);
    }

    [Fact]
    public async Task DuplicateRegistration_CannotReplacePhoto()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var csrf = await test.Fixture.GetCsrfAsync();

        using var first = await SubmitAsync(
            test, CreateImage(), csrf);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        var original = await test.Fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        using var second = await SubmitAsync(
            test, CreateImage(SKColors.Red), csrf);

        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);

        var current = await test.Fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.Equal(
            original.ProfilePhotoId,
            current.ProfilePhotoId);

        Assert.Equal(
            original.ProfilePhotoUpdatedAt,
            current.ProfilePhotoUpdatedAt);

        Assert.Single(Directory.GetFiles(
            test.Fixture.ProfilePhotoStoragePath, "*.jpg"));
    }

    private static async Task<HttpResponseMessage> SubmitAsync(
        AccountRegistrationHttpTestHelper test,
        byte[] image,
        string? csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            AccountRegistrationHttpTestHelper
                .RegisterWithPhotoEndpoint);

        request.Content = test.CreatePhotoRequest(image);

        if (csrf is not null)
            request.Headers.Add("X-CSRF-TOKEN", csrf);

        return await test.Fixture.Client.SendAsync(request);
    }

    private static async Task AssertNothingCreatedAsync(
        AccountRegistrationHttpTestHelper test)
    {
        Assert.False(await test.Fixture.Db.Users.AnyAsync(
            item => item.Email == test.Email));

        Assert.False(await test.Fixture.Db
            .PendingAccountRegistrations.AnyAsync(
                item => item.Email == test.Email));

        var directory = test.Fixture.ProfilePhotoStoragePath;

        if (Directory.Exists(directory))
            Assert.Empty(Directory.GetFiles(directory, "*.jpg"));
    }

    private static byte[] CreateImage(SKColor? color = null)
    {
        using var bitmap = new SKBitmap(640, 480);

        bitmap.Erase(color ?? SKColors.SteelBlue);

        using var image = SKImage.FromBitmap(bitmap);

        using var encoded = image.Encode(
            SKEncodedImageFormat.Jpeg, 90);

        return encoded.ToArray();
    }
}
