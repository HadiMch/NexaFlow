namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationProviders
{
    public const string Google = "Google";
    public const string Microsoft = "Microsoft";

    public static bool IsSupported(string? provider) =>
        provider is Google or Microsoft;
}
