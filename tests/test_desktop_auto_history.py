"""DESK-10A: opt-in local archive; contracts, not Windows disk evidence."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'

class AutoHistoryTests(unittest.TestCase):
    def setUp(self):
        self.store = (D/'PortableAutoHistory.cs').read_text()
        self.window = (D/'PortableHistoryWindow.cs').read_text()
        self.host = (D/'MainWindow.xaml.cs').read_text()
        self.actions = (D/'PageActions.cs').read_text()
        self.js = (D/'page_actions.js').read_text()

    def test_consent_and_native_file_selection(self):
        self.assertIn('MessageBoxButton.YesNoCancel', self.window)
        self.assertIn('MessageBoxResult.Cancel', self.window)
        self.assertIn('autoHistory = PortableAutoHistoryFile.Create(dialog.FileName, portableHistory[0])', self.window)
        self.assertIn('autoHistory = PortableAutoHistoryFile.Open(dialog.FileName)', self.window)
        self.assertIn('if (autoHistory is not null) { autoHistory = null;', self.window)

    def test_session_only_no_automatic_path(self):
        self.assertIn('private PortableAutoHistoryFile? autoHistory;', self.window)
        for term in ('Environment.GetFolderPath', 'Registry', 'localStorage', 'Directory.CreateDirectory'):
            self.assertNotIn(term, self.store+self.window+self.js)
        self.assertNotIn('autoHistory = PortableAutoHistoryFile', self.host)

    def test_terminal_only_and_failure_does_not_change_diagnosis(self):
        self.assertEqual(self.host.count('PersistPortableCycle(summary);'), 1)
        self.assertLess(self.host.index('RememberPortableCycle(summary);'), self.host.index('PersistPortableCycle(summary);'))
        self.assertLess(self.host.index('lastCycleTiming = timing.Complete'), self.host.index('PersistPortableCycle(summary);'))
        self.assertIn('if (autoHistory is null || closed || panelFailed) return;', self.window)
        self.assertIn('catch (Exception) { autoHistory = null; autoHistoryFailed = true; }', self.window)

    def test_bounds_order_and_unchanged_before_replace(self):
        self.assertIn('Take(PortableHistory.Limit)', self.store)
        self.assertIn('next.ColetaUtc <= rows[0].ColetaUtc', self.store)
        self.assertIn('rows[i - 1].ColetaUtc <= rows[i].ColetaUtc', self.store)
        self.assertEqual(self.store.count('RequireUnchanged(expected, PortableHistory.ReadBytes(full))'), 2)
        self.assertLess(self.store.rindex('RequireUnchanged(expected, PortableHistory.ReadBytes(full))'), self.store.index('File.Replace(temp, full, null)'))
        self.assertIn('stream.Flush(true)', self.store)
        self.assertIn('FileMode.CreateNew', self.store)
        self.assertIn('PortableHistory.SaveNew(full, [first])', self.store)

    def test_renderer_only_state_and_fixed_intent(self):
        self.assertIn('autoHistoryState = AutoHistoryState', self.actions)
        self.assertIn("['off','active','failed'].includes(state.autoHistoryState)", self.js)
        self.assertIn('native-auto-history-status', self.js)
        self.assertNotIn('dialog.FileName', self.actions)
        self.assertNotIn('setDesktopCycle', self.store+self.window)

    def test_new_pure_cases_linked(self):
        r = D.parent/'SentinelCore.ReadTests'
        self.assertIn('PortableAutoHistoryTests.Run()', (r/'Program.cs').read_text())
        self.assertIn('PortableAutoHistory.cs', (r/'SentinelCore.ReadTests.csproj').read_text())
        self.assertIn('DESK-10A portable auto history: 8 tests passed.', (r/'PortableAutoHistoryTests.cs').read_text())
