using System.IO;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SentinelCore.Desktop;

// Windows file trust policy, not a malware verdict or a fresh revocation check.
internal sealed record FileSignerDetails(string Subject, string Issuer, string NotBeforeUtc, string NotAfterUtc, string CertificateSha256);
internal sealed record FileSignatureResult(string State, uint? Code, FileSignerDetails? Signer = null);
internal static class FileSignature
{
    internal static bool Supports(string path) =>
        Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
        Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase);

    internal static FileSignatureResult Classify(uint code) => new(code switch
    {
        0 => "aceita_politica_local",
        0x800B0100 => "nao_localizada",
        0x80096010 => "digest_invalido",
        0x800B0101 or 0x800B010C or 0x800B0111 => "rejeitada",
        _ => "indeterminada"
    }, code);

    internal static string Describe(FileSignatureResult? result)
    {
        if (result is null) return "Assinatura: não solicitada.";
        string status = result.State switch
        {
            "aceita_politica_local" => "Aceita pela política local do Windows",
            "nao_localizada" => "Assinatura não localizada pelo provedor",
            "digest_invalido" => "Digest da assinatura inválido",
            "rejeitada" => "Rejeitada pela política local do Windows",
            "limite_tamanho" => "Não avaliada: acima do limite de 16 MiB",
            "nao_aplicavel" => "Formato fora do escopo (.exe/.dll)",
            _ => "Confiança indeterminada"
        };
        string code = result.Code is uint value ? $" (0x{value:X8})" : "";
        string summary = $"Assinatura: {status}{code}. Sem verificação de revogação atual; catálogos não pesquisados explicitamente. Não é veredito de segurança.";
        if (result.State == "nao_aplicavel") return summary;
        if (result.Code != 0 || result.Signer is not FileSignerDetails signer)
            return summary + "\nDetalhes do signatário: indisponíveis.";
        return summary + $"\nSignatário (subject do certificado): {signer.Subject}\nEmissor declarado: {signer.Issuer}" +
            $"\nInício da validade declarada: {signer.NotBeforeUtc}\nFim da validade declarada: {signer.NotAfterUtc}" +
            $"\nSHA-256 do certificado: {signer.CertificateSha256}\nPrimeiro signatário exposto pelo provedor; sem validação independente da cadeia ou carimbo de tempo.";
    }

    // Provider is injected only for deterministic tests; never selected by the renderer.
    internal static FileSignatureResult? Evaluate(bool requested, string path, Func<uint> verify, CancellationToken token)
    {
        return EvaluateResult(requested, path, () => Classify(verify()), token);
    }

    internal static FileSignatureResult? EvaluateResult(bool requested, string path, Func<FileSignatureResult> verify, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!requested) return null;
        if (!Supports(path)) return new("nao_aplicavel", null);
        var result = verify();
        token.ThrowIfCancellationRequested();
        return result.Code == 0 ? result : result with { Signer = null };
    }

    // Certificate strings are untrusted display data, not verified organization names.
    internal static string DisplayName(string value)
    {
        const int limit = 256;
        string bounded = new string(value.Take(limit).Select(c =>
            char.IsControl(c) || char.IsSurrogate(c) || char.GetUnicodeCategory(c) is
                UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? ' ' : c).ToArray()).Trim();
        return bounded.Length == 0 ? "Não informado" : bounded + (value.Length > limit ? "…" : "");
    }

    internal static FileSignerDetails ReadCertificate(byte[] encoded)
    {
        if (encoded.Length == 0 || encoded.Length > MaxCertificateBytes) throw new InvalidDataException("Certificado fora do limite.");
        using var certificate = X509CertificateLoader.LoadCertificate(encoded);
        return new(DisplayName(certificate.Subject), DisplayName(certificate.Issuer),
            certificate.NotBefore.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture),
            certificate.NotAfter.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture),
            Convert.ToHexString(SHA256.HashData(certificate.RawData)));
    }

    private const int MaxCertificateBytes = 64 * 1024;
    // Only the documented leading fields are needed. All pointers are borrowed
    // from the provider and must be consumed before WTD_STATEACTION_CLOSE.
    [StructLayout(LayoutKind.Sequential)]
    private struct ProviderCertificatePrefix { public uint Size; public IntPtr Certificate; }
    [StructLayout(LayoutKind.Sequential)]
    private struct CertificateContextPrefix { public uint Encoding; public IntPtr Encoded; public uint Length; }

    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr provider, uint index, [MarshalAs(UnmanagedType.Bool)] bool counterSigner, uint counterIndex);
    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer, uint index);

    private static FileSignerDetails? TryReadSigner(IntPtr state)
    {
        if (state == IntPtr.Zero) return null;
        try
        {
            IntPtr provider = WTHelperProvDataFromStateData(state);
            if (provider == IntPtr.Zero) return null;
            IntPtr signer = WTHelperGetProvSignerFromChain(provider, 0, false, 0);
            if (signer == IntPtr.Zero) return null;
            IntPtr entry = WTHelperGetProvCertFromChain(signer, 0);
            if (entry == IntPtr.Zero || unchecked((uint)Marshal.ReadInt32(entry)) < (uint)Marshal.SizeOf<ProviderCertificatePrefix>()) return null;
            var cert = Marshal.PtrToStructure<ProviderCertificatePrefix>(entry);
            if (cert.Certificate == IntPtr.Zero) return null;
            var context = Marshal.PtrToStructure<CertificateContextPrefix>(cert.Certificate);
            if ((context.Encoding & 1) == 0 || context.Encoded == IntPtr.Zero || context.Length == 0 || context.Length > MaxCertificateBytes) return null;
            byte[] bytes = new byte[(int)context.Length];
            Marshal.Copy(context.Encoded, bytes, 0, bytes.Length);
            return ReadCertificate(bytes);
        }
        catch (Exception ex) when (ex is CryptographicException or InvalidDataException or ArgumentException or EntryPointNotFoundException or DllNotFoundException or PlatformNotSupportedException)
        { return null; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct TrustFile
    {
        public uint Size;
        public IntPtr Path;
        public IntPtr Handle;
        public IntPtr KnownSubject;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public uint Size;
        public IntPtr PolicyCallbackData, SipClientData;
        public uint UIChoice, RevocationChecks, UnionChoice;
        public IntPtr File;
        public uint StateAction;
        public IntPtr StateData, UrlReference;
        public uint ProviderFlags, UIContext;
        public IntPtr SignatureSettings;
    }
    private const uint CacheOnlyUrlRetrieval = 0x1000;
    private const uint RevocationCheckNone = 0x10;
    private const uint DisableMd2Md4 = 0x2000;
    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref TrustData data);

    internal static FileSignatureResult VerifyLocal(string path, FileStream stream, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // Retain the read-only handle used for SHA-256. A path is still required by WinTrust;
        // this is not a hostile filesystem containment guarantee.
        var handle = stream.SafeFileHandle;
        bool retained = false;
        IntPtr name = IntPtr.Zero, file = IntPtr.Zero;
        try
        {
            handle.DangerousAddRef(ref retained);
            name = Marshal.StringToHGlobalUni(path);
            var info = new TrustFile { Size = (uint)Marshal.SizeOf<TrustFile>(), Path = name, Handle = handle.DangerousGetHandle() };
            file = Marshal.AllocHGlobal(Marshal.SizeOf<TrustFile>());
            Marshal.StructureToPtr(info, file, false);
            var data = new TrustData
            {
                Size = (uint)Marshal.SizeOf<TrustData>(), UIChoice = 2, RevocationChecks = 0,
                UnionChoice = 1, File = file, StateAction = 1, // WTD_STATEACTION_VERIFY: close in finally
                ProviderFlags = CacheOnlyUrlRetrieval | RevocationCheckNone | DisableMd2Md4
            };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            token.ThrowIfCancellationRequested();
            try
            {
                uint code = unchecked((uint)WinVerifyTrust(new IntPtr(-1), ref action, ref data));
                token.ThrowIfCancellationRequested();
                var result = Classify(code);
                return code == 0 ? result with { Signer = TryReadSigner(data.StateData) } : result;
            }
            finally
            {
                data.StateAction = 2; // WTD_STATEACTION_CLOSE, also on failure/cancellation
                if (WinVerifyTrust(new IntPtr(-1), ref action, ref data) != 0)
                    throw new InvalidDataException("Fechamento do estado de confiança não confirmado.");
            }
        }
        finally
        {
            if (file != IntPtr.Zero) Marshal.FreeHGlobal(file);
            if (name != IntPtr.Zero) Marshal.FreeHGlobal(name);
            if (retained) handle.DangerousRelease();
        }
    }
}
