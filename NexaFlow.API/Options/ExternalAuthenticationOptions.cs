namespace NexaFlow.API.Options;

public sealed class ExternalAuthenticationOptions
{
    public const string SectionName = "ExternalAuthentication";

    public ExternalAuthenticationProviderOptions Google { get; set; } =
        new();

    public ExternalAuthenticationProviderOptions Microsoft { get; set; } =
        new();
}
