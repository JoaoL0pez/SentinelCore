using System.IO;
using System.Diagnostics;

namespace SentinelCore.Desktop;

// Registry icon metadata is only a hint; never a command, trusted identity or proof of the main executable.
internal sealed record ApplicationCatalogEntry(string Name, string? Version, string? Publisher, string Scope, string? Candidate, CatalogIconHint? IconHint = null, string CandidateSource = "não identificado")
{
    private string ScopeLabel => Scope switch { "machine64" => "Computador (64 bits)", "machine32" => "Computador (32 bits)", _ => "Usuário atual" };
    public string Caption => $"{Name}  ·  {Version ?? "versão não informada"}\n{Publisher ?? "fabricante não informado"} · {ScopeLabel}";
}
internal sealed record ApplicationCatalogSnapshot(SoftwareSource[] Sources, ApplicationCatalogEntry[] Entries, int SkippedProbes = 0);
internal sealed record CatalogIconHint(string Path, int Index);
internal static class ApplicationCatalog
{
    // Resource path is not an executable identity. No variable expansion, commands or search.
    internal static CatalogIconHint? ParseIcon(object? value)
    {
        if (value is not string raw || raw.Length > 270 || raw.Any(c => char.IsControl(c) || char.IsSurrogate(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)) return null;
        string path = raw;
        int index = 0;
        int comma = raw.LastIndexOf(',');
        if (comma >= 0)
        {
            string suffix = raw[(comma + 1)..];
            if (!int.TryParse(suffix, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out index) ||
                suffix != index.ToString(System.Globalization.CultureInfo.InvariantCulture) || index < -32767 || index > 255 || index == -1) return null;
            path = raw[..comma];
        }
        if (path.Length >= 2 && path[0] == '"' && path[^1] == '"') path = path[1..^1];
        if (path.Contains(',') || path.Contains('%') || !FileIntegrity.IsLocalPath(path)) return null;
        string extension = System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".exe" or ".dll" or ".ico") || path.IndexOf(extension, StringComparison.OrdinalIgnoreCase) != path.Length - extension.Length || (extension == ".ico" && index != 0)) return null;
        return new(path, index);
    }

    internal static string? CandidateFromIcon(object? value)
    {
        var hint = ParseIcon(value);
        // Preserve the original conservative target contract (index zero only).
        return hint is { Index: 0 } && hint.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? hint.Path : null;
    }

    internal static bool IsWithinIconRoot(string path, IEnumerable<string> roots) =>
        FileIntegrity.IsLocalPath(path) && roots.Any(root => !string.IsNullOrWhiteSpace(root) &&
            FileIntegrity.IsLocalPath(root.TrimEnd('\\')) && path.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));

    internal const int MaxCandidateProbes = 128;
    internal static string[] LocalRoots()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return [Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            string.IsNullOrEmpty(local) ? "" : Path.Combine(local, "Programs")];
    }

    // One exact filename only. Never enumerate a directory, expand a variable or parse an uninstall command.
    internal static string? CandidateFromLocation(object? location, string name)
    {
        if (location is not string dir || dir.Length > 259 || name.Length is < 1 or > 120 ||
            name.Contains('%') || name.Contains(',') || name.Contains('\\') || name.Contains('/') ||
            name.EndsWith('.') || name.EndsWith(' ') || name.Contains(".exe", StringComparison.OrdinalIgnoreCase) ||
            (dir + name).Any(c => char.IsControl(c) || char.IsSurrogate(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)) return null;
        dir = dir.TrimEnd('\\');
        if (dir.Contains('%') || dir.Contains(',') || !FileIntegrity.IsLocalPath(dir)) return null;
        string target = dir + "\\" + name + ".exe";
        return FileIntegrity.IsLocalPath(target) ? target : null;
    }

    internal static bool ProbeLocalCandidate(string path, CancellationToken token)
    {
        try { FileIntegrity.CheckPath(path, token); return true; }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        { return false; }
    }

    internal static ApplicationCatalogSnapshot Collect(Func<string, CancellationToken, SoftwareScan> scan, bool is64Bit, CancellationToken token, Func<string, CancellationToken, bool>? probe = null, string[]? roots = null)
    {
        var clock = Stopwatch.StartNew();
        int attempts = 0, skipped = 0;
        var entries = new List<ApplicationCatalogEntry>();
        var snapshot = ReadSoftware.Collect(scan, is64Bit, token, (entry, raw) =>
        {
            string? candidate = CandidateFromIcon(raw.DisplayIcon);
            string source = candidate is null ? "não identificado" : "DisplayIcon (sugestão)";
            string? fromLocation = CandidateFromLocation(raw.InstallLocation, entry.Nome);
            if (probe is not null && fromLocation is not null && IsWithinIconRoot(fromLocation, roots ?? []))
            {
                if (attempts >= MaxCandidateProbes || clock.Elapsed >= TimeSpan.FromSeconds(3)) { skipped++; }
                else
                {
                    attempts++;
                    token.ThrowIfCancellationRequested();
                    bool found = probe(fromLocation, token);
                    token.ThrowIfCancellationRequested();
                    if (found)
                    {
                        if (candidate is null) { candidate = fromLocation; source = "InstallLocation + nome exato (sugestão)"; }
                        else if (string.Equals(candidate, fromLocation, StringComparison.OrdinalIgnoreCase)) source = "DisplayIcon + InstallLocation (sugestão)";
                        else { candidate = null; source = "ambíguo: sugestões diferentes"; }
                    }
                }
            }
            entries.Add(new(FileSignature.DisplayName(entry.Nome), entry.Versao is null ? null : FileSignature.DisplayName(entry.Versao),
                entry.Fabricante is null ? null : FileSignature.DisplayName(entry.Fabricante), entry.Origem, candidate, ParseIcon(raw.DisplayIcon), source));
        });
        token.ThrowIfCancellationRequested();
        return new(snapshot.Fontes, entries.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Scope, StringComparer.Ordinal).ToArray(), skipped);
    }

    internal static string SignatureSummary(FileSignatureResult? signature) => signature?.State switch
    {
        null => "Assinatura digital não solicitada.",
        "aceita_politica_local" => "Assinatura aceita pela política local do Windows." +
            (signature?.Signer is FileSignerDetails signer ? "\nSignatário declarado: " + signer.Subject : ""),
        "nao_localizada" => "Assinatura não localizada. Isso não significa que o arquivo seja malicioso.",
        "digest_invalido" => "A assinatura não corresponde aos bytes avaliados. Confira a origem do arquivo.",
        "rejeitada" => "Assinatura rejeitada pela política local do Windows. Confira a origem do arquivo.",
        "limite_tamanho" => "Assinatura não avaliada: arquivo acima de 16 MiB. SHA-256 calculado separadamente.",
        "nao_aplicavel" => "Formato fora do escopo da avaliação de assinatura (.exe/.dll).",
        _ => "Não foi possível determinar a confiança da assinatura."
    };

    internal static ApplicationCatalogEntry[] Filter(ApplicationCatalogEntry[] entries, string query)
    {
        string term = query.Trim();
        return entries.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (x.Publisher?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (x.Version?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)).ToArray();
    }
}
