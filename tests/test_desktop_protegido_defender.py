"""AUD-71: 'Protegido' somente com WSC e Defender concordantes.

O host combina os sinais ja coletados; o renderer so exibe o estado
fechado e nunca deriva 'Protegido' da Central de Seguranca isolada.
"""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'


class ProtegidoDefenderTests(unittest.TestCase):
    def setUp(self):
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.host = (D / 'ProtectionState.cs').read_text(encoding='utf-8')
        self.main = (D / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.readtests = (ROOT / 'desktop/SentinelCore.ReadTests/ProtectionStateTests.cs').read_text(encoding='utf-8')

    def test_card_never_derives_protegido_from_wsc_alone(self):
        self.assertNotIn("av.state==='saudavel'", self.js)
        self.assertNotIn("rule.id==='SEC-002');\n  text('metric-antivirus'", self.js)
        self.assertIn("hostProtection==='protegido'?'Protegido'", self.js)
        self.assertIn("hostProtection==='atencao'?'Atenção necessária'", self.js)
        self.assertIn("hostProtection==='desconhecido'?'Não foi possível verificar'", self.js)

    def test_renderer_only_accepts_closed_host_state(self):
        block = self.js.split('window.setDesktopProtection=function')[1].split('// DESK-09E/F:')[0]
        self.assertIn("['protegido','atencao','desconhecido'].includes(value)?value:null", block)
        for term in ('fetch(', 'postMessage', 'innerHTML', 'eval('):
            self.assertNotIn(term, block)
        # Novo ciclo limpa o estado anterior antes de renderizar.
        cycle = self.js.split('window.setDesktopCycle=function')[1]
        self.assertLess(cycle.index('hostProtection=null;'), cycle.index('renderRules();'))

    def test_host_combines_wsc_and_defender(self):
        self.assertIn('ProtectionStateEvaluator.Evaluate(securitySample?.Antivirus, defender', self.main)
        self.assertIn('window.setDesktopProtection(', self.main)
        # Enviado depois do Defender e antes do ciclo terminal.
        self.assertLess(self.main.index('window.setDesktopDefender('),
                        self.main.index('window.setDesktopProtection('))
        self.assertLess(self.main.index('window.setDesktopProtection('),
                        self.main.index('window.setDesktopCycle(" + JsonSerializer.Serialize(summary)'))

    def test_evaluator_contract(self):
        self.assertIn('wscAntivirusHealth is 2 or 3', self.host)
        self.assertIn('wscAntivirusHealth is not 0', self.host)
        self.assertIn('defender!.Modo == "Normal"', self.host)
        self.assertIn('PassiveModes.Contains(defender.Modo)', self.host)
        self.assertIn('SecurityInspectionBuilder.MaxSnapshotAge', self.host)
        self.assertIn('SignatureAttentionDays', self.host)
        self.assertIn('return adverse ? ProtectionState.AtencaoNecessaria', self.host)
        self.assertIn(': unknown ? ProtectionState.Desconhecido', self.host)
        self.assertIn(': ProtectionState.Protegido;', self.host)
        # Sem coleta nova, escrita, processo ou rede no avaliador.
        for term in ('Process', 'File.', 'Http', 'ManagementObject', 'DllImport'):
            self.assertNotIn(term, self.host)

    def test_honest_limits_declared(self):
        self.assertIn('nao e antivirus', self.host)
        self.assertIn('nao substitui o Defender', self.host)
        self.assertIn('Ausencia de dado nunca e Protegido', self.host)
        self.assertIn('Confira em Segurança', self.js)

    def test_readtests_cover_adverse_unknown_concordant(self):
        for label in ('concordant WSC good', 'adverse Defender flag',
                      'unknown WSC is explicit unknown',
                      'passive Defender unconfirmed principal',
                      'exhaustive sweep Protegido only when every signal agrees'):
            self.assertIn(label, self.readtests)
        program = (ROOT / 'desktop/SentinelCore.ReadTests/Program.cs').read_text(encoding='utf-8')
        self.assertIn('ProtectionStateTests.Run();', program)
        csproj = (ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj').read_text(encoding='utf-8')
        self.assertIn('ProtectionState.cs', csproj)


if __name__ == '__main__':
    unittest.main()
