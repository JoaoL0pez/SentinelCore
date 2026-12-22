"""Static separation and restricted fixture catalogue; Windows must execute native cases."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]

class IdentityFixtureBoundaries(unittest.TestCase):
    def test_only_test_executable_has_fixture(self):
        for path in (ROOT / 'desktop/SentinelCore.Desktop').glob('*.cs'):
            self.assertNotIn('MaintenanceIdentityTests', path.read_text(encoding='utf-8-sig'))
        self.assertIn('MaintenanceIdentityTests.Run()', (ROOT/'desktop/SentinelCore.ReadTests/Program.cs').read_text(encoding='utf-8-sig'))
        self.assertFalse((ROOT/'desktop/SentinelCore.Desktop/MaintenanceIdentityTests.cs').exists())

    def test_native_metadata_only_and_fixture_cleanup(self):
        text = (ROOT/'desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('ReadAttributes', 'OpenExisting', 'OpenReparsePoint', 'GetFileInformationByHandle', 'GetFinalPathNameByHandleW', 'info.Links != 1', '"NTFS"', 'Directory.CreateTempSubdirectory', 'FileMode.CreateNew', 'slot is not', 'handles[i].Handle.Dispose()'):
            self.assertIn(marker, text)
        for marker in ('SetFileInformationByHandle', 'DeleteFileW', 'Directory.Delete(root, true)', 'SearchOption.AllDirectories', 'Process.Start'):
            self.assertNotIn(marker, text)
