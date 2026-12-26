using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace NexaFlow.API.Services.DataProtection;

public sealed class DataProtectionCertificateSet(
    IReadOnlyList<X509Certificate2> certificates) : IDisposable
{
    public X509Certificate2 Active => certificates[0];

    public IReadOnlyList<X509Certificate2> All => certificates;

    public void Dispose()
    {
        foreach (var certificate in certificates)
            certificate.Dispose();
    }

    internal static X509Certificate2 Load(
        string path,
        string password,
        bool active)
    {
        X509Certificate2 certificate;

        try
        {
            certificate = X509CertificateLoader.LoadPkcs12FromFile(
                path,
                password,
                X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (CryptographicException exception)
        {
            throw new InvalidOperationException(
                "The Data Protection certificate could not be loaded. Verify the certificate file and password.",
                exception);
        }

        try
        {
            using var privateKey = certificate.GetRSAPrivateKey();
            var now = DateTime.UtcNow;

            if (!certificate.HasPrivateKey ||
                privateKey is null ||
                privateKey.KeySize < 2048 ||
                (active &&
                    (certificate.NotBefore.ToUniversalTime() > now ||
                     certificate.NotAfter.ToUniversalTime() <= now)))
            {
                throw new InvalidOperationException(
                    "The Data Protection certificate is unsuitable.");
            }

            return certificate;
        }
        catch
        {
            certificate.Dispose();
            throw;
        }
    }
}