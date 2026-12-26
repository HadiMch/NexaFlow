using System.Security.Cryptography.X509Certificates;

namespace NexaFlow.API.Services.Account;

internal static class AccountRegistrationCertificateLoader
{
    public static X509Certificate2 Load(
        string path,
        string password,
        bool active)
    {
        var certificate =
            X509CertificateLoader.LoadPkcs12FromFile(
                path,
                password,
                X509KeyStorageFlags.EphemeralKeySet);

        try
        {
            using var privateKey =
                certificate.GetRSAPrivateKey();

            var now = DateTime.UtcNow;

            if (!certificate.HasPrivateKey ||
                privateKey is null ||
                privateKey.KeySize < 2048 ||
                (active &&
                    (certificate.NotBefore.ToUniversalTime() > now ||
                     certificate.NotAfter.ToUniversalTime() <= now)))
            {
                throw new InvalidOperationException(
                    "The registration key certificate is unsuitable.");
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
