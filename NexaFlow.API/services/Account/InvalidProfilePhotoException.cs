namespace NexaFlow.API.Services.Account;

public sealed class InvalidProfilePhotoException : Exception
{
    public InvalidProfilePhotoException(string message)
        : base(message)
    {
    }

    public InvalidProfilePhotoException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
