namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionCookieBudgetException()
    : Exception(
        "The browser authentication session limit has been reached.")
{
}
