"""PROT-05A/06A: inert policy and correlation examples, not a detector."""
import unittest
from dataclasses import dataclass, replace


@dataclass(frozen=True)
class Profile:
    interval: int
    budget: int
    threshold: int
    notifications: bool = True


PROFILES = {'essential': Profile(24, 10, 3),
            'balanced': Profile(24, 20, 2),
            'strict': Profile(12, 30, 2)}


@dataclass(frozen=True)
class Policy:
    min_interval: int = 12
    max_budget: int = 20
    min_threshold: int = 2
    notifications: bool = True
    enabled: bool = True


def effective(name, custom, policy):
    """Reject unknown authority; constrain valid preferences without changing OS."""
    if type(policy) is not Policy or type(policy.enabled) is not bool or not policy.enabled:
        return None
    if (type(policy.notifications) is not bool or
            any(type(v) is not int for v in (policy.min_interval, policy.max_budget, policy.min_threshold)) or
            not 1 <= policy.min_interval <= 24 or not 1 <= policy.max_budget <= 30 or
            not 2 <= policy.min_threshold <= 3):
        return None
    if type(name) is not str:
        return None
    p = custom if name == 'custom' else PROFILES.get(name)
    if (type(p) is not Profile or (name != 'custom' and custom is not None) or
            type(p.notifications) is not bool or
            any(type(v) is not int for v in (p.interval, p.budget, p.threshold)) or
            not 1 <= p.interval <= 24 or not 1 <= p.budget <= 30 or not 2 <= p.threshold <= 3):
        return None
    return Profile(max(p.interval, policy.min_interval), min(p.budget, policy.max_budget),
                   max(p.threshold, policy.min_threshold), p.notifications and policy.notifications)


SIGNALS = frozenset(('fixture_a', 'fixture_b', 'fixture_c'))


def correlate(events, complete, profile):
    """One fictional subject/window; distinct closed signals only, no real telemetry."""
    if (type(profile) is not Profile or type(profile.threshold) is not int or
            not 2 <= profile.threshold <= 3 or type(profile.notifications) is not bool or
            type(complete) is not bool or type(events) is not tuple or len(events) > 32 or
            any(type(e) is not str or e not in SIGNALS for e in events)):
        return ('unavailable', (), False)
    reasons = tuple(sorted(set(events)))
    if len(reasons) >= profile.threshold:
        return ('suspected' if complete else 'suspected_partial', reasons, profile.notifications)
    return ('no_alert' if complete else 'incomplete', reasons, False)


class BehaviorLabTests(unittest.TestCase):
    p = PROFILES['balanced']

    def test_empty(self): self.assertEqual(('no_alert', (), False), correlate((), True, self.p))
    def test_single(self): self.assertEqual('no_alert', correlate(('fixture_a',), True, self.p)[0])
    def test_duplicate(self): self.assertEqual('no_alert', correlate(('fixture_a',)*3, True, self.p)[0])
    def test_pair(self): self.assertEqual(('suspected', ('fixture_a', 'fixture_b'), True), correlate(('fixture_b', 'fixture_a'), True, self.p))
    def test_order(self): self.assertEqual(correlate(('fixture_a', 'fixture_b'), True, self.p), correlate(('fixture_b', 'fixture_a'), True, self.p))
    def test_partial_empty(self): self.assertEqual('incomplete', correlate((), False, self.p)[0])
    def test_partial_suspicion(self): self.assertEqual('suspected_partial', correlate(('fixture_a', 'fixture_b'), False, self.p)[0])
    def test_unknown_signal(self): self.assertEqual('unavailable', correlate(('other',), True, self.p)[0])
    def test_overflow(self): self.assertEqual('unavailable', correlate(('fixture_a',)*33, True, self.p)[0])
    def test_boundary(self): self.assertEqual('no_alert', correlate(('fixture_a',)*32, True, self.p)[0])
    def test_invalid_coverage(self): self.assertEqual('unavailable', correlate((), 1, self.p)[0])
    def test_no_policy(self): self.assertEqual('unavailable', correlate((), True, None)[0])
    def test_notification_off(self): self.assertEqual(('suspected', ('fixture_a', 'fixture_b'), False), correlate(('fixture_a', 'fixture_b'), True, replace(self.p, notifications=False)))
    def test_essential(self): self.assertEqual('no_alert', correlate(('fixture_a', 'fixture_b'), True, PROFILES['essential'])[0])


class ProfileLabTests(unittest.TestCase):
    policy = Policy()

    def test_essential(self): self.assertEqual(PROFILES['essential'], effective('essential', None, self.policy))
    def test_balanced(self): self.assertEqual(PROFILES['balanced'], effective('balanced', None, self.policy))
    def test_strict_budget(self): self.assertEqual(Profile(12, 20, 2), effective('strict', None, self.policy))
    def test_custom(self): self.assertEqual(Profile(12, 20, 2), effective('custom', Profile(1, 30, 2), self.policy))
    def test_admin_threshold(self): self.assertEqual(3, effective('strict', None, replace(self.policy, min_threshold=3)).threshold)
    def test_admin_notifications(self): self.assertFalse(effective('balanced', None, replace(self.policy, notifications=False)).notifications)
    def test_user_notifications(self): self.assertFalse(effective('custom', Profile(12, 10, 2, False), self.policy).notifications)
    def test_disabled(self): self.assertIsNone(effective('strict', None, replace(self.policy, enabled=False)))
    def test_unknown_policy(self): self.assertIsNone(effective('balanced', None, None))
    def test_unknown_profile(self): self.assertIsNone(effective('other', None, self.policy))
    def test_missing_custom(self): self.assertIsNone(effective('custom', None, self.policy))
    def test_extra_custom(self): self.assertIsNone(effective('strict', Profile(12, 10, 2), self.policy))
    def test_invalid_custom(self): self.assertIsNone(effective('custom', Profile(0, 10, 2), self.policy))
    def test_bool_budget(self): self.assertIsNone(effective('custom', Profile(12, True, 2), self.policy))
    def test_invalid_policy(self): self.assertIsNone(effective('balanced', None, replace(self.policy, max_budget=0)))
    def test_invalid_notification(self): self.assertIsNone(effective('custom', Profile(12, 10, 2, 1), self.policy))
