using System.Security.Cryptography;
using System.Text;

namespace SentinelCore.ReadTests;

// Primitive experiment only: no production trust root, format or updater.
internal static class IntelligenceSignatureLabTests
{
    private static bool Verify(RSA trustedPublicKey, byte[] metadata, byte[] signature)
    {
        if (metadata.Length is < 1 or > 1024 || signature.Length != 256 || trustedPublicKey.KeySize != 2048)
            return false;
        try
        {
            return trustedPublicKey.VerifyData(metadata, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }
        catch (CryptographicException) { return false; }
    }

    public static void Run()
    {
        using var signer = RSA.Create(2048);
        using var other = RSA.Create(2048);
        using var trusted = RSA.Create();
        trusted.ImportSubjectPublicKeyInfo(signer.ExportSubjectPublicKeyInfo(), out _);
        byte[] payload = Encoding.UTF8.GetBytes("inert-example");
        string digest = Convert.ToHexString(SHA256.HashData(payload));
        byte[] metadata = Encoding.UTF8.GetBytes("fixture-only|2|" + digest);
        byte[] Sign(RSA key, byte[] data) => key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        byte[] signature = Sign(signer, metadata);
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/08 {name}");
        }
        Check(Verify(trusted, metadata, signature), "trusted fixture signature");
        Check(!Verify(trusted, metadata, Sign(other, metadata)), "untrusted signer rejected");
        byte[] changed = (byte[])metadata.Clone(); changed[0] ^= 1;
        Check(!Verify(trusted, changed, signature), "metadata alteration rejected");
        byte[] damaged = (byte[])signature.Clone(); damaged[0] ^= 1;
        Check(!Verify(trusted, metadata, damaged), "signature alteration rejected");
        Check(!Verify(trusted, metadata, []) && !Verify(trusted, metadata, signature[..255]), "missing and truncated signature rejected");
        Check(!Verify(trusted, [], signature) && !Verify(trusted, new byte[1025], signature), "metadata bounds enforced");
        byte[] alternate = Encoding.UTF8.GetBytes("fixture-only|1|" + digest);
        Check(!Verify(trusted, alternate, signature), "signature cannot be reused for another version");
        Check(!Verify(trusted, metadata, signer.SignData(metadata, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)), "unexpected signature padding rejected");
        Console.WriteLine("PROT-03B signature primitive lab: 8 tests passed.");
    }
}
