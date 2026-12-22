using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace SentinelCore.Desktop;

// Explicit, single-file reading. This is not a scanner or a trust verdict.
internal sealed record FileIntegrityResult(long Bytes, string Sha256, bool? Matches, FileSignatureResult? Signature = null);
internal static class FileIntegrity
{
    internal const int MaxBytes = 64 * 1024 * 1024;
    internal const int MaxSignatureBytes = 16 * 1024 * 1024;
    private const FileAttributes Disallowed = FileAttributes.ReparsePoint | FileAttributes.Offline |
        FileAttributes.Device | (FileAttributes)0x00040000 | (FileAttributes)0x00400000;

    internal static bool IsReference(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);

    // Lexical rejection before any filesystem access. No UNC, device paths, ADS,
    // traversal, alternate separators, trailing-dot aliases or reserved DOS names.
    internal static bool IsLocalPath(string path)
    {
        if (path.Length < 4 || path.Length > 259 || !char.IsAsciiLetter(path[0]) ||
            path[1] != ':' || path[2] != '\\') return false;
        foreach (var part in path[3..].Split('\\'))
        {
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') ||
                part.Any(c => char.IsControl(c) || "<>:\"/|?*".Contains(c))) return false;
            string stem = part.Split('.')[0].TrimEnd(' ');
            if (Regex.IsMatch(stem, @"\A(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return false;
        }
        return true;
    }

    internal static bool IsEligibleAttributes(FileAttributes attributes, bool directory) =>
        (attributes & Disallowed) == 0 && attributes.HasFlag(FileAttributes.Directory) == directory;

    internal static void CheckPath(string path, CancellationToken token) => CheckPathKind(path, false, token);

    internal static void CheckDirectoryPath(string path, CancellationToken token) => CheckPathKind(path, true, token);

    private static void CheckPathKind(string path, bool directory, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!IsLocalPath(path)) throw new InvalidDataException("Caminho recusado.");
        string root = path[..3];
        if (new DriveInfo(root).DriveType != DriveType.Fixed) throw new InvalidDataException("Unidade recusada.");
        string current = root;
        if (!IsEligibleAttributes(File.GetAttributes(current), true)) throw new InvalidDataException("Raiz recusada.");
        string[] parts = path[3..].Split('\\');
        for (int i = 0; i < parts.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            current = Path.Combine(current, parts[i]);
            if (!IsEligibleAttributes(File.GetAttributes(current), directory || i < parts.Length - 1))
                throw new InvalidDataException("Atributos recusados.");
        }
    }

    internal static FileIntegrityResult ReadLocal(string path, string? reference, CancellationToken token, bool inspectSignature = false, Action<int>? progress = null)
    {
        token.ThrowIfCancellationRequested();
        if (reference is not null && !IsReference(reference)) throw new InvalidDataException("Referencia invalida.");
        CheckPath(path, token);
        var before = new FileInfo(path);
        long length = before.Length;
        var modified = before.LastWriteTimeUtc;
        if (length < 0 || length > MaxBytes) throw new InvalidDataException("Tamanho recusado.");
        token.ThrowIfCancellationRequested();
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan);
        // Best-effort checks: not a handle-based containment boundary against concurrent path substitution.
        CheckPath(path, token);
        var result = HashStream(stream, length, reference, token, progress);
        CheckPath(path, token);
        var signature = EvaluateSignature(inspectSignature, path, length, () =>
        {
            stream.Position = 0;
            return FileSignature.VerifyLocal(path, stream, token);
        }, token);
        CheckPath(path, token);
        before.Refresh();
        if (stream.Length != length || before.Length != length || before.LastWriteTimeUtc != modified)
            throw new InvalidDataException("Metadados mudaram.");
        token.ThrowIfCancellationRequested();
        return result with { Signature = signature };
    }

    internal static FileSignatureResult? EvaluateSignature(bool requested, string path, long length, Func<FileSignatureResult> verify, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (requested && FileSignature.Supports(path) && length > MaxSignatureBytes) return new("limite_tamanho", null);
        return FileSignature.EvaluateResult(requested, path, verify, token);
    }

    // Accept only a bounded seekable stream. Never publish a partial digest.
    internal static FileIntegrityResult HashStream(Stream stream, long length, string? reference, CancellationToken token, Action<int>? progress = null)
    {
        token.ThrowIfCancellationRequested();
        if (reference is not null && !IsReference(reference) || length < 0 || length > MaxBytes ||
            !stream.CanRead || !stream.CanSeek || stream.Position != 0 || stream.Length != length)
            throw new InvalidDataException("Entrada recusada.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[65536];
        long remaining = length;
        int lastPercent = 0;
        progress?.Invoke(0);
        while (remaining > 0)
        {
            token.ThrowIfCancellationRequested();
            int read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
            if (read <= 0 || read > remaining) throw new InvalidDataException("Leitura incompleta.");
            hash.AppendData(buffer, 0, read);
            remaining -= read;
            int percent = (int)((length - remaining) * 100 / length);
            if (percent > lastPercent) { lastPercent = percent; progress?.Invoke(percent); }
        }
        token.ThrowIfCancellationRequested();
        if (stream.Length != length || stream.Position != length) throw new InvalidDataException("Tamanho mudou.");
        if (length == 0) progress?.Invoke(100);
        token.ThrowIfCancellationRequested();
        string digest = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        return new(length, digest, reference is null ? null : string.Equals(digest, reference, StringComparison.OrdinalIgnoreCase));
    }
}
