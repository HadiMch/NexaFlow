namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationPhotoRequestTests
{
    [Fact]
    public async Task MultipartRequest_PreservesRegistrationFields()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var request = test.CreateRequest();

        request.WorkspaceName = "";

        using var form = test.CreatePhotoRequest(
            new byte[] { 1, 2, 3 },
            request: request);

        var fields = form.ToDictionary(
            item => item.Headers.ContentDisposition!
                .Name!.Trim('"'));

        Assert.Equal(6, fields.Count);

        Assert.Equal(
            request.Email,
            await fields["email"].ReadAsStringAsync());

        Assert.Equal(
            request.DisplayName,
            await fields["displayName"].ReadAsStringAsync());

        Assert.Equal(
            request.Password,
            await fields["password"].ReadAsStringAsync());

        Assert.Equal(
            request.ConfirmPassword,
            await fields["confirmPassword"].ReadAsStringAsync());

        Assert.Equal(
            "",
            await fields["workspaceName"].ReadAsStringAsync());

        Assert.Equal(
            new byte[] { 1, 2, 3 },
            await fields["photo"].ReadAsByteArrayAsync());

        Assert.Equal(
            "image/jpeg",
            fields["photo"].Headers.ContentType!.MediaType);
    }
}
