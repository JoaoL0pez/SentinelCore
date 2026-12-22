import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop' / 'SentinelCore.Desktop'

class FileIntegrityContractTests(unittest.TestCase):
    def setUp(self):
        self.reader = (D/'FileIntegrity.cs').read_text(encoding='utf-8')
        self.window = (D/'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        self.bridge = (D/'PageActions.cs').read_text(encoding='utf-8')

    def test_native_modal_only_and_monitor_guard(self):
        self.assertIn('case "\\"integrity\\"" when !refreshBlocked:', self.bridge)
        self.assertIn('RunMonitorModal(() => new FileIntegrityWindow(this, closing.Token, dark).ShowDialog());', self.bridge)
        self.assertNotIn('FileIntegrity.ReadLocal', self.bridge)
        self.assertNotIn('FileIntegrity', (D/'MainWindow.xaml.cs').read_text(encoding='utf-8'))

    def test_explicit_input_bounded_and_read_only(self):
        for mark in ('MaxBytes = 64 * 1024 * 1024','MaxSignatureBytes = 16 * 1024 * 1024','DriveType.Fixed','FileAttributes.ReparsePoint','FileAttributes.Offline','FileMode.Open, FileAccess.Read, FileShare.Read','stream.Length != length','token.ThrowIfCancellationRequested()'):
            self.assertIn(mark, self.reader)
        for mark in ('File.Write','File.Delete','Process.Start','HttpClient','Directory.GetFiles'):
            self.assertNotIn(mark, self.reader+self.window)

    def test_cancel_waits_for_worker_and_no_stale_result(self):
        self.assertIn('request.CancelAfter(TimeSpan.FromSeconds(20))', self.window)
        self.assertIn('await Task.Run(', self.window)
        self.assertIn('request.Token.ThrowIfCancellationRequested();', self.window)
        self.assertIn('active.Cancel(); e.Cancel = true;', self.window)
        self.assertIn('output.Text = "Resultado indisponível.";', self.window)
        self.assertNotIn('Task.WhenAny', self.window)

    def test_progress_is_bounded_to_current_worker(self):
        for mark in ('Action<int>? progress', 'new byte[65536]', 'if (percent > lastPercent)', 'progress?.Invoke(0)', 'if (length == 0) progress?.Invoke(100)', 'length > MaxSignatureBytes'):
            self.assertIn(mark, self.reader)
        for mark in ('active != request || request.IsCancellationRequested', 'progress.Report', 'Bytes lidos; finalizando verificações', 'progressBar.Visibility = progressLabel.Visibility = Visibility.Collapsed'):
            self.assertIn(mark, self.window)

    def test_no_history_or_renderer_publication(self):
        for mark in ('PostWebMessage','JsonSerializer','PortableHistory','ReadReport','localStorage','File.Write'):
            self.assertNotIn(mark, self.reader+self.window)
        self.assertIn('Não é veredito de segurança.', self.window)
        self.assertIn('Resultado somente na janela nativa.', (D/'dashboard.html').read_text(encoding='utf-8'))

if __name__ == '__main__': unittest.main()
