using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SentinelCore.Desktop;

internal sealed record PortableCycle(int Schema, DateTimeOffset ColetaUtc, DateTimeOffset? MedidaUtc,
    int? CpuPct, int? RamPct, int? DiscoPctLivre, long DuracaoMs, string Origem, bool TempoLimite,
    int Conhecidas, int SemAlerta, int Atencao, int Critico);
internal sealed record PortableArchive(int Schema, PortableCycle[] Registros);

// Explicit user-selected files only; this is not a trusted audit log or service store.
internal static class PortableHistory
{
    internal const int Limit = 20, MaxBytes = 32768;
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 8
    };
    private static bool Percent(int? v) => v is null or >= 0 and <= 100;
    private static bool Valid(PortableCycle? c) => c is not null && c.Schema == 2 &&
        c.ColetaUtc != default && c.ColetaUtc.Offset == TimeSpan.Zero &&
        (c.MedidaUtc is null ? c.CpuPct is null && c.RamPct is null && c.DiscoPctLivre is null :
            c.MedidaUtc.Value != default && c.MedidaUtc.Value.Offset == TimeSpan.Zero) &&
        Percent(c.CpuPct) && Percent(c.RamPct) && Percent(c.DiscoPctLivre) &&
        c.DuracaoMs is >= 0 and <= 9007199254740991L && c.Origem is "manual" or "periodica" &&
        c.Conhecidas is >= 0 and <= 14 && c.SemAlerta is >= 0 and <= 14 &&
        c.Atencao is >= 0 and <= 14 && c.Critico is >= 0 and <= 14 &&
        c.Conhecidas == c.SemAlerta + c.Atencao + c.Critico;
    private static void Validate(PortableArchive? archive)
    {
        if (archive is null || archive.Schema != 1 || archive.Registros is null ||
            archive.Registros.Length is < 1 or > Limit || !archive.Registros.All(Valid))
            throw new InvalidDataException("Histórico inválido.");
    }
    private static void RejectDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in element.EnumerateObject())
            {
                if (!names.Add(p.Name)) throw new InvalidDataException("Campo duplicado.");
                RejectDuplicates(p.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RejectDuplicates(item);
    }
    internal static byte[] Encode(PortableCycle[] rows)
    {
        var archive = new PortableArchive(1, rows);
        Validate(archive);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(archive, Options);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Histórico excede o limite.");
        return bytes;
    }
    internal static PortableArchive Decode(byte[] bytes)
    {
        if (bytes.Length is < 1 or > MaxBytes) throw new InvalidDataException("Tamanho inválido.");
        using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
        RejectDuplicates(doc.RootElement);
        var archive = doc.RootElement.Deserialize<PortableArchive>(Options);
        Validate(archive);
        return archive!;
    }
    internal static string LocalPath(string path)
    {
        string full = Path.GetFullPath(path);
        string root = Path.GetPathRoot(full) ?? throw new IOException();
        if (root.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType != DriveType.Fixed ||
            !string.Equals(Path.GetExtension(full), ".json", StringComparison.OrdinalIgnoreCase) ||
            full[root.Length..].Contains(':')) throw new IOException("Selecione um JSON em unidade local fixa.");
        // Best-effort path screening, not an ACL or race-resistant security boundary.
        for (DirectoryInfo? dir = new DirectoryInfo(Path.GetDirectoryName(full)!); dir is not null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Diretório redirecionado.");
        return full;
    }
    internal static PortableArchive Load(string path) => Decode(ReadBytes(path));

    internal static byte[] ReadBytes(string path)
    {
        string full = LocalPath(path);
        if ((File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) throw new IOException();
        using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length is < 1 or > MaxBytes) throw new InvalidDataException("Tamanho inválido.");
        var buffer = new byte[(int)stream.Length];
        stream.ReadExactly(buffer);
        if (stream.ReadByte() != -1) throw new InvalidDataException("Arquivo alterado.");
        return buffer;
    }
    internal static void SaveNew(string path, PortableCycle[] rows)
    {
        var bytes = Encode(rows);
        string full = LocalPath(path);
        string temp = Path.Combine(Path.GetDirectoryName(full)!, ".sentinelcore-history-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { created = true; stream.Write(bytes); stream.Flush(true); }
            File.Move(temp, full, overwrite: false);
            created = false;
        }
        finally { if (created) File.Delete(temp); }
    }
}
