using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SentinelCore.Desktop;

// DESK-28: safe antivirus phase. User-chosen files only, local rules and
// SHA-256, reversible quarantine with manifest and undo. No real malware
// samples, no network, no real-time protection, no execution of scanned
// files. Complements Defender; absence of findings is not a clean verdict.
internal sealed record AntivirusFinding(string Rule, string Severity, string Detail);
internal sealed record AntivirusScanResult(bool Accepted, string State, string Name,
    long Bytes, string Sha256, string Verdict, AntivirusFinding[] Findings);
internal sealed record AntivirusQuarantineResult(bool Accepted, string State,
    string? SessionId, string Name);
internal sealed record AntivirusUndoResult(bool Accepted, string State, string Name);
internal sealed record AntivirusSignature(string Sha256, string Name, string Severity);
internal sealed record AntivirusFolderResult(bool Accepted, string State, int Scanned,
    int Skipped, bool Truncated, int SignatureCount,
    (string Path, AntivirusScanResult Scan)[] Flagged);

internal static partial class AntivirusScan
{
    internal const long MaxBytes = 256L << 20;
    private const int TextScanBytes = 8 << 20;
    private const string ManifestName = "manifesto.json";

    // EICAR anti-malware test file hash (industry test string, not malware).
    internal const string EicarSha256 =
        "275a021bbfb6489e54d471899f7db9d1663fc695ec2fe2a2c4538aabf651fd0f";

    private static readonly string[] ExecutableExtensions =
        [".exe", ".dll", ".scr", ".com", ".msi", ".bat", ".cmd", ".ps1", ".vbs",
         ".js", ".jse", ".wsf", ".wsh", ".hta", ".jar", ".lnk", ".reg", ".cpl"];
    private static readonly string[] DocumentExtensions =
        [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt",
         ".jpg", ".jpeg", ".png", ".gif", ".zip", ".rar", ".7z"];

    [GeneratedRegex(@"(?i)(invoke-expression|iex\s*\(|downloadstring|downloadfile|certutil[^\r\n]*-urlcache|bitsadmin[^\r\n]*/transfer|mshta\s+https?://|powershell[^\r\n]*-(enc|encodedcommand|e)\s+[A-Za-z0-9+/=]{40,}|frombase64string|virtualalloc|shellcode|mimikatz|sekurlsa|reg\s+add[^\r\n]*\\run\b|schtasks[^\r\n]*/create)")]
    private static partial Regex SuspiciousPattern();

