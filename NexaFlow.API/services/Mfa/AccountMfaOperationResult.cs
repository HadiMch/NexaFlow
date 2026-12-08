namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaOperationResult<T>
    where T : class
{
    public AccountMfaOperationStatus Status { get; }

    public T? Value { get; }

    public int? RetryAfterSeconds { get; }

    private AccountMfaOperationResult(
        AccountMfaOperationStatus status,
        T? value,
        int? retryAfterSeconds = null)
    {
        Status = status;
        Value = value;
        RetryAfterSeconds = retryAfterSeconds;
    }

    public static AccountMfaOperationResult<T> Success(T value) =>
        new(AccountMfaOperationStatus.Success, value);

    public static AccountMfaOperationResult<T> Failure(
        AccountMfaOperationStatus status,
        int? retryAfterSeconds = null) =>
        new(status, null, retryAfterSeconds);

    public override string ToString() => Status.ToString();
}
