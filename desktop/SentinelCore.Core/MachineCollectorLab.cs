namespace SentinelCore.Core;

// SVC-02B: fixed, injected machine-only sources. No actual OS provider or user data.
public sealed class MachineCollectorLab
{
    private readonly Func<CancellationToken, Task<int?>> cpu, ram, disk;
    private int active;

    public MachineCollectorLab(Func<CancellationToken, Task<int?>> cpu,
        Func<CancellationToken, Task<int?>> ram, Func<CancellationToken, Task<int?>> disk)
    {
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(ram);
        ArgumentNullException.ThrowIfNull(disk);
        this.cpu = cpu; this.ram = ram; this.disk = disk;
    }

    private static async Task<int?> ReadAsync(Func<CancellationToken, Task<int?>> read, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        int? value;
        try { value = await read(token).ConfigureAwait(false); }
        catch (Exception) { token.ThrowIfCancellationRequested(); return null; }
        token.ThrowIfCancellationRequested();
        return value is >= 0 and <= 100 ? value : null;
    }

    public async Task<MonitoringReading?> CollectAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Interlocked.CompareExchange(ref active, 1, 0) != 0)
            throw new InvalidOperationException("Machine collection already active.");
        try
        {
            var c = await ReadAsync(cpu, token).ConfigureAwait(false);
            var r = await ReadAsync(ram, token).ConfigureAwait(false);
            var d = await ReadAsync(disk, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return new(c, r, d);
        }
        finally { Volatile.Write(ref active, 0); }
    }
}
