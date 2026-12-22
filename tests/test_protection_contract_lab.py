"""PROT-02B: inert acceptance examples, not a production updater or scanner."""
import unittest
from dataclasses import dataclass, replace
from datetime import datetime, timedelta, timezone


@dataclass(frozen=True)
class Fixture:
    version: int
    expires: datetime
    size: int
    compatible: bool = True
    authenticated: bool = True  # simulated result, never a signature verifier
    intact: bool = True         # simulated result, never a hash verifier


def assess(candidate, current_version, now, clock_trusted):
    """Closed laboratory decision table; no IO, activation or cryptography."""
    if not clock_trusted or now.utcoffset() != timedelta(0):
        return 'clock_unknown'
    if not candidate.authenticated:
        return 'origin_rejected'
    if not candidate.intact:
        return 'integrity_rejected'
    if type(candidate.version) is not int or candidate.version <= 0:
        return 'version_invalid'
    if candidate.version <= current_version:
        return 'version_not_newer'
    if candidate.expires.utcoffset() != timedelta(0):
        return 'expiry_invalid'
    if candidate.expires <= now:
        return 'expired'
    if type(candidate.size) is not int or not 1 <= candidate.size <= 1024:
        return 'size_rejected'
    if not candidate.compatible:
        return 'incompatible'
    return 'fixture_eligible'


class ProtectionContractLabTests(unittest.TestCase):
    def setUp(self):
        self.now = datetime(2026, 12, 4, tzinfo=timezone.utc)
        self.fixture = Fixture(2, self.now + timedelta(days=1), 128)

    def check(self, expected, **changes):
        self.assertEqual(expected, assess(replace(self.fixture, **changes), 1, self.now, True))

    def test_eligible(self): self.check('fixture_eligible')
    def test_origin(self): self.check('origin_rejected', authenticated=False)
    def test_integrity(self): self.check('integrity_rejected', intact=False)
    def test_equal_version(self): self.check('version_not_newer', version=1)
    def test_downgrade(self):
        self.assertEqual('version_not_newer', assess(self.fixture, 3, self.now, True))
    def test_invalid_version(self): self.check('version_invalid', version=True)
    def test_expired(self): self.check('expired', expires=self.now - timedelta(seconds=1))
    def test_expiry_boundary(self): self.check('expired', expires=self.now)
    def test_naive_expiry(self): self.check('expiry_invalid', expires=self.now.replace(tzinfo=None))
    def test_empty(self): self.check('size_rejected', size=0)
    def test_oversize(self): self.check('size_rejected', size=1025)
    def test_size_boundary(self): self.check('fixture_eligible', size=1024)
    def test_incompatible(self): self.check('incompatible', compatible=False)
    def test_untrusted_clock(self):
        self.assertEqual('clock_unknown', assess(self.fixture, 1, self.now, False))
    def test_naive_clock(self):
        self.assertEqual('clock_unknown', assess(self.fixture, 1, self.now.replace(tzinfo=None), True))
