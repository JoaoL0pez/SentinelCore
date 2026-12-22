"""UPD-01A/B: preview stays offline and release discovery is not an installer."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'

class UpdatePreviewTests(unittest.TestCase):
    def test_preview_no_external_io_or_execution(self):
        sources = [(D / name).read_text(encoding='utf-8') for name in ('UpdateCatalogue.cs','UpdateWindow.cs','UpdateCheckUi.cs')]
        for source in sources:
            for forbidden in ('HttpClient', 'WebClient', 'Process.Start', 'File.', 'Directory.', 'Registry.', 'https://', 'Authorization', 'DownloadFile'):
                self.assertNotIn(forbidden, source)
        self.assertIn('verificação somente leitura', sources[1])
        self.assertIn('Nenhum arquivo será baixado', sources[1])
        self.assertIn('versão disponível é desconhecida', sources[1])

    def test_fixed_native_action_and_plain_text(self):
        actions = (D/'PageActions.cs').read_text(encoding='utf-8')
        self.assertIn('updates = available && !refreshBlocked', actions)
        self.assertIn('RunMonitorModal(() => new UpdateWindow(this, updateDark).ShowDialog());', actions)
        window = (D/'UpdateWindow.cs').read_text(encoding='utf-8')
        self.assertIn('IsReadOnly = true', window)
        self.assertIn('!SystemParameters.HighContrast', window)
        self.assertIn('stable.Checked', window)
        self.assertIn('beta.Checked', window)
