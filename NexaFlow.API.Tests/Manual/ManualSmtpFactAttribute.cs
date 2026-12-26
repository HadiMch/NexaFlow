using Xunit;

namespace NexaFlow.API.Tests.Manual;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ManualSmtpFactAttribute : FactAttribute
{
    public ManualSmtpFactAttribute(string activationVariable)
    {
        if (Environment.GetEnvironmentVariable(activationVariable) != "1")
        {
            Skip = $"Manual SMTP verification requires {activationVariable}=1.";
        }
    }
}