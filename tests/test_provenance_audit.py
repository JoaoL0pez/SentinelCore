"""DESK-51: exact inherited copies removed; credits preserved."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

class ProvenanceAuditTests(unittest.TestCase):
    def test_legacy_screenshots_removed(self):
        self.assertEqual(list((ROOT / 'docs/img').glob('*.png')), [])

    def test_credits_preserved(self):
        authors = (ROOT / 'AUTHORS.md').read_text(encoding='utf-8')
        notice = (ROOT / 'NOTICE').read_text(encoding='utf-8')
        for name in ('PedroJcodificador', 'Davi de Souza Freitas'):
            self.assertIn(name, authors)
            self.assertIn(name, notice)

    def test_audit_document_honest_limits(self):
        doc = (ROOT / 'docs/SEC-01A_AUDITORIA_PROVENIENCIA.md').read_text(encoding='utf-8')
        self.assertIn('não** é declarado fechado', doc)
        self.assertIn('18.920', doc)

    def test_pscheck_own_implementation_interface(self):
        src = (ROOT / 'tools/pscheck.py').read_text(encoding='utf-8')
        self.assertIn('DESK-51', src)
        self.assertIn('OK: delimitadores balanceados', src)

if __name__ == '__main__':
    unittest.main()
