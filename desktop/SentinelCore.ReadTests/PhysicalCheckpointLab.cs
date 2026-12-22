using System.Buffers.Binary;
using System.Security.Cryptography;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

// Test-only filesystem experiment. The only root is freshly created by this fixture.
// An independently held fixture anchor is required; neither ACL nor crash durability is established.
internal sealed class PhysicalCheckpointLab : IDisposable
{
    private const int MaxBytes = 4 * 1024 * 1024;
    private readonly string root = Directory.CreateTempSubdirectory("SentinelCore-checkpoint-").FullName;
    private readonly object gate = new();
    private bool blocked;
    internal string SlotPath(long generation) => Path.Combine(root, generation % 2 == 1 ? "odd.bin" : "even.bin");
    internal string StagePath => Path.Combine(root, "candidate.tmp");

    private static StorageSlot ReadSlot(string path)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                return new(StorageSlotState.Denied);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length <= 8 || stream.Length > MaxBytes + 8L) return new(StorageSlotState.Denied);
            var header = new byte[8];
            stream.ReadExactly(header);
            long generation = BinaryPrimitives.ReadInt64LittleEndian(header);
            if (generation <= 0) return new(StorageSlotState.Denied);
            var bytes = new byte[checked((int)(stream.Length - 8))];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1) return new(StorageSlotState.Denied);
            return new(StorageSlotState.Present, new(generation, bytes));
        }
        catch (FileNotFoundException) { return new(StorageSlotState.Absent); }
        catch (IOException) { return new(StorageSlotState.Denied); }
        catch (UnauthorizedAccessException) { return new(StorageSlotState.Denied); }
    }

    private (StorageSlot Current, StorageSlot Previous) ReadPair(long generation) =>
        (ReadSlot(SlotPath(generation)), ReadSlot(SlotPath(generation + 1)));

    internal StorageRecovery Inspect(StorageAnchor anchor, MonitoringSettings settings, DateTimeOffset now)
    {
        lock (gate)
        {
            if (blocked || anchor.Generation < 0 || anchor.Generation == long.MaxValue ||
                ReadSlot(StagePath).State != StorageSlotState.Absent) return StorageRecovery.Blocked;
            var pair = ReadPair(anchor.Generation);
            return MonitoringStorageRecoveryLab.Inspect(anchor, pair.Current, pair.Previous,
                settings, MonitoringPolicyLimits.ProductBounds, now, true, false);
        }
    }

    internal byte[]? Recover(StorageAnchor anchor, MonitoringSettings settings, DateTimeOffset now)
    {
        lock (gate)
        {
            if (Inspect(anchor, settings, now) != StorageRecovery.CurrentCandidate) return null;
            // Validate the very bytes returned, not a separately reopened successful read.
            var pair = ReadPair(anchor.Generation);
            return MonitoringStorageRecoveryLab.Inspect(anchor, pair.Current, pair.Previous,
                settings, MonitoringPolicyLimits.ProductBounds, now, true, false) == StorageRecovery.CurrentCandidate
                ? pair.Current.Version!.Bytes : null;
        }
    }

    internal StorageAnchor? Publish(StorageAnchor original, byte[] candidate, MonitoringSettings settings, DateTimeOffset now)
    {
        lock (gate)
        {
            if (original.Generation >= long.MaxValue - 1 || candidate.Length is 0 or > MaxBytes ||
                Inspect(original, settings, now) is not (StorageRecovery.Empty or StorageRecovery.CurrentCandidate)) return null;
            var bytes = (byte[])candidate.Clone();
            var intended = new StorageAnchor(original.Generation + 1, Convert.ToHexString(SHA256.HashData(bytes)), original.CurrentHash, settings);
            var old = ReadPair(original.Generation);
            var limits = MonitoringPolicyLimits.ProductBounds;
            var next = new StorageSlot(StorageSlotState.Present, new(intended.Generation, bytes));
            if (MonitoringStorageRecoveryLab.Inspect(original, old.Current, old.Previous, settings, limits, now, true, false)
                is not (StorageRecovery.Empty or StorageRecovery.CurrentCandidate) ||
                MonitoringStorageRecoveryLab.AssessPublication(original, intended, next, old.Current, settings, limits, now, true, false)
                != StoragePublicationEvidence.ConfirmedCandidate) return null;
            try
            {
                var header = new byte[8]; BinaryPrimitives.WriteInt64LittleEndian(header, intended.Generation);
                using (var stream = new FileStream(StagePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(header); stream.Write(bytes); stream.Flush(flushToDisk: true);
                }
                var staged = ReadSlot(StagePath);
                if (staged.Version is not { } v || v.Generation != intended.Generation || !v.Bytes.SequenceEqual(bytes))
                { blocked = true; return null; }
                var target = SlotPath(intended.Generation);
                if (old.Previous.State == StorageSlotState.Absent) File.Move(StagePath, target);
                else File.Replace(StagePath, target, null);
                var observed = ReadPair(intended.Generation);
                if (ReadSlot(StagePath).State != StorageSlotState.Absent ||
                    MonitoringStorageRecoveryLab.AssessPublication(original, intended, observed.Current, observed.Previous,
                        settings, limits, now, true, false) != StoragePublicationEvidence.ConfirmedCandidate)
                { blocked = true; return null; }
                return intended;
            }
            catch (IOException) { blocked = true; return null; }
            catch (UnauthorizedAccessException) { blocked = true; return null; }
        }
    }

    public void Dispose()
    {
        // Never recurse or delete any caller-selected path. Only the three fixture files.
        foreach (var file in new[] { SlotPath(0), SlotPath(1), StagePath }) File.Delete(file);
        Directory.Delete(root, recursive: false);
    }
}
