"""SVC-01G/02H: separate build and explicit finite VM probe boundaries."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'desktop'
WORKER = ROOT / 'SentinelCore.ServiceLab'
TESTS = ROOT / 'SentinelCore.ReadTests'


class ServiceExecutableContracts(unittest.TestCase):
    def test_project_is_separate_and_uses_existing_dependency(self):
        project = ET.parse(WORKER / 'SentinelCore.ServiceLab.csproj')
        self.assertEqual(project.findtext('.//OutputType'), 'Exe')
        self.assertEqual(project.findtext('.//RuntimeIdentifier'), 'win-x64')
        self.assertEqual([(x.get('Include'), x.get('Version')) for x in project.findall('.//PackageReference')], [('System.Management', '10.0.15')])
        self.assertEqual([x.get('Include') for x in project.findall('.//ProjectReference')], ['../SentinelCore.Core/SentinelCore.Core.csproj'])
        desktop = (ROOT / 'SentinelCore.Desktop' / 'SentinelCore.Desktop.csproj').read_text()
        self.assertNotIn('ServiceLab', desktop)

    def test_build_copies_dedicated_artifacts_and_parent_uses_fixed_path(self):
        project = (TESTS / 'SentinelCore.ReadTests.csproj').read_text()
        self.assertIn('ReferenceOutputAssembly="false"', project)
        self.assertIn('Targets="GetServiceLabOutputDirectory"', project)
        self.assertIn('AfterTargets="Build"', project)
        producer = ET.parse(WORKER / 'SentinelCore.ServiceLab.csproj').find(".//Target[@Name='GetServiceLabOutputDirectory']")
        self.assertEqual(producer.get('Returns'), '$(TargetDir)')
        self.assertEqual(producer.get('DependsOnTargets'), 'Build')
        target = ET.parse(TESTS / 'SentinelCore.ReadTests.csproj').find(".//Target[@Name='CopyServiceLabArtifacts']")
        self.assertEqual(target.find('MSBuild/Output').get('PropertyName'), '_ServiceLabOutputDirectory')
        self.assertEqual(target.find('ItemGroup/_ServiceLabArtifacts').get('Include'), '$(_ServiceLabOutputDirectory)**/*')
        copy = target.find('Copy')
        self.assertEqual(copy.get('SourceFiles'), '@(_ServiceLabArtifacts)')
        self.assertEqual(copy.get('DestinationFolder'), '$(TargetDir)ServiceLab/%(_ServiceLabArtifacts.RecursiveDir)')
        self.assertNotIn('DestinationFiles', copy.attrib)
        self.assertNotIn('LabRelativePath', project)
        self.assertIn('Incomplete copied ServiceLab build.', project)
        parent = (TESTS / 'MonitoringProcessTests.cs').read_text()
        self.assertIn('Path.Combine(AppContext.BaseDirectory, "ServiceLab", "SentinelCore.ServiceLab.exe")', parent)
        self.assertNotIn('Environment.ProcessPath', parent)
        self.assertFalse((TESTS / 'MonitoringProcessLab.cs').exists())
        self.assertNotIn('--monitoring-lab-child', (TESTS / 'Program.cs').read_text())

    def test_vm_probe_is_explicit_and_not_part_of_automated_run(self):
        entry = (WORKER / 'Program.cs').read_text()
        self.assertIn('args.Length == 1 && args[0] == "--machine-session-lab-authorized"', entry)
        self.assertTrue(entry.rstrip().endswith('return 3;'))
        real = (WORKER / 'MachineSessionEntry.cs').read_text()
        for guard in ('SessionId == 0', 'identity.IsAuthenticated', 'identity.IsSystem', 'WindowsBuiltInRole.Administrator', 'WindowsMachineProvider.Local()'):
            self.assertIn(guard, real)
        self.assertNotIn('--machine-session-lab-authorized', (TESTS / 'ServiceExecutableTests.cs').read_text())
        self.assertNotIn('WindowsMachineProvider.Local()', (TESTS / 'ServiceExecutableTests.cs').read_text())

    def test_probe_is_one_record_with_cooperative_cancel_and_no_persistence(self):
        src = (ROOT / 'SentinelCore.MachineRead' / 'MachineSessionProbe.cs').read_text()
        self.assertIn('provider.BindSession', src)
        self.assertIn('lifetime.Cancel()', src)
        self.assertIn('history.Count != 1', src)
        self.assertIn('stop.ThrowIfCancellationRequested()', src)
        for path in WORKER.glob('*.cs'):
            text = path.read_text()
            for term in ('ServiceController', 'NamedPipe', 'Process.Start', 'File.Write', 'Registry', 'HttpClient'):
                self.assertNotIn(term, text)
        self.assertIn('await SentinelCore.ReadTests.ServiceExecutableTests.RunAsync();', (TESTS / 'Program.cs').read_text())
