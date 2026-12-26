using System.Text;

namespace NexaFlow.API.Services.Workspaces;

public static class WorkspaceNameNormalizer
{
    public static string Normalize(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name
            .Trim()
            .Normalize(NormalizationForm.FormKC)
            .ToUpperInvariant();
    }
}