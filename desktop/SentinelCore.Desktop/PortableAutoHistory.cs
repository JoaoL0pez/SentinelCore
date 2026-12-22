using System;
using System.IO;
using System.Linq;

namespace SentinelCore.Desktop;

// Only minimized historical evidence, never a live snapshot or authorization source.
internal static class PortableAutoHistory
{
    internal static PortableCycle[] ReadOrdered(byte[] bytes)
    {
        var rows = PortableHistory.Decode(bytes).Registros;
        for (int i = 1; i < rows.Length; i++)
            if (rows[i - 1].ColetaUtc <= rows[i].ColetaUtc)
                throw new InvalidDataException("Histórico fora de ordem ou duplicado.");
        return rows;
    }

    internal static byte[] Extend(byte[] expected, PortableCycle next)
    {
        var rows = ReadOrdered(expected);
        if (next.ColetaUtc <= rows[0].ColetaUtc)
            throw new InvalidDataException("Coleta duplicada ou relógio não crescente.");
        return PortableHistory.Encode(rows.Prepend(next).Take(PortableHistory.Limit).ToArray());
    }

    internal static void RequireUnchanged(byte[] expected, byte[] observed)
    {
        if (!expected.AsSpan().SequenceEqual(observed))
            throw new IOException("Arquivo alterado fora da sessão.");
    }
}

// Session consent, selected local JSON, no automatic discovery or protected store.
// Path checks and byte comparison are best effort, NOT a same-user race/ACL boundary.
internal sealed class PortableAutoHistoryFile
{
    private readonly string path;
    private byte[] expected;
    private PortableAutoHistoryFile(string path, byte[] expected)
    { this.path = path; this.expected = expected; }

    internal static PortableAutoHistoryFile Create(string path, PortableCycle first)
    {
        string full = PortableHistory.LocalPath(path);
        var bytes = PortableHistory.Encode([first]);
        PortableHistory.SaveNew(full, [first]);
        PortableAutoHistory.RequireUnchanged(bytes, PortableHistory.ReadBytes(full));
        return new(full, bytes);
    }

    internal static PortableAutoHistoryFile Open(string path)
    {
        string full = PortableHistory.LocalPath(path);
        var bytes = PortableHistory.ReadBytes(full);
        PortableAutoHistory.ReadOrdered(bytes);
        return new(full, bytes);
    }

    internal void Append(PortableCycle next)
    {
        var bytes = PortableAutoHistory.Extend(expected, next);
        string full = PortableHistory.LocalPath(path);
        PortableAutoHistory.RequireUnchanged(expected, PortableHistory.ReadBytes(full));
        string temp = Path.Combine(Path.GetDirectoryName(full)!, ".sentinelcore-auto-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { created = true; stream.Write(bytes); stream.Flush(true); }
            // Recheck immediately before replacement; no fallback to destructive overwrite.
            PortableAutoHistory.RequireUnchanged(expected, PortableHistory.ReadBytes(full));
            File.Replace(temp, full, null);
            created = false;
            PortableAutoHistory.RequireUnchanged(bytes, PortableHistory.ReadBytes(full));
            expected = bytes;
        }
        finally { if (created) File.Delete(temp); }
    }
}
