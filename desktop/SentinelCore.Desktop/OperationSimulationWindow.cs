using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SentinelCore.Core;

namespace SentinelCore.Desktop;

// Native, explicitly fictional lab. No real operation may be selected or invoked.
internal sealed class OperationSimulationWindow : Window
{
    private readonly OperationSimulation simulation = new();
    private readonly ComboBox operations = new() { Margin = new Thickness(0, 6, 0, 12) };
    private readonly ComboBox scenarios = new() { Margin = new Thickness(0, 6, 0, 12) };
    private readonly Button run = new() { Content = "Simular cenário fictício", IsEnabled = false, Padding = new Thickness(12, 6, 12, 6) };
    private readonly TextBlock output = new() { Text = "Nenhum cenário simulado.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock history = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private bool closed;
    private sealed record Choice<T>(T Value, string Label) { public override string ToString() => Label; }

    internal OperationSimulationWindow(Window owner)
    {
        Owner = owner; Title = "SentinelCore · Laboratório fictício de operações";
        Width = 620; Height = 570; MinWidth = 440; MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
        Label("SIMULAÇÃO EXCLUSIVA · nenhuma operação real, elevação, credencial, autorização Windows ou alteração será realizada.");
        Label("As identidades, aprovações e o tempo são fictícios. O resultado não comprova autorização nem reparo real. A auditoria existe somente nesta janela, em memória.");
        Label("Operação ilustrativa");
        operations.Items.Add(new Choice<LabOperation>(LabOperation.RestartSpooler, "Reinício do spooler (fictício)"));
        operations.Items.Add(new Choice<LabOperation>(LabOperation.UpdateDefender, "Atualização do Defender (fictícia)"));
        panel.Children.Add(operations);
        Label("Cenário de laboratório");
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.Approved, "Aprovação fictícia completa"));
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.NoApproval, "Sem aprovação fictícia"));
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.PolicyDenied, "Política fictícia nega"));
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.Expired, "Concessão fictícia expirada"));
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.Revoked, "Concessão fictícia revogada"));
        scenarios.Items.Add(new Choice<SimulationScenario>(SimulationScenario.Replay, "Segunda tentativa com a mesma concessão"));
        panel.Children.Add(scenarios); panel.Children.Add(run); panel.Children.Add(output); panel.Children.Add(history);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, SentinelTheme.CurrentDark);
        operations.SelectionChanged += (_, _) => UpdateButton();
        scenarios.SelectionChanged += (_, _) => UpdateButton();
        run.Click += (_, _) => RunScenario();
    }

    private void UpdateButton() => run.IsEnabled = !closed && !simulation.Snapshot().Closed && operations.SelectedItem is Choice<LabOperation> && scenarios.SelectedItem is Choice<SimulationScenario>;
    private void RunScenario()
    {
        if (closed || !run.IsEnabled || operations.SelectedItem is not Choice<LabOperation> operation || scenarios.SelectedItem is not Choice<SimulationScenario> scenario) return;
        var result = simulation.Run(operation.Value, scenario.Value);
        output.Text = (result.Decision == LabDecision.Simulated ? "Resultado: fluxo fictício simulado; nenhum reparo executado." : "Resultado: negado no laboratório; nenhuma operação executada.")
            + (result.FirstUse == LabDecision.Simulated ? " Primeira utilização simulada, repetição recusada." : "");
        var snapshot = result.Audit;
        history.Text = $"Auditoria fictícia em memória: {snapshot.Events.Count} registros · {snapshot.UnrecordedAttempts} tentativas sem registro."
            + (snapshot.Closed ? " Instância encerrada; nenhuma nova concessão." : "")
            + "\n" + string.Join("\n", snapshot.Events.Select(x => $"{x.Sequence:000} · {x.Operation} · {x.Action} · {x.Outcome}"));
        UpdateButton();
    }
    protected override void OnClosed(EventArgs e)
    { closed = true; simulation.Close(); base.OnClosed(e); }
}
