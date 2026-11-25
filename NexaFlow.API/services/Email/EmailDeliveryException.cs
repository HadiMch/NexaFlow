namespace NexaFlow.API.Services.Email;

public sealed class EmailDeliveryException : Exception
{
    public EmailDeliveryException()
        : base("Unable to deliver the email message.")
    {
    }
}