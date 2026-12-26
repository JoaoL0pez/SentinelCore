import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

D = Path(__file__).resolve().parents[1] / 'desktop' / 'SentinelCore.Desktop'

class ApplicationCatalogContractTests(unittest.TestCase):
    def test_native_picker_and_simple_details(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        for value in ('new OpenFileDialog', 'dialog.ShowDialog(this)', 'DereferenceLinks = false', 'IsExpanded = false', 'FileIntegrity.IsLocalPath(dialog.FileName)', 'MessageBoxResult.No', 'ApplicationCatalog.SignatureSummary', 'SystemParameters.HighContrast'):
            self.assertIn(value, w)
        self.assertNotIn('AllowDrop = true', w)

    def test_catalog_modal_access_and_not_renderer_data(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        model = (D / 'ApplicationCatalog.cs').read_text(encoding='utf-8')
        software = (D / 'ReadSoftware.cs').read_text(encoding='utf-8')
        self.assertIn('Loaded += async', w)
        self.assertIn('load.Click += async', w)
        self.assertIn('ReadSoftware.CollectCatalog(request.Token)', w)
        self.assertIn('includeHint ? Read("DisplayIcon") : null', software)
        self.assertIn('DoNotExpandEnvironmentNames', software)
        for mark in ('Process.Start', 'File.Write', 'HttpClient', 'PostWebMessage', 'ExtractIcon', 'ShellExecute', 'Directory.GetFiles'):
            self.assertNotIn(mark, w + model)
        self.assertIn('private ApplicationCatalogEntry[] entries', w)
        self.assertIn('FileIntegrity.IsLocalPath(path)', model)

    def test_shared_guard_and_target_visible(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        for mark in ('if (active is not null || closing.IsCancellationRequested) return;', 'SetBusy(true)', 'active = null; SetBusy(false);', 'path.Text = suggestedPath ?? ""', 'ResetResult()', 'SentinelDialog.Show(this', 'request.Token.ThrowIfCancellationRequested();'):
            self.assertIn(mark, w)
        self.assertEqual(w.count('active = request;'), 2)

    def test_icon_resource_budget_and_no_execution(self):
        icons = (D / 'ApplicationIcons.cs').read_text(encoding='utf-8')
        for value in ('MaxAttempts = 128', 'MaxResourceBytes = 64L', 'TotalResourceBytes = 512L', 'TimeSpan.FromSeconds(5)', 'FileIntegrity.CheckPath', 'ApplicationCatalog.IsWithinIconRoot', 'FileShare.Read', 'ExtractIconExW', 'DestroyIcon(handle)', 'bitmap.Freeze()', 'token.ThrowIfCancellationRequested()'):
            self.assertIn(value, icons)
        for value in ('Process.Start', 'ShellExecute', 'SHGetFileInfo', 'HttpClient', 'File.Write', 'Directory.GetFiles'):
            self.assertNotIn(value, icons)

    def test_app_first_flow_and_manual_alternative(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        for value in ('ApplicationIcons.Collect(snapshot.Entries, request.Token)', 'initialLoadStarted', 'CatalogVisualEntry', 'Analisar aplicativo selecionado', 'Image.SourceProperty', 'Binding("Glyph")', 'technical.Children.Add(path)', 'IsReadOnly = true', 'inspect.IsEnabled = active is null && FileIntegrity.IsLocalPath(path.Text)', 'panel.Children.Add(browse)', 'MessageBoxResult.No'):
            self.assertIn(value, w)
        self.assertNotIn('panel.Children.Add(path)', w)
        self.assertLess(w.index('panel.Children.Add(catalog)'), w.index('panel.Children.Add(browse)'))

    def test_install_location_is_bounded_local_metadata(self):
        model = (D / 'ApplicationCatalog.cs').read_text(encoding='utf-8')
        software = (D / 'ReadSoftware.cs').read_text(encoding='utf-8')
        for value in ('CandidateFromLocation', 'MaxCandidateProbes = 128', 'TimeSpan.FromSeconds(3)', 'FileIntegrity.CheckPath', 'IsWithinIconRoot(fromLocation', 'ambíguo: sugestões diferentes'):
            self.assertIn(value, model)
        self.assertIn('includeHint ? Read("InstallLocation") : null', software)
        for value in ('UninstallString', 'Directory.Enumerate', 'Directory.GetFiles', 'Process.Start', 'File.Open'):
            self.assertNotIn(value, model + software)

    def test_dark_buttons_reuse_owner_template_without_local_colors(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        self.assertIn('if (dark && !SystemParameters.HighContrast && owner.TryFindResource("ToolbarButtonStyle") is Style buttonStyle)', w)
        self.assertIn('ApplyDarkPalette(buttonStyle);', w)
        palette = w.split('private void ApplyDarkPalette(Style buttonStyle)', 1)[1].split('private void ResetResult()', 1)[0]
        self.assertIn('new Control[] { search, catalog, path, reference, output }', palette)
        self.assertIn('foreach (Button button in new[] { load, browse, inspect, cancel })', palette)
        self.assertIn('button.Style = buttonStyle;', palette)
        self.assertNotIn('button.Foreground', palette)
        self.assertNotIn('button.Background', palette)

    def test_shared_button_template_covers_interaction_and_disabled_states(self):
        ns = {'w': 'http://schemas.microsoft.com/winfx/2006/xaml/presentation'}
        key = '{http://schemas.microsoft.com/winfx/2006/xaml}Key'
        root = ET.parse(D / 'MainWindow.xaml').getroot()
        style = next(s for s in root.findall('.//w:Style', ns) if s.get(key) == 'ToolbarButtonStyle')
        template = style.find('.//w:ControlTemplate', ns)
        self.assertIsNotNone(template)
        self.assertEqual(template.get('TargetType'), 'Button')
        self.assertEqual(template.find('.//w:ContentPresenter', ns).get('RecognizesAccessKey'), 'True')
        triggers = template.findall('w:ControlTemplate.Triggers/w:Trigger', ns)
        states = {(t.get('Property'), t.get('Value')): t for t in triggers}
        for state in [('IsMouseOver', 'True'), ('IsPressed', 'True'), ('IsKeyboardFocused', 'True'), ('IsEnabled', 'False')]:
            self.assertIn(state, states)
        disabled = states[('IsEnabled', 'False')]
        self.assertIs(triggers[-1], disabled)  # disabled overrides overlapping hover/pressed colors
        setters = {s.get('Property'): s.get('Value') for s in disabled.findall('w:Setter', ns)}
        self.assertEqual(setters['Background'], '#142C3B')
        self.assertEqual(setters['Foreground'], '#91A7B5')
        self.assertEqual(setters['BorderBrush'], '#284653')

    def test_batch_owned_modal_confirmation_and_theme(self):
        w = (D / 'FileIntegrityWindow.cs').read_text(encoding='utf-8')
        batch = (D / 'ApplicationBatchWindow.cs').read_text(encoding='utf-8')
        runner = (D / 'ApplicationBatchPlan.cs').read_text(encoding='utf-8')
        for mark in ('new ApplicationBatchWindow(this, visuals, catalog.ItemTemplate, closing, batchDarkStyle).ShowDialog()', 'batch.IsEnabled = !busy && visuals.Length > 0', 'batch.Style = buttonStyle'):
            self.assertIn(mark, w)
        for mark in ('SelectionMode.Multiple', 'MessageBoxResult.No', 'ApplicationBatchRunner.Run(frozen, true', 'active != request', 'e.Cancel = true', 'button.Style = darkStyle', 'catalog.UnselectAll()'):
            self.assertIn(mark, batch)
        self.assertLess(batch.index('MessageBoxResult.No'), batch.index('ApplicationBatchRunner.Run(frozen, true'))
        for mark in ('TimeSpan.FromSeconds(60)', 'TimeSpan.FromSeconds(20)', 'FileIntegrity.ReadLocal(path, null, cancellation, false, report)', 'if (!confirmed', '"nao_iniciado"'):
            self.assertIn(mark, runner)
        for mark in ('Process.Start', 'File.Write', 'HttpClient', 'PostWebMessage', 'Task.WhenAny'):
            self.assertNotIn(mark, batch + runner)

if __name__ == '__main__': unittest.main()
