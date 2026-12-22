"""PROT-04A: deterministic in-memory inspection examples; no scanner or OS access."""
import unittest
from dataclasses import dataclass, replace
from datetime import datetime, timedelta, timezone


@dataclass(frozen=True)
class Policy:
    daily_hour: int = 3
    max_items: int = 4
    max_bytes: int = 64
    max_ticks: int = 10


def valid(policy):
    return all(type(v) is int and lo <= v <= hi for v, lo, hi in (
        (policy.daily_hour, 0, 23), (policy.max_items, 1, 16),
        (policy.max_bytes, 1, 256), (policy.max_ticks, 1, 60)))


def admit(policy, now, last_daily, *, demand=False, busy=False,
          idle=True, authorized=True, rules_valid=True):
    """UTC fixture schedule, no queue, no automatic catch-up across days."""
    if not valid(policy) or now.utcoffset() != timedelta(0):
        return 'invalid'
    if last_daily is not None and (last_daily.utcoffset() != timedelta(0)
                                   or last_daily > now):
        return 'invalid'
    if authorized is not True or rules_valid is not True:
        return 'denied'
    if busy is not False:
        return 'busy'
    if demand is True:
        return 'fixture_due'
    if idle is not True or now.hour < policy.daily_hour:
        return 'deferred'
    if last_daily is not None and last_daily.date() == now.date():
        return 'already_started'
    return 'fixture_due'


def inspect_fixture(policy, items, *, cancel_at=None):
    """Only prebuilt benign bytes or None (unavailable); ticks are simulated.

    Counts describe the supplied tuple, not filesystem coverage or malware status.
    """
    if not valid(policy) or type(items) is not tuple or len(items) > 16:
        return ('invalid', 0, 0, 0, 0)
    examined = unavailable = used = 0
    for index, item in enumerate(items):
        if cancel_at == index:
            return ('cancelled', examined, unavailable, len(items)-index, used)
        if index >= min(policy.max_items, policy.max_ticks):
            return ('partial', examined, unavailable, len(items)-index, used)
        if item is None:
            unavailable += 1
            continue
        if type(item) is not bytes or len(item) > policy.max_bytes-used:
            return ('partial', examined, unavailable, len(items)-index, used)
        used += len(item)
        examined += 1
    state = 'complete' if examined and not unavailable else 'partial'
    return (state, examined, unavailable, 0, used)


class InspectionContractLabTests(unittest.TestCase):
    def setUp(self):
        self.policy = Policy()
        self.now = datetime(2026, 12, 4, 3, tzinfo=timezone.utc)

    def admission(self, expected, **kwargs):
        self.assertEqual(expected, admit(self.policy, self.now, None, **kwargs))

    def test_due(self): self.admission('fixture_due')
    def test_demand(self): self.admission('fixture_due', demand=True, idle=False)
    def test_busy(self): self.admission('busy', demand=True, busy=True)
    def test_denied(self): self.admission('denied', authorized=False)
    def test_rules(self): self.admission('denied', rules_valid=False)
    def test_not_idle(self): self.admission('deferred', idle=False)
    def test_before_hour(self):
        self.assertEqual('deferred', admit(self.policy, self.now-timedelta(seconds=1), None))
    def test_same_day(self):
        self.assertEqual('already_started', admit(self.policy, self.now, self.now))
    def test_previous_day(self):
        self.assertEqual('fixture_due', admit(self.policy, self.now, self.now-timedelta(days=1)))
    def test_clock_rollback(self):
        self.assertEqual('invalid', admit(self.policy, self.now, self.now+timedelta(seconds=1)))
    def test_naive_clock(self):
        self.assertEqual('invalid', admit(self.policy, self.now.replace(tzinfo=None), None))
    def test_invalid_policy(self):
        for key, value in [('daily_hour',24), ('max_items',True), ('max_bytes',0), ('max_ticks',61)]:
            with self.subTest(key=key):
                self.assertEqual('invalid', admit(replace(self.policy, **{key:value}), self.now, None))
    def test_complete(self):
        self.assertEqual(('complete',2,0,0,3), inspect_fixture(self.policy,(b'a',b'bc')))
    def test_empty(self):
        self.assertEqual(('partial',0,0,0,0), inspect_fixture(self.policy,()))
    def test_unavailable(self):
        self.assertEqual(('partial',1,1,0,1), inspect_fixture(self.policy,(None,b'a')))
    def test_cancel_before(self):
        self.assertEqual(('cancelled',0,0,2,0), inspect_fixture(self.policy,(b'a',b'b'),cancel_at=0))
    def test_cancel_during(self):
        self.assertEqual(('cancelled',1,0,1,1), inspect_fixture(self.policy,(b'a',b'b'),cancel_at=1))
    def test_item_budget(self):
        self.assertEqual(('partial',4,0,1,4), inspect_fixture(self.policy,(b'a',)*5))
    def test_byte_budget(self):
        self.assertEqual(('partial',1,0,1,64), inspect_fixture(self.policy,(b'a'*64,b'b')))
    def test_tick_budget(self):
        self.assertEqual(('partial',0,1,1,0), inspect_fixture(replace(self.policy,max_ticks=1),(None,b'a')))
    def test_invalid_item(self):
        self.assertEqual(('partial',0,0,1,0), inspect_fixture(self.policy,('a',)))
    def test_invalid_scope(self):
        self.assertEqual(('invalid',0,0,0,0), inspect_fixture(self.policy,(b'a',)*17))
