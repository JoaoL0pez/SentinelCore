using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;

namespace SentinelCore.Desktop;

// DESK-68 / ARC-005 (AUD-15): a janela principal e instancia unica por
// sessao do usuario. Duas janelas operando ao mesmo tempo sobre a mesma
// quarentena, backup e historico geravam corrida e estado divergente.
// A segunda abertura nao cria janela: sinaliza a instancia existente
// para vir para a frente e encerra. Helpers elevados, tarefas
// agendadas, agente de tempo real e a janela de analise (--analisar)
// nao passam por esta guarda: sao processos de proposito distinto e
// bloquear a analise pedida pelo menu de contexto perderia a pasta.
//
// O sinal de ativacao nao carrega dado nenhum: um processo do mesmo
// usuario na mesma sessao pode, no maximo, trazer a janela para a
// frente. Nada e autorizado por ele.
internal sealed class SingleInstanceGuard : IDisposable
{
    internal const string ProductionMutexName = @"Local\SentinelCore-UI-v1";
    internal const string ProductionEventName = @"Local\SentinelCore-UI-v1-ativar";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activate;
    private readonly Thread _listener;
    private volatile bool _disposed;
    internal bool IsActive { get; }

    private SingleInstanceGuard(Mutex mutex, EventWaitHandle activate, Action onActivate,
        bool isActive = true)
    {
        IsActive = isActive;
        _mutex = mutex;
        _activate = activate;
        _listener = new Thread(() =>
        {
            while (!_disposed)
            {
                try { _activate.WaitOne(); }
                catch (ObjectDisposedException) { return; }
                if (_disposed) return;
                try { onActivate(); }
                catch { /* trazer para a frente nunca derruba o app */ }
            }
        })
        { IsBackground = true, Name = "SentinelCore-InstanciaUnica" };
        _listener.Start();
    }

    // Devolve a guarda se esta e a primeira instancia; null se ja ha
    // uma janela principal nesta sessao (nesse caso sinaliza a
    // existente). Falha ao criar os objetos nomeados nao pode impedir
    // o app de abrir: devolve guarda inerte declarada por IsActive.
    internal static SingleInstanceGuard? TryAcquire(
        Action onActivate,
        string mutexName = ProductionMutexName,
        string eventName = ProductionEventName)
    {
        Mutex? mutex = null;
        EventWaitHandle? activate = null;
        try
        {
            activate = new EventWaitHandle(false, EventResetMode.AutoReset, eventName);
            mutex = new Mutex(false, mutexName);
            bool acquired;
            try { acquired = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired)
            {
                try { activate.Set(); } catch { /* janela existente segue */ }
                activate.Dispose();
                mutex.Dispose();
                return null;
            }
            return new SingleInstanceGuard(mutex, activate, onActivate);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or WaitHandleCannotBeOpenedException or ArgumentException)
        {
            // Sem guarda o app abre como antes; nunca brick por mutex.
            try { activate?.Dispose(); } catch { }
            try { mutex?.Dispose(); } catch { }
            return new SingleInstanceGuard(
                new Mutex(false), new EventWaitHandle(false, EventResetMode.AutoReset),
                () => { }, isActive: false);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _activate.Set(); } catch { }
        try { _listener.Join(TimeSpan.FromSeconds(2)); } catch { }
        try { _mutex.ReleaseMutex(); } catch { /* ja liberado/abandonado */ }
        _activate.Dispose();
        _mutex.Dispose();
    }
}

// Escrita atomica de texto pequeno (configuracao, ancora, exclusoes):
// temporario com nome imprevisivel no mesmo diretorio, criado com
// CREATE_NEW (nunca segue nem sobrescreve arquivo plantado com nome
// fixo "destino.tmp"), flush em disco e move por cima. Duas escritas
// concorrentes usam temporarios distintos; o destino final e sempre
// um conteudo inteiro, nunca mistura. Falha remove o temporario.
internal static class AtomicTextFile
{
    // Escritas concorrentes no mesmo destino: o move por cima no
    // Windows recusa com acesso negado se outro move esta em curso.
    // Trava por caminho dentro do processo serializa os escritores
    // daqui; a repeticao curta cobre outro processo (helper/agendado).
    private static readonly ConcurrentDictionary<string, object> Gates =
        new(StringComparer.OrdinalIgnoreCase);

    internal static void WriteAllText(string path, string text, Encoding? encoding = null)
    {
        var fullPath = Path.GetFullPath(path);
        lock (Gates.GetOrAdd(fullPath, static _ => new object()))
        {
            WriteLocked(fullPath, text, encoding);
        }
    }

    private static void WriteLocked(string path, string text, Encoding? encoding)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory,
            ".sentinelcore-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew,
                FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, encoding ?? new UTF8Encoding(false)))
            {
                writer.Write(text);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(temp, path, overwrite: true);
                    return;
                }
                catch (Exception ex) when (attempt < 20
                    && ex is IOException or UnauthorizedAccessException)
                {
                    Thread.Sleep(25);
                }
            }
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            throw;
        }
    }
}
