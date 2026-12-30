using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// AUD-71: "Protegido" somente com todos os sinais concordantes.
internal static class ProtectionStateTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/12 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        DefenderSnapshot Def(string? modo = "Normal", bool? servico = true, bool? av = true,
            bool? tempoReal = true, bool? adulteracao = true, uint? assinatura = 1,
            uint? rapida = 2, uint? completa = 10, DateTimeOffset? coleta = null) =>
            new(1, coleta ?? now, modo, servico, av, tempoReal, adulteracao,
                "1.0.0.0", assinatura, now, "1.0.0.0", "1.0.0.0", rapida, completa);
        ProtectionState Eval(int? wsc, DefenderSnapshot? def) =>
            ProtectionStateEvaluator.Evaluate(wsc, def, now);

        Check(Eval(0, Def()) == ProtectionState.Protegido
            && ProtectionStateEvaluator.WireName(ProtectionState.Protegido) == "protegido",
            "concordant WSC good and Defender normal active fresh is Protegido");
        Check(Eval(0, Def(tempoReal: false)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(servico: false)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(av: false)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(adulteracao: false)) == ProtectionState.AtencaoNecessaria,
            "adverse Defender flag downgrades WSC good to attention never Protegido");
        Check(Eval(0, Def(assinatura: 8)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(rapida: 15)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(completa: 31)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(assinatura: 7, rapida: 14, completa: 30)) == ProtectionState.Protegido,
            "Defender ages above declared thresholds adverse at threshold concordant");
        Check(Eval(2, Def()) == ProtectionState.AtencaoNecessaria
            && Eval(3, Def()) == ProtectionState.AtencaoNecessaria
            && Eval(2, null) == ProtectionState.AtencaoNecessaria,
            "adverse WSC is attention even with concordant or missing Defender");
        Check(Eval(0, null) == ProtectionState.Desconhecido
            && Eval(null, Def()) == ProtectionState.Desconhecido
            && Eval(1, Def()) == ProtectionState.Desconhecido
            && Eval(99, Def()) == ProtectionState.Desconhecido,
            "missing Defender or unknown WSC is explicit unknown never Protegido");
        Check(Eval(0, Def(tempoReal: null)) == ProtectionState.Desconhecido
            && Eval(0, Def(assinatura: null)) == ProtectionState.Desconhecido
            && Eval(0, Def(modo: null)) == ProtectionState.Desconhecido
            && Eval(0, Def(modo: "Desconhecido")) == ProtectionState.Desconhecido,
            "unknown Defender flag age or mode is explicit unknown");
        Check(Eval(0, Def(modo: "Passive Mode")) == ProtectionState.Desconhecido
            && Eval(0, Def(modo: "EDR Block Mode", tempoReal: false)) == ProtectionState.Desconhecido
            && Eval(0, Def(modo: "SxS Passive Mode")) == ProtectionState.Desconhecido,
            "passive Defender unconfirmed principal is unknown flags not evaluated");
        Check(Eval(0, Def(coleta: now.AddMinutes(-6))) == ProtectionState.Desconhecido
            && Eval(0, Def(coleta: now.AddMinutes(1))) == ProtectionState.Desconhecido
            && Eval(0, Def(coleta: now.AddMinutes(-5))) == ProtectionState.Protegido,
            "stale or future Defender snapshot unknown boundary fresh concordant");
        Check(Eval(null, Def(tempoReal: false)) == ProtectionState.AtencaoNecessaria
            && Eval(0, Def(tempoReal: false, assinatura: null)) == ProtectionState.AtencaoNecessaria,
            "known adverse wins over unknown still never Protegido");
        Check(ProtectionStateEvaluator.WireName(ProtectionState.AtencaoNecessaria) == "atencao"
            && ProtectionStateEvaluator.WireName(ProtectionState.Desconhecido) == "desconhecido",
            "closed wire names for renderer display only");
        // Varredura exaustiva: nenhum caminho com sinal adverso ou
        // desconhecido produz Protegido.
        bool exhaustive = true;
        foreach (int? wsc in new int?[] { null, 0, 1, 2, 3, 99 })
        foreach (string? modo in new string?[] { null, "Normal", "Passive Mode", "Outro" })
        foreach (bool? flag in new bool?[] { null, true, false })
        foreach (uint? idade in new uint?[] { null, 1, 99 })
        {
            var state = Eval(wsc, Def(modo: modo, tempoReal: flag, assinatura: idade));
            bool concordant = wsc == 0 && modo == "Normal" && flag == true && idade == 1;
            if ((state == ProtectionState.Protegido) != concordant) exhaustive = false;
        }
        Check(exhaustive, "exhaustive sweep Protegido only when every signal agrees");
        Check(Eval(0, Def()) == ProtectionState.Protegido
            && Eval(0, Def(tempoReal: false)) != ProtectionState.Protegido,
            "regression WSC good alone no longer shows Protegido");
        Console.WriteLine("DESK-71 protection state defender concordance: 12 tests passed.");
    }
}
