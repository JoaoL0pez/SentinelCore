"""DESK-06E static startup contracts; Windows motion and accessibility need real acceptance."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path


class DesktopStartupTests(unittest.TestCase):
    project = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'
    ns = '{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'
    name = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'

    def setUp(self):
        self.window = ET.parse(self.project / 'MainWindow.xaml').getroot()
        self.nodes = {x.get(self.name): x for x in self.window.iter() if x.get(self.name)}
        self.host = (self.project / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.source = (self.project / 'StartupVisual.cs').read_text(encoding='utf-8')
        self.chrome = (self.project / 'WindowAppearance.cs').read_text(encoding='utf-8')

    def test_initial_surface_is_local_and_not_interactive(self):
        self.assertEqual(self.nodes['Panel'].get('Visibility'), 'Hidden')
        self.assertEqual(self.nodes['Notice'].get('Visibility'), 'Collapsed')
        splash = self.nodes['StartupSurface']
        self.assertEqual(splash.get('IsHitTestVisible'), 'False')
        self.assertEqual(self.nodes['StartupName'].get('Text'), 'SentinelCore')
        self.assertFalse(splash.findall('.//' + self.ns + 'Button'))

    def test_logo_geometry_and_palette_match_approved_source(self):
        # Splash orbital simplificada: hexagono/cubo/diamante na grade 64,
        # paleta da identidade aprovada (ciano/turquesa), sem escudo antigo.
        svg = (self.project / 'Assets/sentinelcore.svg').read_text(
            encoding='utf-8').lower()
        for name in ('StartupUpper', 'StartupLower', 'StartupCore'):
            node = self.nodes[name]
            self.assertTrue(node.get('Data'))
            self.assertIn(node.get('Fill').lower(), svg)
        self.assertEqual(self.nodes['StartupCore'].get('Fill'), '#17DCBF')

    def test_startup_is_nonblocking_and_finite(self):
        self.assertLess(self.host.index('StartStartupVisual();'), self.host.index('CoreWebView2Environment.CreateAsync'))
        self.assertIn('FillBehavior.Stop', self.source)
        for forbidden in ('Task.Delay', 'Thread.Sleep', 'DispatcherTimer', 'RepeatBehavior', 'await ', 'Completed +='):
            self.assertNotIn(forbidden, self.source)

    def test_reveal_only_after_existing_ready_gate(self):
        ready = self.host.split('if (ready == "true")')[1]
        self.assertLess(ready.index('FinishStartupVisual();'), ready.index('Panel.Visibility = Visibility.Visible'))
        self.assertLess(ready.index('Panel.Visibility = Visibility.Visible'), ready.index('ReadStatus.CollectAsync'))
        self.assertEqual(self.host.count('Panel.Visibility = Visibility.Visible'), 1)
        self.assertIn('args.NavigationId != initialNavigationId', self.host)

    def test_error_and_close_remove_surface_and_animation(self):
        error = self.host.split('private void ShowError(')[1].split('protected override')[0]
        close = self.host.split('protected override void OnClosed(')[1]
        self.assertIn('FinishStartupVisual();', error)
        self.assertIn('Notice.Visibility = Visibility.Visible', error)
        self.assertIn('Panel.Visibility = Visibility.Hidden', error)
        self.assertIn('FinishStartupVisual();', close)
        self.assertIn('closing.Cancel();', close)
        self.assertIn('if (startupVisualFinished) return;', self.source)
        self.assertIn('part.BeginAnimation(OpacityProperty, null)', self.source)
        self.assertIn('StartupSurface.Visibility = Visibility.Collapsed', self.source)

    def test_accessibility_and_boundary(self):
        self.assertIn('SystemParameters.ClientAreaAnimation', self.source)
        self.assertIn('SystemParameters.HighContrast', self.source)
        self.assertIn('SystemColors.WindowTextBrushKey', self.source)
        self.assertIn('ApplyStartupAppearance();', self.chrome)
        self.assertIn('nameof(SystemParameters.ClientAreaAnimation)', self.chrome)
        for forbidden in ('HttpClient', 'Process.Start', 'DllImport', 'Registry', 'File.', 'ExecuteScriptAsync', 'WebMessageReceived'):
            self.assertNotIn(forbidden, self.source)
        self.assertIn('PreparePageActions(core);', self.host)


if __name__ == '__main__':
    unittest.main()
