using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationKeyProvider
    : IDisposable
{
    private readonly IDisposable? owner;
    private readonly X509Certificate2[] certificates;
    private int disposed;

    public IDataProtectionProvider Provider { get; }

    public WorkspaceInvitationKeyProvider(
        IDataProtectionProvider provider,
        params X509Certificate2[] certificates)
        : this(provider, null, certificates)
    {
    }

    internal WorkspaceInvitationKeyProvider(
        IDataProtectionProvider provider,
        IDisposable? owner,
        X509Certificate2[] certificates)
    {
        Provider = provider;
        this.owner = owner;
        this.certificates = certificates;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        try
        {
            if (owner is not null)
            {
                owner.Dispose();
            }
            else if (Provider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        finally
        {
            foreach (var certificate in certificates)
            {
                certificate.Dispose();
            }
        }
    }
}
