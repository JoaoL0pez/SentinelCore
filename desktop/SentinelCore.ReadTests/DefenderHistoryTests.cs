using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class DefenderHistoryTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/20 {label}");
        }
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        string Cim(DateTimeOffset at) => at.UtcDateTime.ToString("yyyyMMddHHmmss.ffffff") + "+000";
        Dictionary<string, object?> Detection(long id = 7, DateTimeOffset? at = null,
            byte status = 3, byte action = 2, bool? success = true) => new()
            {
                ["ThreatID"] = id,
                ["InitialDetectionTime"] = Cim(at ?? now.AddDays(-1)),
                ["ThreatStatusID"] = status,
                ["CleaningActionID"] = action,
                ["ActionSuccess"] = success,
                ["Resources"] = @"file:_C:\Users\pessoa\arquivo.txt",
                ["DomainUser"] = @"DOMINIO\pessoa",
                ["ProcessName"] = @"C:\pessoa\processo.exe"
            };
        Dictionary<string, object?> Threat(long id = 7, string name = "Trojan:Win32/Exemplo",
            byte severity = 3) => new()
            { ["ThreatID"] = id, ["ThreatName"] = name, ["SeverityID"] = severity };
        DefenderHistorySnapshot Run(Dictionary<string, object?>[]? detections,
            Dictionary<string, object?>[]? threats = null, string? mode = "Normal") =>
            ReadDefenderHistory.Collect(() => detections,
                () => threats ?? [Threat()], mode, now, CancellationToken.None);

        var good = Run([Detection()]);
        Check(good.FonteEstado == "consultada" && good.Itens.Length == 1
            && good.Itens[0] is { NomeAmeaca: "Trojan:Win32/Exemplo", Severidade: "alta",
                Estado: "quarentena", AcaoDefender: "quarentena", AcaoSucesso: true }
            && good.InicioUtc == now.AddDays(-30) && !good.Truncado,
            "history minimized projection name severity state action");
        Check(!ReadDefenderHistory.DetectionQuery.Contains("Resources")
            && !ReadDefenderHistory.DetectionQuery.Contains("DomainUser")
            && !ReadDefenderHistory.DetectionQuery.Contains("ProcessName")
            && !ReadDefenderHistory.ThreatQuery.Contains("Resources")
            && ReadDefenderHistory.DetectionQuery.Contains("MSFT_MpThreatDetection")
            && ReadDefenderHistory.ThreatQuery.Contains("MSFT_MpThreat"),
            "fixed documented source no personal path user process fields");
        var empty = Run([]);
        Check(empty.FonteEstado == "consultada" && empty.Itens.Length == 0 && empty.Motivo is null,
            "empty consulted history is window fact not clean verdict");
        var window = Run([Detection(at: now.AddDays(-31)), Detection(at: now.AddDays(-30))]);
        Check(window.Itens.Length == 1 && window.Itens[0].HorarioUtc == now.AddDays(-30),
            "closed thirty day window boundary kept older excluded");
        var many = Run(Enumerable.Range(0, ReadDefenderHistory.Limit + 1)
            .Select(i => Detection(at: now.AddMinutes(-i))).ToArray());
        Check(many.Itens.Length == ReadDefenderHistory.Limit && many.Truncado
            && many.FonteEstado == "parcial" && many.Motivo == "limite-de-itens"
            && many.Itens[0].HorarioUtc == now,
            "limit fifty explicit truncation newest first");
        var passive = Run([Detection()], mode: "Passive Mode");
        Check(passive.FonteEstado == "indisponivel"
            && passive.Motivo == "defender-passivo-antivirus-terceiros" && passive.Itens.Length == 0,
            "third party passive defender unavailable never no threats");
        var unknownMode = Run([Detection()], mode: null);
        Check(unknownMode.FonteEstado == "indisponivel"
            && unknownMode.Motivo == "modo-defender-desconhecido",
            "unknown defender mode unavailable honest");
        var denied = ReadDefenderHistory.Collect(
            () => throw new UnauthorizedAccessException(), () => [Threat()],
            "Normal", now, CancellationToken.None);
        Check(denied.FonteEstado == "indisponivel"
            && denied.Motivo == "acesso-negado-elevacao-nao-solicitada",
            "denied source unavailable elevation never requested");
        var missing = Run(null);
        Check(missing.FonteEstado == "indisponivel" && missing.Motivo == "fonte-indisponivel",
            "missing source unavailable not empty history");
        var partial = Run([Detection(), new Dictionary<string, object?> { ["ThreatID"] = 7L }]);
        Check(partial.FonteEstado == "parcial" && partial.Itens.Length == 1,
            "invalid row partial explicit valid row kept");
        var noCatalog = Run([Detection()], threats: []);
        Check(noCatalog.FonteEstado == "parcial"
            && noCatalog.Itens[0] is { NomeAmeaca: null, Severidade: "desconhecida" },
            "missing catalog identity partial name severity unknown not invented");
        var duplicateCatalog = Run([Detection()],
            threats: [Threat(), Threat(name: "Trojan:Win32/Outro", severity: 4)]);
        Check(duplicateCatalog.FonteEstado == "parcial"
            && duplicateCatalog.Itens[0] is { NomeAmeaca: "Trojan:Win32/Exemplo", Severidade: "alta" },
            "duplicate catalog identity divergent partial first kept not last wins");
        var pathName = Run([Detection()], threats: [Threat(name: @"C:\Users\pessoa\ameaca")]);
        Check(pathName.Itens[0].NomeAmeaca is null,
            "path like threat name dropped minimized");
        var enums = Run([Detection(status: 103, action: 6, success: false),
            Detection(status: 200, action: 9, success: null, at: now.AddDays(-2))]);
        Check(enums.Itens[0] is { Estado: "falha-remocao", AcaoDefender: "desconhecida", AcaoSucesso: false }
            && enums.Itens[1] is { Estado: "desconhecido", AcaoDefender: "desconhecida", AcaoSucesso: null },
            "closed state enum ambiguous action never guessed");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        bool invoked = false, stopped = false;
        try
        {
            ReadDefenderHistory.Collect(() => { invoked = true; return []; },
                () => [], "Normal", now, cancelled.Token);
        }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !invoked, "cancellation before query cooperative");
        var integral = Run([new Dictionary<string, object?>
            {
                ["ThreatID"] = 7, ["InitialDetectionTime"] = Cim(now.AddDays(-1)),
                ["ThreatStatusID"] = 3, ["CleaningActionID"] = 2u, ["ActionSuccess"] = true
            }], threats: [new Dictionary<string, object?>
            { ["ThreatID"] = 7UL, ["ThreatName"] = "Trojan:Win32/Exemplo", ["SeverityID"] = 3 }]);
        Check(integral.FonteEstado == "consultada"
            && integral.Itens[0].NomeAmeaca == "Trojan:Win32/Exemplo",
            "integral widths accepted valid family slash name kept not path");
        var incomplete = Run([Detection()], threats: [Threat(name: @"C:\Users\pessoa\ameaca", severity: 9)]);
        Check(incomplete.FonteEstado == "parcial"
            && incomplete.Motivo == "identidade-ameaca-incompleta-ou-ambigua"
            && incomplete.Itens[0] is { NomeAmeaca: null, Severidade: "desconhecida" },
            "incomplete catalog identity partial declared name severity not invented");
        var future = Run([Detection(at: now.AddHours(1)), Detection(status: 200, action: 9, success: null)]);
        Check(future.FonteEstado == "parcial" && future.Itens.Length == 1
            && future.Itens[0].Estado == "desconhecido",
            "future row excluded unknown fields partial never consulted");
        var slashPath = Run([Detection()],
            threats: [Threat(name: "C:/Users/pessoa/ameaca")]);
        var bangName = Run([Detection()],
            threats: [Threat(name: "Trojan:Win32/Exemplo.B!ml")]);
        Check(slashPath.FonteEstado == "parcial"
            && slashPath.Itens[0].NomeAmeaca is null
            && bangName.FonteEstado == "consultada"
            && bangName.Itens[0].NomeAmeaca == "Trojan:Win32/Exemplo.B!ml",
            "slash path name dropped strict family format bang suffix kept");
        var duplicateDetection = Run([Detection(), Detection()]);
        Check(duplicateDetection.FonteEstado == "parcial"
            && duplicateDetection.Itens.Length == 1,
            "duplicate detection row partial single item not inflated");
        Console.WriteLine("DESK-17B defender detection history: 20 tests passed.");
    }
}
