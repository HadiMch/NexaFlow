namespace NexaFlow.API.Services.Account;

public enum PasswordResetProcessingResult
{
    EmailSent = 1,
    IneligibleAccount = 2,
    Throttled = 3,
    ExpiredSubmission = 4,
    DeliveryFailed = 5,
    AccountChanged = 6
}
