namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountRegistrationHttpRequestBodies
{
    internal static string Endpoint(string operation)
    {
        return operation switch
        {
            "register" =>
                AccountRegistrationHttpTestHelper.RegisterEndpoint,

            "confirm" =>
                AccountRegistrationHttpTestHelper.ConfirmEndpoint,

            "resend" =>
                AccountRegistrationHttpTestHelper.ResendEndpoint,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }

    internal static object Create(
        AccountRegistrationHttpTestHelper test,
        string operation)
    {
        return operation switch
        {
            "register" => test.CreateRequest(),

            "confirm" => new
            {
                RequestId = Guid.NewGuid(),
                Token = "synthetic-verification-token",
                Password =
                    AccountRegistrationHttpTestHelper.Password
            },

            "resend" => new
            {
                Email = test.Email
            },

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}
