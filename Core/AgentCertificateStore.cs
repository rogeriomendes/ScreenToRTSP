using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace ScreenToRTSP.Core
{
    public sealed class AgentCertificateStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ScreenToRTSP.AgentTlsCertificate.v1");
        private readonly string _path;

        public AgentCertificateStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("O caminho do certificado é obrigatório.", nameof(path));
            _path = path;
        }

        public X509Certificate2 GetOrCreate()
        {
            if (File.Exists(_path))
            {
                var protectedPfx = File.ReadAllBytes(_path);
                var pfx = ProtectedData.Unprotect(protectedPfx, Entropy, DataProtectionScope.CurrentUser);
                return new X509Certificate2(pfx, (string)null,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
            }

            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest(
                $"CN={Environment.MachineName}",
                rsa,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
            var eku = new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") };
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(eku, false));

            var san = new SubjectAlternativeNameBuilder();
            san.AddDnsName(Environment.MachineName);
            san.AddDnsName($"{Environment.MachineName}.local");
            request.CertificateExtensions.Add(san.Build());

            using var generated = request.CreateSelfSigned(
                DateTimeOffset.UtcNow.AddMinutes(-5),
                DateTimeOffset.UtcNow.AddYears(2));

            var exportedPfx = generated.Export(X509ContentType.Pfx);
            var protectedBytes = ProtectedData.Protect(exportedPfx, Entropy, DataProtectionScope.CurrentUser);
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var temporaryPath = _path + ".tmp";
            File.WriteAllBytes(temporaryPath, protectedBytes);
            if (File.Exists(_path)) File.Replace(temporaryPath, _path, null);
            else File.Move(temporaryPath, _path);

            return new X509Certificate2(exportedPfx, (string)null,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
        }
    }
}
