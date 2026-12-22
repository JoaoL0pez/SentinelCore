"""Native read-only candidate boundaries; Windows executes C# fixtures separately."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'

class MaintenanceReadBoundaryTests(unittest.TestCase):
    def test_fixed_scope_metadata_only(self):
        text = (D/'MaintenanceRead.cs').read_text(encoding='utf-8')
        for marker in ('SpecialFolder.Windows', 'SpecialFolder.LocalApplicationData', 'SpecialFolderOption.DoNotVerify', 'RecurseSubdirectories = false', 'CheckDirectoryPath(root, token)', 'CheckDirectoryPath(folder, token)', 'ExpandedDepth = 2', 'level < depth', 'depth: includeSubfolders ? ExpandedDepth : 0', 'MinimumAgeDays = 7', 'entries.Count == limit'):
            self.assertIn(marker, text)
        self.assertIn('ex is InvalidDataException or IOException', text)
        self.assertNotIn('OperationCanceledException', text)
        for marker in ('File.Delete', 'Directory.Delete', 'FileStream', 'File.Read', 'File.Write', 'Process.Start', 'Registry.', 'HttpClient', 'SearchOption.AllDirectories'):
            self.assertNotIn(marker, text)

    def test_explicit_native_selection_and_no_automatic_analysis(self):
        text = (D/'MaintenanceWindow.cs').read_text(encoding='utf-8')
        self.assertLess(text.index('analyze.Click += async'), text.index('MaintenanceRead.Collect('))
        for marker in ('source.CancelAfter(TimeSpan.FromSeconds(15))', 'source.Token.ThrowIfCancellationRequested()', 'Closing +=', 'e.Cancel = true', 'output.Text = initial', 'MaintenanceRead.Advice(report)', 'expanded.Checked += SelectionChanged', 'expanded.IsChecked == true'):
            self.assertIn(marker, text)
        for marker in ('File.', 'Directory.', 'Process.Start', 'HttpClient', 'Registry.', 'FileDialog'):
            self.assertNotIn(marker, text)

    def test_native_route_and_no_paths_in_output(self):
        actions = (D/'PageActions.cs').read_text(encoding='utf-8')
        self.assertIn('case "\\"maintenance\\"" when !refreshBlocked:', actions)
        self.assertIn('RunMonitorModal(() => new MaintenanceWindow(this, closing.Token, maintenanceDark, report).ShowDialog());', actions)
        window = (D/'MaintenanceWindow.cs').read_text(encoding='utf-8')
        self.assertNotIn('FullName', window)
        self.assertNotIn('ex.Message', window)
        self.assertNotIn('ScanRoot(', window)
