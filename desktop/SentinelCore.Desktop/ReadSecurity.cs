using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record SecuritySample(DateTimeOffset ColetaUtc, int? Antivirus, int? Firewall, bool? BitLocker, string? BitLockerReason = null);
internal sealed record SecuritySourceTiming(string Fonte, string Estado, long DuracaoMs);
internal sealed record SecurityObservation(SecuritySample Sample, SecuritySourceTiming[] Timings);
// A recent explicit denial is not a protection reading. This state is process-local,
// never persisted, and does not postpone fresh checks after expiry or reopening.
internal sealed class BitLockerDeferredException : InvalidOperationException { }
internal sealed class BitLockerAccessBackoff(Func<long> nowMs)
{
    internal const long DelayMs = 15 * 60 * 1000;
    private readonly object gate = new();
    private long? deniedAt;

    internal object? Read(Func<object?> provider, CancellationToken token)
    {
        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            var now = nowMs();
            if (deniedAt is long last && now >= last && now - last < DelayMs)
                throw new BitLockerDeferredException();
            deniedAt = null;
            try
            {
                var value = provider();
                token.ThrowIfCancellationRequested();
                return value;
            }
            catch (Exception ex) when (ReadSecurity.IsAccessDenied(ex))
            {
                token.ThrowIfCancellationRequested();
                deniedAt = nowMs();
                throw;
            }
        }
    }
}
internal static class ReadSecurity
{
    private static readonly BitLockerAccessBackoff BitLockerBackoff = new(() => Environment.TickCount64);

