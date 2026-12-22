"""DESK-08E/F: closed native archive and read-only chart contracts."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'

class ArchiveTests(unittest.TestCase):
    def setUp(self):
        self.archive = (D/'PortableHistory.cs').read_text(encoding='utf-8')
        self.window = (D/'PortableHistoryWindow.cs').read_text(encoding='utf-8')
        self.host = (D/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.js = (D/'dashboard.js').read_text(encoding='utf-8')

    def test_archive_minimized_closed_schema(self):
        schema = self.archive.split('internal sealed record PortableCycle')[1].split('internal static class')[0]
        for term in ('Estacao','Usuario','Dominio','Serial','Path','Secoes'):
            self.assertNotIn(term,schema)
        for term in ('RespectRequiredConstructorParameters = true','JsonUnmappedMemberHandling.Disallow','RejectDuplicates(doc.RootElement)','archive.Schema != 1','c.Schema == 2','c.Conhecidas == c.SemAlerta + c.Atencao + c.Critico'):
            self.assertIn(term,self.archive)

    def test_limits_and_local_path(self):
        for term in ('Limit = 20, MaxBytes = 32768','stream.Length is < 1 or > MaxBytes','stream.ReadExactly(buffer)','DriveType.Fixed','FileAttributes.ReparsePoint','FileAccess.Read','FileMode.CreateNew','overwrite: false','stream.Flush(true)'):
            self.assertIn(term,self.archive)

    def test_explicit_gesture_and_no_direct_host_file_io(self):
        self.assertIn('SaveFileDialog',self.window)
        self.assertIn('OpenFileDialog',self.window)
        self.assertIn('if (dialog.ShowDialog(this) != true) return;',self.window)
        self.assertIn('if (closed || panelFailed || collecting || monitorModal',self.window)
        self.assertNotIn('PortableHistory.SaveNew',self.host)
        self.assertNotIn('PortableHistory.Load',self.host)
        self.assertIn('RememberPortableCycle(summary);',self.host)
        self.assertIn('portableHistory.Count > PortableHistory.Limit',self.window)

    def test_archive_is_separate_from_live_state(self):
        imported=self.js.split('window.setDesktopArchive=function')[1]
        for term in ('sessionHistory.unshift','setDesktopCycle','setDesktopSnapshot','renderRules','report ='):
            self.assertNotIn(term,imported)
        self.assertIn('if(parsed.some(x=>!x))return;',imported)
        self.assertIn('origem e integridade não comprovadas',imported)
        self.assertIn('JsonSerializer.Serialize(archive.Registros)',self.window)
        self.assertIn('PreparePageActions(core);', self.host)

    def test_chart_zero_unknown_and_order(self):
        chart=self.js.split('function renderHistoryChart')[1].split('window.setDesktopArchive')[0]
        self.assertIn('[...rows].reverse()',chart)
        self.assertIn('if(v===null){prev=null;return;}',chart)
        self.assertIn('122-v',chart)
        self.assertIn('if(prev)svg.append',chart)
        self.assertIn('document.createElementNS',chart)
        self.assertNotIn('innerHTML',chart)
        self.assertIn('ordem das coletas, não tempo proporcional',(D/'dashboard.html').read_text(encoding='utf-8'))

    def test_native_suite_is_linked_and_guarded(self):
        root=D.parent/'SentinelCore.ReadTests'
        self.assertIn('PortableHistoryTests.Run()', (root/'Program.cs').read_text())
        self.assertIn('PortableHistory.cs', (root/'SentinelCore.ReadTests.csproj').read_text())
        self.assertIn('DESK-08E portable archive: 8 tests passed.',(root/'PortableHistoryTests.cs').read_text())
