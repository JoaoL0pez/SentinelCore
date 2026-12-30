"""DESK-66/AUD-54+56+58: startup protegido e prova de reparo.

Protegido pelo catalogo nao e desativavel (plano + sessao); reparo so
e "verificado" com pos-condicao confirmada, exit 0 e sem prova.
"""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'


class StartupRepairProofTests(unittest.TestCase):
    def setUp(self):
        self.intel = (D / 'StartupIntelligence.cs').read_text(encoding='utf-8')
        self.plan = (D / 'StartupPlan.cs').read_text(encoding='utf-8')
        self.session = (D / 'StartupSession.cs').read_text(encoding='utf-8')
        self.repairs = (D / 'GuidedRepairs.cs').read_text(encoding='utf-8')
        self.readtests = (ROOT / 'desktop/SentinelCore.ReadTests'
                          / 'StartupRepairProofTests.cs').read_text(encoding='utf-8')

    def test_protected_catalog_blocks_disable_not_reenable(self):
        self.assertIn('internal static bool IsProtected', self.intel)
        self.assertIn('protectedDisable ? "protegido-catalogo"', self.plan)
        self.assertIn('e.Estado == "habilitado"', self.plan)
        self.assertIn('!protectedDisable', self.plan)

    def test_forged_plan_refused_in_session(self):
        self.assertIn('StartupIntelligence.IsProtected(i.Nome)', self.session)
        self.assertIn('i.AcaoProposta == "desabilitar"', self.session)

    def test_impact_labelled_category_not_measured(self):
        self.assertIn('impacto por categoria (nao medido)', self.intel)
        self.assertNotIn('impacto estimado', self.intel)

    def test_repair_exit_zero_never_verified_alone(self):
        self.assertIn('"concluido-sem-prova", "sem-pos-condicao"', self.repairs)
        self.assertIn('"aguarda-reinicio"', self.repairs)
        self.assertNotIn('exit == 0 ? "concluido"', self.repairs)
        self.assertIn('pos-condicao-nao-confirmada', self.repairs)

    def test_service_stop_start_checked_and_awaited(self):
        self.assertIn('WaitServiceState(name, 1, log, token)', self.repairs)
        self.assertIn('WaitServiceState(name, 4, log, token)', self.repairs)
        self.assertIn('nada movido', self.repairs)
        self.assertIn('ServiceStateCode', self.repairs)
        # Retorno de Service nunca descartado nos caminhos de servico.
        self.assertEqual(self.repairs.count('Service("stop"'), 1)
        self.assertEqual(self.repairs.count('Service("start"'), 1)
        self.assertIn('Service("stop", name, log) == 0', self.repairs)

    def test_helper_exit_codes_carry_distinction(self):
        self.assertIn('"concluido-sem-prova" => 2', self.repairs)
        self.assertIn('FromHelperExit(process.ExitCode)', self.repairs)
        app = (D / 'App.xaml.cs').read_text(encoding='utf-8-sig')
        self.assertIn('Shutdown(GuidedRepairs.RunElevatedHelper(e.Args));', app)
        self.assertIn('DESK-66 startup protected repair proof: 12 tests passed.',
                      self.readtests)


if __name__ == '__main__':
    unittest.main()
