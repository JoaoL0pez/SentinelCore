"""Static isolation checks; not a substitute for Windows fixture tests."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'

class ExpandedMaintenanceBoundaries(unittest.TestCase):
    def test_rehearsal_has_no_runtime_callers_or_io(self):
        for p in D.glob('*.cs'):
            text = p.read_text(encoding='utf-8-sig')
            if p.name == 'MaintenanceExecutionLab.cs':
                for marker in ('File.', 'Directory.', 'FileStream', 'Process.', 'Registry.', 'HttpClient', 'Action<', 'Func<'):
                    self.assertNotIn(marker, text)
            else:
                self.assertNotIn('MaintenanceExecutionLab', text)

    def test_expansion_is_opt_in_and_budget_shared(self):
        collector = (D/'MaintenanceRead.cs').read_text(encoding='utf-8')
        window = (D/'MaintenanceWindow.cs').read_text(encoding='utf-8')
        for marker in ('bool includeSubfolders = false', 'int depth = 0', 'entries.Count == limit', 'Scan(descend, level + 1)', 'level < depth', 'EvidenceMarkers', '(attributes & ExcludedAttributes) == 0'):
            self.assertIn(marker, collector)
        self.assertIn('expanded.IsEnabled = analyze.IsEnabled', window)
        self.assertIn('expanded.Unchecked += SelectionChanged', window)
