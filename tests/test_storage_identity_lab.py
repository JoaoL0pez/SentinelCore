"""SVC-05F: executable acceptance model; never reads tokens, ACLs or paths."""
import unittest
from dataclasses import dataclass, replace


@dataclass(frozen=True)
class Evidence:
    # All values are synthetic observations, not caller-supplied production claims.
    identity_verified: bool = True
    dedicated_writer: bool = True
    owner_verified: bool = True
    explicit_acl: bool = True
    writer_can_write: bool = True
    authorized_admin_only: bool = True
    desktop_can_write: bool = False
    unrelated_can_access: bool = False
    local_volume: bool = True
    handle_path_verified: bool = True
    reparse_present: bool = False
    same_volume_candidate: bool = True
    exclusive_writer: bool = True


def eligible(evidence):
    """Fail closed on missing or contradictory fixture evidence."""
    if type(evidence) is not Evidence:
        return False
    expected = {
        'identity_verified': True, 'dedicated_writer': True,
        'owner_verified': True, 'explicit_acl': True,
        'writer_can_write': True, 'authorized_admin_only': True,
        'desktop_can_write': False, 'unrelated_can_access': False,
        'local_volume': True, 'handle_path_verified': True,
        'reparse_present': False, 'same_volume_candidate': True,
        'exclusive_writer': True,
    }
    return all(getattr(evidence, key) is value for key, value in expected.items())


class StorageIdentityLabTests(unittest.TestCase):
    def test_eligible_fixture(self):
        self.assertTrue(eligible(Evidence()))

    def test_missing_evidence(self):
        self.assertFalse(eligible(None))

    def test_untyped_evidence(self):
        self.assertFalse(eligible(vars(Evidence())))

    def test_each_requirement_is_necessary(self):
        baseline = Evidence()
        for name, value in vars(baseline).items():
            with self.subTest(requirement=name):
                self.assertFalse(eligible(replace(baseline, **{name: not value})))

    def test_unknown_never_permits(self):
        for name in vars(Evidence()):
            with self.subTest(requirement=name):
                self.assertFalse(eligible(replace(Evidence(), **{name: None})))

    def test_numeric_truthiness_not_evidence(self):
        for name, value in vars(Evidence()).items():
            with self.subTest(requirement=name):
                self.assertFalse(eligible(replace(Evidence(), **{name: int(value)})))

    def test_combined_denials(self):
        self.assertFalse(eligible(replace(Evidence(), desktop_can_write=True,
                                          reparse_present=True, local_volume=False)))


def recovery_decision(*, current, previous, authority_verified, ambiguous):
    """Classify synthetic validation outcomes without choosing or writing bytes."""
    if authority_verified is not True or ambiguous is not False:
        return 'blocked'
    allowed = ('absent', 'valid', 'invalid', 'denied')
    if type(current) is not str or type(previous) is not str:
        return 'blocked'
    if current not in allowed or previous not in allowed:
        return 'blocked'
    if 'denied' in (current, previous):
        return 'blocked'
    if current == 'valid' and previous != 'invalid':
        return 'current_candidate'
    if current == previous == 'absent':
        return 'empty'
    if previous == 'valid' and current in ('absent', 'invalid'):
        return 'manual_recovery_review'
    return 'blocked'


class StorageRecoveryLabTests(unittest.TestCase):
    def decide(self, current, previous, **changes):
        evidence = dict(authority_verified=True, ambiguous=False)
        evidence.update(changes)
        return recovery_decision(current=current, previous=previous, **evidence)

    def test_empty(self): self.assertEqual('empty', self.decide('absent', 'absent'))
    def test_current(self): self.assertEqual('current_candidate', self.decide('valid', 'valid'))
    def test_first_publication(self): self.assertEqual('current_candidate', self.decide('valid', 'absent'))
    def test_corruption(self): self.assertEqual('manual_recovery_review', self.decide('invalid', 'valid'))
    def test_missing_current(self): self.assertEqual('manual_recovery_review', self.decide('absent', 'valid'))
    def test_both_corrupt(self): self.assertEqual('blocked', self.decide('invalid', 'invalid'))
    def test_invalid_previous(self): self.assertEqual('blocked', self.decide('valid', 'invalid'))
    def test_access_denied(self):
        self.assertEqual('blocked', self.decide('valid', 'denied'))
        self.assertEqual('blocked', self.decide('denied', 'valid'))
    def test_ambiguous(self): self.assertEqual('blocked', self.decide('valid', 'valid', ambiguous=True))
    def test_no_authority(self): self.assertEqual('blocked', self.decide('valid', 'valid', authority_verified=None))
    def test_unknown_status(self): self.assertEqual('blocked', self.decide('unknown', 'valid'))