    internal static string? ProductionQuarantineRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(local) || !FileIntegrity.IsLocalPath(local)) return null;
            return Path.Combine(local, "SentinelCore", "QuarentenaAntivirus");
        }
        catch { return null; }
    }

    internal static AntivirusSignature[] EmbeddedSignatures =>
        [new(EicarSha256, "EICAR-Test-File", "alto")];

    // Local signatures: user-maintained JSON in app data, never downloaded.
    // Format: [{"sha256":"<64 hex>","name":"...","severity":"alto|suspeito"}]
    internal static AntivirusSignature[] LoadLocalSignatures(string? path) =>
        LoadLocalSignaturesWithWarning(path).Items;

    // DESK-35: invalid local JSON is never silent fallback.
    internal static (AntivirusSignature[] Items, string? Warning) LoadLocalSignaturesWithWarning(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return (EmbeddedSignatures, null);
            var info = new FileInfo(path);
            if (info.Length > (4 << 20)) return (EmbeddedSignatures, "assinaturas.json grande demais; usando só assinaturas embutidas.");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return (EmbeddedSignatures, "assinaturas.json inválido (esperado lista); usando só assinaturas embutidas.");
            var list = new List<AntivirusSignature>(EmbeddedSignatures); int invalid = 0;
            foreach (var item in doc.RootElement.EnumerateArray().Take(10000))
            {
                var hash = item.GetProperty("sha256").GetString() ?? "";
                var name = item.GetProperty("name").GetString() ?? "";
                var severity = item.TryGetProperty("severity", out var sev)
                    ? sev.GetString() ?? "alto" : "alto";
                if (hash.Length == 64 && hash.All(Uri.IsHexDigit) &&
                    name.Length is > 0 and <= 80 && severity is "alto" or "suspeito")
                    list.Add(new(hash.ToLowerInvariant(), name, severity));
                else invalid++;
            }
            return (list.ToArray(), invalid > 0 ? $"assinaturas.json: {invalid} entrada(s) inválida(s) ignorada(s)." : null);
        }
        catch { return (EmbeddedSignatures, "assinaturas.json inválido ou ilegível; usando só assinaturas embutidas."); }
    }

    internal static string? ProductionSignaturesPath()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", "assinaturas.json");
        }
        catch { return null; }
    }

    internal static AntivirusScanResult ScanProduction(string path, CancellationToken token)
    {
        var sig = LoadLocalSignaturesWithWarning(ProductionSignaturesPath());
        var rules = AntivirusRulesSchedule.LoadLocalRulesWithWarning(AntivirusRulesSchedule.ProductionRulesPath());
        return Scan(path, sig.Items, rules.Items, token,
            new[] { sig.Warning, rules.Warning }.Where(w => w is not null).Cast<string>().ToArray());
    }

    internal static AntivirusScanResult Scan(string path, CancellationToken token) =>
        Scan(path, EmbeddedSignatures, token);

    internal static AntivirusScanResult Scan(string path,
        AntivirusSignature[] signatures, CancellationToken token) =>
        Scan(path, signatures, AntivirusRulesSchedule.EmbeddedRules, token);

    internal static AntivirusScanResult Scan(string path,
        AntivirusSignature[] signatures, AntivirusRule[] rules, CancellationToken token) =>
        Scan(path, signatures, rules, token, []);

    internal static AntivirusScanResult Scan(string path,
        AntivirusSignature[] signatures, AntivirusRule[] rules, CancellationToken token,
        string[] configWarnings)
    {
        token.ThrowIfCancellationRequested();
        var name = Path.GetFileName(path);
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || (info.Attributes & FileAttributes.Directory) != 0 ||
                (info.Attributes & FileAttributes.ReparsePoint) != 0)
                return new(false, "indisponivel", name, 0, "", "indisponivel", []);
            if (info.Length > MaxBytes)
                return new(false, "arquivo-grande", name, info.Length, "", "indisponivel",
                    [new("tamanho", "info", "Arquivo acima de 256 MiB; use o Defender.")]);

            string sha;
            byte[] head;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                       FileShare.Read, 81920, FileOptions.SequentialScan))
            {
                using var hash = SHA256.Create();
                sha = Convert.ToHexString(hash.ComputeHash(stream)).ToLowerInvariant();
                stream.Position = 0;
                head = new byte[Math.Min(TextScanBytes, info.Length)];
                stream.ReadExactly(head);
            }
            token.ThrowIfCancellationRequested();

            var findings = new List<AntivirusFinding>();
            foreach (var warning in configWarnings)
                findings.Add(new("config-local-invalida", "info", warning));
            var ext = Path.GetExtension(name).ToLowerInvariant();
            var lower = name.ToLowerInvariant();

            foreach (var signature in signatures)
                if (sha == signature.Sha256)
                    findings.Add(new("assinatura-local", signature.Severity,
                        "Hash confere com assinatura local: " + signature.Name));

            bool mz = head.Length >= 2 && head[0] == (byte)'M' && head[1] == (byte)'Z';
            if (mz && DocumentExtensions.Contains(ext))
                findings.Add(new("executavel-disfarcado", "alto",
                    "Conteúdo executável (MZ) com extensão de documento."));
            if (mz && ext is ".dll" or ".cpl")
                findings.Add(new("biblioteca-executavel", "info",
                    "Biblioteca executável; confirme a origem."));

            // Double extension: documento.pdf.exe
            var parts = lower.Split('.');
            if (parts.Length >= 3 && DocumentExtensions.Contains("." + parts[^2]) &&
                ExecutableExtensions.Contains(ext))
                findings.Add(new("extensao-dupla", "alto",
                    "Extensão dupla de documento seguida de executável."));

            if (ExecutableExtensions.Contains(ext) &&
                (lower.Contains("fatura") || lower.Contains("boleto") ||
                 lower.Contains("nota-fiscal") || lower.Contains("comprovante")))
                findings.Add(new("nome-isca", "suspeito",
                    "Nome de documento financeiro com extensão executável/script."));

            findings.AddRange(AntivirusRulesSchedule.Evaluate(rules, name, head));
            var text = Encoding.Latin1.GetString(head);
            foreach (Match match in SuspiciousPattern().Matches(text).Take(8))
                findings.Add(new("padrao-script", "suspeito",
                    "Padrão de download/execução ofuscada: " +
                    match.Value[..Math.Min(60, match.Value.Length)]));

            if (head.Length > 4096 && Entropy(head) > 7.8 &&
                ExecutableExtensions.Contains(ext))
                findings.Add(new("entropia-alta", "info",
                    "Entropia alta (possível empacotamento); comum também em instaladores."));

            var verdict = findings.Any(f => f.Severity == "alto") ? "alto-risco"
                : findings.Any(f => f.Severity == "suspeito") ? "suspeito"
                : "sem-sinais";
            return new(true, "concluido", name, info.Length, sha, verdict, findings.ToArray());
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", name, 0, "", "indisponivel", []); }
    }

    internal static bool IsRiskOrDocumentExtension(string extension)
    {
        var ext = extension.ToLowerInvariant();
        return ExecutableExtensions.Contains(ext) || DocumentExtensions.Contains(ext);
    }

    internal const int MaxFolderFiles = 512;
    internal const int MaxFolderDepth = 8;

    internal static AntivirusFolderResult ScanFolderProduction(string root, CancellationToken token)
    {
        var sig = LoadLocalSignaturesWithWarning(ProductionSignaturesPath());
        var rules = AntivirusRulesSchedule.LoadLocalRulesWithWarning(AntivirusRulesSchedule.ProductionRulesPath());
        return ScanFolder(root, sig.Items, rules.Items, token,
            new[] { sig.Warning, rules.Warning }.Where(w => w is not null).Cast<string>().ToArray());
    }

    // Bounded recursive scan of a user-chosen folder: risk/document
    // extensions only, reparse points skipped, truncation declared.
    internal static AntivirusFolderResult ScanFolder(string root,
        AntivirusSignature[] signatures, CancellationToken token) =>
        ScanFolder(root, signatures, AntivirusRulesSchedule.EmbeddedRules, token);

    internal static AntivirusFolderResult ScanFolder(string root,
        AntivirusSignature[] signatures, AntivirusRule[] rules, CancellationToken token) =>
        ScanFolder(root, signatures, rules, token, []);

    internal static AntivirusFolderResult ScanFolder(string root,
        AntivirusSignature[] signatures, AntivirusRule[] rules, CancellationToken token,
        string[] configWarnings)
    {
        var flagged = new List<(string, AntivirusScanResult)>();
        int scanned = 0, skipped = 0;
        bool truncated = false;
        try
        {
            var rootInfo = new DirectoryInfo(root);
            if (!rootInfo.Exists ||
                (rootInfo.Attributes & FileAttributes.ReparsePoint) != 0)
                return new(false, "indisponivel", 0, 0, false, signatures.Length, []);
            var stack = new Stack<(string Dir, int Depth)>();
            stack.Push((rootInfo.FullName, 0));
            while (stack.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                var (dir, depth) = stack.Pop();
                IEnumerable<string> entries;
                try { entries = Directory.EnumerateFileSystemEntries(dir); }
                catch { skipped++; continue; }
                foreach (var entry in entries)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        var attrs = File.GetAttributes(entry);
                        if ((attrs & FileAttributes.ReparsePoint) != 0) { skipped++; continue; }
                        if ((attrs & FileAttributes.Directory) != 0)
                        {
                            if (depth < MaxFolderDepth) stack.Push((entry, depth + 1));
                            else skipped++;
                            continue;
                        }
                        var ext = Path.GetExtension(entry).ToLowerInvariant();
                        if (!ExecutableExtensions.Contains(ext) &&
                            !DocumentExtensions.Contains(ext)) { skipped++; continue; }
                        if (scanned >= MaxFolderFiles) { truncated = true; continue; }
                        var scan = Scan(entry, signatures, rules, token, configWarnings);
                        scanned++;
                        if (scan.Accepted && scan.Verdict != "sem-sinais")
                            flagged.Add((entry, scan));
                        else if (!scan.Accepted) skipped++;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { skipped++; }
                }
            }
            return new(true, truncated ? "truncado" : "concluido", scanned, skipped,
                truncated, signatures.Length, flagged.ToArray());
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", scanned, skipped, truncated,
            signatures.Length, flagged.ToArray()); }
    }

    private static double Entropy(byte[] data)
    {
        var counts = new long[256];
        foreach (var b in data) counts[b]++;
        double entropy = 0;
        foreach (var count in counts)
        {
            if (count == 0) continue;
            double p = (double)count / data.Length;
            entropy -= p * Math.Log2(p);
        }
        return entropy;
    }

    internal static AntivirusQuarantineResult QuarantineProduction(
        string path, string expectedSha256, CancellationToken token)
    {
        var root = ProductionQuarantineRoot();
        return root is null
            ? new(false, "indisponivel", null, Path.GetFileName(path))
            : Quarantine(root, path, expectedSha256, token);
    }

    internal static AntivirusQuarantineResult Quarantine(
        string quarantineRoot, string path, string expectedSha256, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var name = Path.GetFileName(path);
        try
        {
            // Recheck identity: only quarantine the exact scanned bytes.
            var scan = Scan(path, token);
            if (!scan.Accepted || !string.Equals(scan.Sha256, expectedSha256,
                    StringComparison.OrdinalIgnoreCase))
                return new(false, "divergiu", null, name);
            var sessionId = DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" +
                            Guid.NewGuid().ToString("N")[..8];
            var sessionDir = Path.Combine(quarantineRoot, sessionId);
            Directory.CreateDirectory(sessionDir);
            var stored = Path.Combine(sessionDir, name + ".quarentena");
            var manifest = new
            {
                schema = 1, session = sessionId, name,
                originalPath = Path.GetFullPath(path),
                sha256 = scan.Sha256, bytes = scan.Bytes,
                verdict = scan.Verdict,
                findings = scan.Findings.Select(f => new { f.Rule, f.Severity, f.Detail }),
                quarantinedUtc = DateTime.UtcNow.ToString("o")
            };
            File.WriteAllText(Path.Combine(sessionDir, ManifestName),
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(path, stored);
            return new(true, "quarentena", sessionId, name);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", null, name); }
    }

    internal static AntivirusUndoResult UndoProduction(string sessionId, CancellationToken token)
    {
        var root = ProductionQuarantineRoot();
        return root is null
            ? new(false, "indisponivel", "")
            : Undo(root, sessionId, token);
    }

    internal static AntivirusUndoResult Undo(
        string quarantineRoot, string sessionId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            if (sessionId != Path.GetFileName(sessionId) || sessionId.Contains(".."))
                return new(false, "invalido", "");
            var sessionDir = Path.Combine(quarantineRoot, sessionId);
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(sessionDir, ManifestName)));
            var root = doc.RootElement;
            var name = root.GetProperty("name").GetString() ?? "";
            var original = root.GetProperty("originalPath").GetString() ?? "";
            var sha = root.GetProperty("sha256").GetString() ?? "";
            var stored = Path.Combine(sessionDir, name + ".quarentena");
            if (File.Exists(original)) return new(false, "destino-ocupado", name);
            var scan = Scan(stored, token);
            if (!scan.Accepted || !string.Equals(scan.Sha256, sha,
                    StringComparison.OrdinalIgnoreCase))
                return new(false, "divergiu", name);
            Directory.CreateDirectory(Path.GetDirectoryName(original)!);
            File.Move(stored, original);
            return new(true, "restaurado", name);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", ""); }
    }
}
