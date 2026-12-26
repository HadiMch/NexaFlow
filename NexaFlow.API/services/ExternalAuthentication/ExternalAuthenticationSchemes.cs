namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationSchemes
{
    public const string TemporaryCookie =
        "NexaFlow.ExternalAuthentication";

    public const string Google =
        "NexaFlow.External.Google";

    public const string Microsoft =
        "NexaFlow.External.Microsoft";

    public static string? ResolveProviderScheme(string? provider)
    {
        return provider switch
        {
            ExternalAuthenticationProviders.Google => Google,
            ExternalAuthenticationProviders.Microsoft => Microsoft,
            _ => null
        };
    }
}
