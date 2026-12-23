from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]

class LicenseTests(unittest.TestCase):
    def test_apache_license_and_reservation(self):
        license_text = (ROOT / "LICENSE").read_text(encoding="utf-8")
        notice = (ROOT / "NOTICE").read_text(encoding="utf-8")
        self.assertIn("Apache License", license_text)
        self.assertIn("Version 2.0, January 2004", license_text)
        self.assertIn("END OF TERMS AND CONDITIONS", license_text)
        self.assertIn("PedroJcodificador", notice)
        self.assertIn("Davi de Souza Freitas", notice)
        self.assertIn("does not transfer, waive, or relicense", notice)
        self.assertIn("remains blocked", notice)

if __name__ == "__main__":
    unittest.main()
