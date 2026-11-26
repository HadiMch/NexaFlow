namespace NexaFlow.API.Services.Account;

public enum AccountSecurityNotificationProcessingResult
{
    NoNotification = 0,
    Delivered = 1,
    DeliveryFailed = 2,
    InvalidMessage = 3,
    LeaseLost = 4
}