    // WSC_SECURITY_PROVIDER: separate categories, not a combined health result.
    internal const uint AntivirusProvider = 4, FirewallProvider = 1;
    [DllImport("wscapi.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WscGetSecurityProviderHealth(uint providers, out int health);

    // Only S_OK provides a trustworthy state; S_FALSE can mean WSC is stopped.
    // NOTMONITORED (1) is unknown; never treat it as a healthy result.
    internal static int? WscHealth(int hr, int health) => hr == 0 && health is 0 or 2 or 3 ? health : null;
    internal static bool? ProtectionValue(object? value) => value switch { uint n when n == 0 => false, uint n when n == 1 => true, _ => null };
    private static bool IsReadFailure(Exception ex) => ex is ManagementException or COMException or
        UnauthorizedAccessException or SecurityException or TimeoutException or InvalidOperationException or
        IOException or DllNotFoundException or EntryPointNotFoundException or PlatformNotSupportedException;

    internal static bool IsAccessDenied(Exception ex) => ex switch
    {
        ManagementException management => management.ErrorCode == ManagementStatus.AccessDenied,
        COMException com => com.HResult == unchecked((int)0x80041003) || com.HResult == unchecked((int)0x80070005),
        UnauthorizedAccessException => true,
        _ => false
    };
    private static string? BitLockerFailureReason(Exception ex) => ex is BitLockerDeferredException
        ? "adiada_acesso_negado" : IsAccessDenied(ex) ? "acesso_negado" : null;

    internal static SecuritySample Collect(Func<uint, (int Hr, int Health)> wsc, Func<object?> bitLocker, CancellationToken token)
    {
        int? Provider(uint provider)
        {
            token.ThrowIfCancellationRequested();
            int? value;
            try { var result = wsc(provider); value = WscHealth(result.Hr, result.Health); }
            catch (Exception ex) when (IsReadFailure(ex)) { value = null; }
            token.ThrowIfCancellationRequested();
            return value;
        }
        var av = Provider(AntivirusProvider); var fw = Provider(FirewallProvider);
        token.ThrowIfCancellationRequested();
        bool? protection;
        string? reason = null;
        try { protection = ProtectionValue(bitLocker()); }
        catch (Exception ex) when (IsReadFailure(ex)) { protection = null; reason = BitLockerFailureReason(ex); }
        token.ThrowIfCancellationRequested();
        return new(DateTimeOffset.UtcNow, av, fw, protection, reason);
    }

    // Observe only the three existing calls. Keep timings private to the worker until it returns.
    internal static SecurityObservation Observe(Func<uint, (int Hr, int Health)> wsc, Func<object?> bitLocker,
        CancellationToken token, Func<long> elapsedMs)
    {
        var timings = new List<SecuritySourceTiming>(3);
        T Measure<T>(string source, Func<T> read)
        {
            var start = elapsedMs();
            var state = "falha";
            try { var value = read(); state = "retornou"; return value; }
            catch (Exception ex) when (source == "bitlocker" && BitLockerFailureReason(ex) is not null)
            { state = BitLockerFailureReason(ex)!; throw; }
            finally { timings.Add(new(source, state, elapsedMs() - start)); }
        }
        var sample = Collect(p => Measure(p == AntivirusProvider ? "wsc_antivirus" : "wsc_firewall", () => wsc(p)),
            () => Measure("bitlocker", bitLocker), token);
        return new(sample, timings.ToArray());
    }

    private static (int, int) ReadWsc(uint provider)
    {
        var hr = WscGetSecurityProviderHealth(provider, out var health);
        return (hr, health);
    }
    internal static string? VolumeQuery(string drive) => drive.Length == 2 && char.IsAsciiLetter(drive[0]) && drive[1] == ':'
        ? "SELECT ProtectionStatus FROM Win32_EncryptableVolume WHERE DriveLetter='" + drive + "'" : null;
    private static object? ReadBitLocker()
    {
        var drive = (Path.GetPathRoot(Environment.SystemDirectory) ?? "").TrimEnd('\\');
        var query = VolumeQuery(drive);
        if (query is null) return null;
        using var search = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\CIMV2\Security\MicrosoftVolumeEncryption"),
            new ObjectQuery(query), new System.Management.EnumerationOptions
            { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        object? result = null; bool seen = false;
        foreach (ManagementObject row in rows)
        {
            using (row) { if (seen) return null; seen = true; result = row["ProtectionStatus"]; }
        }
        return result;
    }
    internal static async Task<SecuritySample> CollectAsync(CancellationToken closing, Action<SecuritySourceTiming[]>? observe = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var elapsed = Stopwatch.StartNew();
        var work = Task.Run(() => Observe(ReadWsc, () => BitLockerBackoff.Read(ReadBitLocker, token), token, () => elapsed.ElapsedMilliseconds), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try
        {
            var observation = await work.WaitAsync(token);
            token.ThrowIfCancellationRequested();
            observe?.Invoke(observation.Timings);
            return observation.Sample;
        }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da coleta de segurança."); }
    }
    internal static EnvironmentDiagnosis Evaluate(SecuritySample s)
    {
        EnvironmentFinding Provider(string id, string title, int? health) => health switch
        {
            0 => new(id, title, "saudavel", "Bom (WSC)", "A Central de Segurança informa estado bom nesta categoria; não comprova proteção integral."),
            2 => new(id, title, "atencao", "Ruim (WSC)", "Revise o estado na Segurança do Windows e a política corporativa; não altere proteções automaticamente."),
            3 => new(id, title, "atencao", "Suspenso (WSC)", "Confirme o motivo da suspensão com o administrador; não altere a política."),
            _ => new(id, title, "desconhecido", null, "A Central de Segurança não confirmou o estado desta categoria; consulte o administrador.")
        };
        var items = new[] {
            Provider("SEC-002", "Antivírus — Central de Segurança", s.Antivirus),
            Provider("SEC-003", "Firewall — Central de Segurança", s.Firewall),
            new EnvironmentFinding("SEC-004", "BitLocker — proteção do volume do sistema", s.BitLocker is null ? "desconhecido" : s.BitLocker.Value ? "saudavel" : "atencao",
                s.BitLocker is null ? null : s.BitLocker.Value ? "Proteção ativa" : "Proteção inativa",
                s.BitLocker is null ? s.BitLockerReason switch
                {
                    "acesso_negado" => "Acesso negado pelo Windows. Estado desconhecido; nova tentativa após 15 minutos em novo ciclo ou ao reabrir o aplicativo. Não presuma falta de criptografia.",
                    "adiada_acesso_negado" => "Consulta adiada após acesso negado nesta sessão. Estado desconhecido; nova tentativa após 15 minutos da negativa em novo ciclo ou ao reabrir o aplicativo.",
                    _ => "Consulta indisponível, sem permissão ou estado não confirmado. Não presuma falta de criptografia."
                } :
                s.BitLocker.Value ? "Proteção informada para o volume do sistema nesta amostra; não avalia outros volumes nem custódia de chaves." :
                "Revise com o administrador: proteção inativa pode indicar suspensão ou criptografia incompleta. Não altere o BitLocker.")
        };
        var unknown = items.Count(x => x.Estado == "desconhecido");
        return new(1, s.ColetaUtc, unknown == 0 ? "completa" : unknown == items.Length ? "indisponivel" : "parcial", items);
    }
}
