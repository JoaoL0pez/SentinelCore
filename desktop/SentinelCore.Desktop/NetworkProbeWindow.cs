using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

// Native user gesture; no WebView messages, no administrator action, no background probes.
internal sealed class NetworkProbeWindow : Window
{
    private readonly CancellationTokenSource lifetime;
    private readonly TextBox target = new() { MaxLength = 253, MinWidth = 220, Margin = new Thickness(0, 6, 0, 6) };
    private readonly Button gateway = new() { Content = "Testar gateway IPv4", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 6, 0, 6) };
    private readonly Button dns = new() { Content = "Testar resolução de nome", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 6, 0, 6) };
    private readonly TextBlock output = new() { Text = "Nenhum teste executado.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private bool closed, busy;
    internal NetworkProbeWindow(Window owner, CancellationToken closing)
    {
        lifetime = CancellationTokenSource.CreateLinkedTokenSource(closing);
        Owner = owner; Title = "SentinelCore · Testes ativos de rede"; Width = 570; Height = 460; MinWidth = 440; MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
        Label("Testes sob demanda · podem gerar tráfego na rede corporativa. Execute apenas em destinos autorizados. Não alteram configurações.");
        Label("Gateway: quatro tentativas ICMP, até 1 segundo cada; somente quando houver um gateway IPv4 configurado sem ambiguidade. Ausência de resposta não comprova falha de internet.");
        panel.Children.Add(gateway);
        Label("Nome DNS completo autorizado (ex.: nome.seudominio.local). Sem destino automático. Usa o resolvedor do Windows, inclusive cache; não comprova resposta de um servidor DNS específico.");
        panel.Children.Add(target); panel.Children.Add(dns); panel.Children.Add(output);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, SentinelTheme.CurrentDark);
        gateway.Click += async (_, _) => await Run(async token => {
            var current = await ReadNetworkDetails.CollectAsync(token);
            var ip = NetworkProbe.SelectGateway(current);
            if (ip is null) return "Teste não executado: gateway IPv4 único não verificável na coleta atual.";
            var result = await NetworkProbe.PingGatewayAsync(ip, token);
            string mean = result.MediaMs is double ms ? $"{ms:F1} ms" : "indisponível";
            string loss = result.Erros == 0 ? $"{100.0 * result.SemResposta / result.Tentativas:F0}% sem resposta de sucesso" : "indeterminada (erro de execução)";
            return $"Gateway configurado: {ip}\nTentativas: {result.Tentativas} · respostas: {result.Respostas} · sem sucesso: {result.SemResposta} · erros de execução: {result.Erros}\nLatência média das respostas: {mean}\nPerda aparente na amostra: {loss}\nNão verifica a rota efetiva, outros destinos ou internet.";
        });
        dns.Click += async (_, _) => {
            string? name = NetworkProbe.DnsName(target.Text);
            if (name is null) { output.Text = "Informe um nome DNS completo válido (sem URL ou endereço IP)."; return; }
            await Run(async token => {
                var addresses = await NetworkProbe.ResolveAsync(name, token);
                return addresses.Length == 0 ? "Nenhum endereço retornado pelo resolvedor do Windows." : $"Nome: {name}\nEndereços retornados (até 32): {string.Join(", ", addresses)}\nResultado pode vir de cache; não atesta um servidor específico.";
            });
        };
    }
    private async Task Run(Func<CancellationToken, Task<string>> action)
    {
        if (busy || closed) return;
        busy = true; gateway.IsEnabled = dns.IsEnabled = target.IsEnabled = false;
        output.Text = "Executando teste solicitado…";
        try { var result = await action(lifetime.Token); if (!closed) output.Text = result; }
        catch (OperationCanceledException) { if (!closed) output.Text = "Teste cancelado."; }
        catch (TimeoutException) { if (!closed) output.Text = "Tempo limite atingido; resultado indisponível."; }
        catch (Exception) { if (!closed) output.Text = "Teste não concluído pelo Windows; não comprova indisponibilidade do destino."; }
        finally { busy = false; if (!closed) gateway.IsEnabled = dns.IsEnabled = target.IsEnabled = true; else lifetime.Dispose(); }
    }
    protected override void OnClosed(EventArgs e)
    { closed = true; lifetime.Cancel(); if (!busy) lifetime.Dispose(); base.OnClosed(e); }
}
