using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using SkiaSharp;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountProfilePhotoHttpTests
{
    private const string Endpoint = "/api/account/profile/photo";

    [Fact]
    public async Task AuthenticatedUser_CanUploadRetrieveReplaceAndRemovePhoto()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("profile-photo-lifecycle");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(loginCsrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var firstImage = CreatePng(320, 240, SKColors.CornflowerBlue);
        var uploadCsrf = await fixture.GetCsrfAsync();

        using var upload = await UploadAsync(
            fixture, uploadCsrf, firstImage);

        var uploadError = await upload.Content.ReadAsStringAsync();
        Assert.True(
            upload.StatusCode == HttpStatusCode.OK,
            $"Upload failed: {(int)upload.StatusCode} {uploadError}");

        var uploadedProfile = await upload.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(uploadedProfile);
        Assert.True(uploadedProfile.HasProfilePhoto);
        Assert.NotNull(uploadedProfile.ProfilePhotoUpdatedAt);

        var storedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.NotNull(storedUser.ProfilePhotoId);

        var firstPhotoId = storedUser.ProfilePhotoId.Value;

        var storedFirstImage = await ReadStoredPhotoAsync(
            fixture, firstPhotoId);

        Assert.NotNull(storedFirstImage);

        using (var encoded = new MemoryStream(storedFirstImage))
        using (var codec = SKCodec.Create(encoded))
        {
            Assert.NotNull(codec);
            Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
            Assert.Equal(512, codec.Info.Width);
            Assert.Equal(512, codec.Info.Height);
        }

        using var retrieved = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, retrieved.StatusCode);
        Assert.Equal("image/jpeg",
            retrieved.Content.Headers.ContentType?.MediaType);
        Assert.True(retrieved.Headers.CacheControl?.NoStore == true);

        var retrievedBytes = await retrieved.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(retrievedBytes);

        var secondImage = CreatePng(400, 400, SKColors.DarkOrange);
        var replacementCsrf = await fixture.GetCsrfAsync();

        using var replacement = await UploadAsync(
            fixture, replacementCsrf, secondImage);

        Assert.Equal(HttpStatusCode.OK, replacement.StatusCode);

        var replacedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.NotNull(replacedUser.ProfilePhotoId);

        var secondPhotoId = replacedUser.ProfilePhotoId.Value;

        Assert.NotEqual(firstPhotoId, secondPhotoId);
        Assert.NotNull(await ReadStoredPhotoAsync(fixture, secondPhotoId));
        Assert.Null(await ReadStoredPhotoAsync(fixture, firstPhotoId));

        var deleteCsrf = await fixture.GetCsrfAsync();

        using var deleteRequest = new HttpRequestMessage(
            HttpMethod.Delete, Endpoint);

        deleteRequest.Headers.Add("X-CSRF-TOKEN", deleteCsrf);

        using var deleteResponse =
            await fixture.Client.SendAsync(deleteRequest);

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        var removedProfile = await deleteResponse.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(removedProfile);
        Assert.False(removedProfile.HasProfilePhoto);
        Assert.Null(removedProfile.ProfilePhotoUpdatedAt);

        var finalUser = await fixture.ReloadUserAsync(user.Id);

        Assert.Null(finalUser.ProfilePhotoId);
        Assert.Null(finalUser.ProfilePhotoUpdatedAt);
        Assert.Null(await ReadStoredPhotoAsync(fixture, secondPhotoId));

        using var missingPhoto = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.NotFound, missingPhoto.StatusCode);
    }

    [Fact]
    public async Task AnonymousUser_CannotAccessPhotoEndpoints()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var get = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);

        using var upload = await UploadAsync(
            fixture, null, CreatePng(128, 128, SKColors.Blue));

        Assert.Equal(HttpStatusCode.Unauthorized, upload.StatusCode);

        using var deleteRequest = new HttpRequestMessage(
            HttpMethod.Delete, Endpoint);

        using var delete = await fixture.Client.SendAsync(deleteRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task UploadAndRemoval_InvalidCsrf_AreRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("profile-photo-csrf");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(loginCsrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var image = CreatePng(128, 128, SKColors.Blue);

        using var missingToken = await UploadAsync(fixture, null, image);

        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);

        using var invalidToken = await UploadAsync(
            fixture, "invalid-csrf-token", image);

        Assert.Equal(HttpStatusCode.BadRequest, invalidToken.StatusCode);

        using var deleteRequest = new HttpRequestMessage(
            HttpMethod.Delete, Endpoint);

        deleteRequest.Headers.Add("X-CSRF-TOKEN", "invalid-csrf-token");

        using var delete = await fixture.Client.SendAsync(deleteRequest);

        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);

        var storedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.Null(storedUser.ProfilePhotoId);
    }

    [Fact]
    public async Task InvalidAndOversizedImages_AreRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("profile-photo-validation");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(loginCsrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        using var invalidImage = await UploadAsync(
            fixture,
            csrf,
            "not-an-image"u8.ToArray());

        var invalidImageError = await invalidImage.Content.ReadAsStringAsync();
        Assert.True(
            invalidImage.StatusCode == HttpStatusCode.BadRequest,
            $"Invalid image response: {(int)invalidImage.StatusCode} {invalidImageError}");

        var oversizedImage = new byte[5 * 1024 * 1024 + 1];

        using var oversized = await UploadAsync(
            fixture,
            csrf,
            oversizedImage);

        Assert.Equal(HttpStatusCode.BadRequest, oversized.StatusCode);

        var storedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.Null(storedUser.ProfilePhotoId);
        Assert.Null(storedUser.ProfilePhotoUpdatedAt);
    }

    [Fact]
    public async Task ConcurrentUploads_LeaveOnlyCurrentPhotoStored()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("profile-photo-concurrent");

        var loginCsrf = await fixture.GetCsrfAsync();
        using var login = await fixture.LoginAsync(loginCsrf, user.Email!);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        var first = CreatePng(256, 256, SKColors.Blue);
        var second = CreatePng(256, 256, SKColors.Orange);

        var responses = await Task.WhenAll(
            UploadAsync(fixture, csrf, first),
            UploadAsync(fixture, csrf, second));

        try
        {
            Assert.Contains(
                responses,
                response => response.StatusCode == HttpStatusCode.OK);

            Assert.All(
                responses,
                response => Assert.True(
                    response.StatusCode == HttpStatusCode.OK ||
                    response.StatusCode == HttpStatusCode.Conflict,
                    $"Unexpected concurrent upload status: {response.StatusCode}"));

            var finalUser = await fixture.ReloadUserAsync(user.Id);

            Assert.NotNull(finalUser.ProfilePhotoId);

            var files = Directory.GetFiles(
                fixture.ProfilePhotoStoragePath,
                "*.jpg",
                SearchOption.TopDirectoryOnly);

            Assert.Single(files);

            Assert.Equal(
                $"{finalUser.ProfilePhotoId.Value:N}.jpg",
                Path.GetFileName(files[0]));
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }
    [Fact]
    public async Task PhotoServices_AreRegisteredAndResolvable()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var services = scope.ServiceProvider;

        Assert.NotNull(
            services.GetRequiredService<AccountProfilePhotoService>());

        Assert.NotNull(
            services.GetRequiredService<AccountProfilePhotoImageProcessor>());

        Assert.NotNull(
            services.GetRequiredService<IAccountProfilePhotoStorage>());

        Assert.NotNull(
            services.GetRequiredService<TimeProvider>());

        Assert.NotNull(
            services.GetRequiredService<
                Microsoft.Extensions.Options.IOptions<
                    NexaFlow.API.Options.AccountProfilePhotoOptions>>());
    }
    private static async Task<HttpResponseMessage> UploadAsync(
        AuthenticationTestFixture fixture,
        string? csrfToken,
        byte[] image)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, Endpoint);

        using var multipart = new MultipartFormDataContent();

        var file = new ByteArrayContent(image);

        file.Headers.ContentType =
            new MediaTypeHeaderValue("image/png");

        multipart.Add(file, "photo", "profile.png");

        request.Content = multipart;

        if (csrfToken is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrfToken);
        }

        return await fixture.Client.SendAsync(request);
    }

    private static async Task<byte[]?> ReadStoredPhotoAsync(
        AuthenticationTestFixture fixture,
        Guid photoId)
    {
        using var scope = fixture.CreateIndependentScope();

        var storage = scope.ServiceProvider
            .GetRequiredService<IAccountProfilePhotoStorage>();

        var stream = await storage.OpenReadAsync(photoId);

        if (stream is null)
            return null;

        await using (stream)
        using (var output = new MemoryStream())
        {
            await stream.CopyToAsync(output);
            return output.ToArray();
        }
    }

    private static byte[] CreatePng(
        int width,
        int height,
        SKColor color)
    {
        using var bitmap = new SKBitmap(
            new SKImageInfo(width, height));

        bitmap.Erase(color);

        using var image = SKImage.FromBitmap(bitmap);

        using var data = image.Encode(
            SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
