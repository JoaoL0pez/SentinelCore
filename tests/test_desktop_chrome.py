"""DESK-06D2 static chrome contracts; real DWM and WPF rendering require Windows."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path


class DesktopChromeTests(unittest.TestCase):
    project = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'
    ns = {'w': 'http://schemas.microsoft.com/winfx/2006/xaml/presentation'}
    xname = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'

    def setUp(self):
        self.window = ET.parse(self.project / 'MainWindow.xaml').getroot()
        self.source = (self.project / 'WindowAppearance.cs').read_text(encoding='utf-8')
        self.host = (self.project / 'MainWindow.xaml.cs').read_text(encoding='utf-8')

    def test_native_window_chrome_is_preserved(self):
        self.assertNotIn('WindowStyle', self.window.attrib)
        self.assertNotIn('AllowsTransparency', self.window.attrib)
        self.assertNotIn('WindowChrome', ET.tostring(self.window, encoding='unicode'))
        self.assertNotIn('DragMove', self.source)
        self.assertIn('new WindowInteropHelper(this).Handle', self.source)

    def test_documented_attributes_and_colorref(self):
        self.assertIn('CaptionColor = 36, CaptionTextColor = 37', self.source)
        self.assertIn('BrandCaptionColor = 0x003F2C10', self.source)
        self.assertIn('BrandCaptionText = 0x00FFFAF0', self.source)
        toolbar = next(x for x in self.window.iter() if x.get(self.xname) == 'Toolbar')
        self.assertEqual(toolbar.get('Background'), '#102C3F')

    def test_compatibility_guard_and_fallback(self):
        self.assertIn('OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)', self.source)
        self.assertIn('SystemDefaultColor = 0xFFFFFFFF', self.source)
        self.assertIn('bgResult < 0 || textResult < 0', self.source)
        self.assertIn('ref reset', self.source)
        self.assertIn('catch (DllNotFoundException)', self.source)
        self.assertIn('catch (EntryPointNotFoundException)', self.source)

    def test_button_visual_states_and_native_gestures(self):
        style = self.window.find('.//w:Style', self.ns)
        self.assertIsNotNone(style)
        triggers = style.findall('.//w:Trigger', self.ns)
        self.assertEqual({(x.get('Property'), x.get('Value')) for x in triggers},
                         {('IsMouseOver', 'True'), ('IsPressed', 'True'),
                          ('IsKeyboardFocused', 'True'), ('IsEnabled', 'False')})
        buttons = self.window.findall('.//w:Button', self.ns)
        self.assertEqual({b.get(self.xname): b.get('Click') for b in buttons}, {
            'NetworkToolsButton': 'OnNetworkToolsClick', 'ExportReportButton': 'OnExportReportClick',
            'OperationLabButton': 'OnOperationLabClick', 'RefreshButton': 'OnRefreshClick', 'MonitorButton': 'OnMonitorClick', 'HistoryButton': 'OnHistoryClick'})
        self.assertTrue(all(b.get('IsEnabled') == 'False' and b.get('Style') == '{StaticResource ToolbarButtonStyle}' for b in buttons))

    def test_high_contrast_and_lifecycle(self):
        self.assertIn('SystemParameters.HighContrast', self.source)
        self.assertIn('highContrast ? SystemDefaultColor', self.source)
        self.assertIn('button.ClearValue(StyleProperty)', self.source)
        self.assertIn('SystemColors.ControlTextBrushKey', self.source)
        self.assertIn('StaticPropertyChanged += OnAppearanceChanged', self.source)
        self.assertIn('StaticPropertyChanged -= OnAppearanceChanged', self.host)
        self.assertIn('if (closed) return;', self.source)
        self.assertIn('PreparePageActions(core);', self.host)


if __name__ == '__main__':
    unittest.main()
