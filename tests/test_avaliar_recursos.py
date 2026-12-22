"""Synthetic measurements only; no Windows counters, service or filesystem mutation."""
import json
from pathlib import Path
import subprocess
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import avaliar_recursos as a


def fixture(**changes):
    data = dict(schema=1, scenario='service_60s', elapsed_ms=3600000,
                logical_processors=8, cpu_ms=360000, peak_private_bytes=128*a.MIB,
                write_bytes=16*a.MIB, max_cycle_ms=20000, cycles_started=30,
                cycles_finished=30, timeouts=0, overlaps=0, coverage_complete=True)
    data.update(changes)
    return json.dumps(data).encode('utf-8')


class ResourceEvidenceTests(unittest.TestCase):
    def test_exact_boundaries_and_no_gate(self):
        r = a.evaluate(fixture())
        self.assertEqual(r['result'], 'within_proposed_limits')
        self.assertFalse(r['gate_approved'])
        self.assertEqual(r['measurements']['average_machine_cpu_percent'], 1.25)

    def test_cpu_over_limit_even_when_display_rounds(self):
        r = a.evaluate(fixture(cpu_ms=360001))
        self.assertEqual(r['measurements']['average_millicores'], 100.0)
        self.assertFalse(r['checks']['cpu'])
        self.assertEqual(r['result'], 'exceeds_proposed_limits')

    def test_memory_write_duration_limits(self):
        for key, value, check in [('peak_private_bytes',128*a.MIB+1,'memory'),
                                  ('write_bytes',16*a.MIB+1,'writes'),
                                  ('max_cycle_ms',20001,'cycle_duration')]:
            with self.subTest(key=key):
                self.assertFalse(a.evaluate(fixture(**{key:value}))['checks'][check])

    def test_portable_budgets_separate(self):
        for scenario in ('portable_5m', 'portable_15m'):
            self.assertEqual(a.evaluate(fixture(scenario=scenario,cpu_ms=900000,
                peak_private_bytes=768*a.MIB,write_bytes=64*a.MIB,max_cycle_ms=180000))['result'],
                'within_proposed_limits')

    def test_write_rate_normalized_by_duration(self):
        self.assertTrue(a.evaluate(fixture(elapsed_ms=7200000,write_bytes=32*a.MIB))['checks']['writes'])
        self.assertFalse(a.evaluate(fixture(elapsed_ms=7200000,write_bytes=32*a.MIB+1))['checks']['writes'])

    def test_unknown_distinct_from_zero(self):
        for key in a.METRICS:
            with self.subTest(key=key):
                self.assertEqual(a.evaluate(fixture(**{key:None}))['result'], 'insufficient_evidence')
                self.assertEqual(a.evaluate(fixture(**{key:0}))['result'], 'within_proposed_limits')

    def test_incomplete_observation(self):
        for changes in ({ 'elapsed_ms':3599999, 'cpu_ms':0, 'write_bytes':0}, {'coverage_complete':False},
                        {'cycles_finished':29}, {'cycles_started':2,'cycles_finished':2}):
            self.assertEqual(a.evaluate(fixture(**changes))['result'], 'insufficient_evidence')

    def test_known_failure_not_hidden_by_missing_metrics(self):
        for key in ('timeouts', 'overlaps'):
            r = a.evaluate(fixture(cpu_ms=None, **{key:1}))
            self.assertEqual(r['result'], 'exceeds_proposed_limits')
            self.assertFalse(r['sufficient_evidence'])

    def test_invalid_schema_fields_and_scenario(self):
        for changes in ({'schema':True},{'schema':2},{'extra':'secret'}, {'scenario':[]}, {'scenario':'unknown'}):
            with self.assertRaises(ValueError): a.evaluate(fixture(**changes))
        with self.assertRaises(ValueError): a.evaluate(b'{}')

    def test_wrong_types_and_bounds(self):
        for changes in ({'cpu_ms':True},{'cpu_ms':-1},{'cpu_ms':28800001},
                        {'logical_processors':0},{'elapsed_ms':0},{'max_cycle_ms':3600001},
                        {'coverage_complete':1},{'write_bytes':1.0},{'peak_private_bytes':1<<51}):
            with self.assertRaises(ValueError): a.evaluate(fixture(**changes))

    def test_invalid_cycle_counts(self):
        for changes in ({'cycles_finished':31},{'timeouts':31},{'overlaps':31},
                        {'cycles_finished':0},{'cycles_started':False}):
            with self.assertRaises(ValueError): a.evaluate(fixture(**changes))

    def test_duplicate_malformed_and_oversized(self):
        for raw in (fixture().replace(b'{',b'{"schema":1,',1), b'\xff', b'[]', b'{' , b' '*(a.MAX_BYTES+1)):
            with self.assertRaises(ValueError): a.evaluate(raw)

    def test_no_raw_evidence_echoed(self):
        r = a.evaluate(fixture())
        self.assertNotIn('coverage_complete', r)
        self.assertNotIn('cycles_started', r)
        self.assertFalse(r['gate_approved'])

    def test_cli_exit_and_no_false_gate(self):
        for raw, code in ((fixture(),0),(fixture(timeouts=1),3),(fixture(cpu_ms=None),4),(b'{}',2)):
            result = subprocess.run([sys.executable, str(Path(a.__file__))], input=raw, capture_output=True)
            self.assertEqual(result.returncode, code)
            if code != 2: self.assertFalse(json.loads(result.stdout)['gate_approved'])
            else: self.assertEqual(result.stdout, b'')
