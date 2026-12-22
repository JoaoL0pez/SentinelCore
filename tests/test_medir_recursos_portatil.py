"""Pure fixture tests; no actual process handle opened."""
import ctypes as c
import json
from pathlib import Path
import sys
import unittest
from unittest.mock import patch, MagicMock

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import medir_recursos_portatil as m
import avaliar_recursos as a


class HostObservationTests(unittest.TestCase):
    def sample(self, seconds=2, cpu=2_000_000, mem=200, writes=100):
        return m.Sample(seconds * 1_000_000_000, cpu, mem, writes)

    def test_deltas_units_and_peak(self):
        r = m.summarize([self.sample(0, 10, 300, 50), self.sample(2, 5_000_010, 200, 150)])
        self.assertEqual((r['cpu_ms'], r['average_millicores'], r['peak_sampled_private_bytes'], r['write_transfer_bytes']), (500, 250, 300, 100))

    def test_zero_known(self):
        r = m.summarize([self.sample(0,0,0,0), self.sample(2,0,0,0)])
        self.assertEqual((r['cpu_ms'],r['write_transfer_bytes'],r['peak_sampled_private_bytes']), (0,0,0))

    def test_scope_never_full_gate(self):
        r = m.summarize([self.sample(0),self.sample(2)])
        self.assertFalse(r['coverage_complete'])
        self.assertFalse(r['gate_approved'])
        self.assertEqual(r['scope'], 'desktop_host_only')
        with self.assertRaises(ValueError): a.evaluate(json.dumps(r).encode())
        for k in ('pid','path','username','cycles_started','timeouts','overlaps'):
            self.assertNotIn(k,r)

    def test_counter_regression(self):
        for end in (self.sample(2,cpu=1),self.sample(2,writes=1),self.sample(0)):
            with self.assertRaises(ValueError): m.summarize([self.sample(0),end])

    def test_invalid_samples(self):
        for entries in ([],[self.sample()], [self.sample(0),self.sample(mem=-1)],
                        [self.sample(0),self.sample(cpu=True)], [self.sample(0),None]):
            with self.assertRaises(ValueError): m.summarize(entries)

    def test_gap_boundary(self):
        r = m.summarize([self.sample(0),self.sample(5),self.sample(11)])
        self.assertEqual(r['gaps_over_5s'],1)
        self.assertEqual(r['max_gap_ms'],6000)

    def test_duration_and_no_catch_up(self):
        clock = [0]
        def sleep(seconds): clock[0] += int(seconds*1e9)
        def read(): return m.Sample(clock[0],clock[0]//1000,0,0)
        r = m.observe(read,60,lambda:clock[0],sleep)
        self.assertEqual((r['samples'],r['elapsed_ms']), (31,60000))
        clock[0] = 0
        def late(seconds): sleep(seconds+4)
        r = m.observe(read,60,lambda:clock[0],late)
        self.assertEqual((r['samples'],r['gaps_over_5s']), (11,10))

    def test_no_read_invalid_duration(self):
        read = MagicMock()
        for seconds in (True,59,3601):
            with self.assertRaises(ValueError): m.observe(read,seconds)
        read.assert_not_called()

    def test_failed_sample_propagates(self):
        read = MagicMock(side_effect=[self.sample(0),OSError()])
        with self.assertRaises(OSError): m.observe(read,60,lambda:0,lambda _:None)

    def test_exact_image(self):
        self.assertTrue(m.same_image(r'C:\Projetos\SentinelCore.exe',r'c:\projetos\sentinelcore.exe'))
        self.assertFalse(m.same_image(r'C:\Else\SentinelCore.exe',r'C:\Projetos\SentinelCore.exe'))
        self.assertFalse(m.same_image('SentinelCore.exe','SentinelCore.exe'))

    def test_native_structs_and_rights(self):
        self.assertEqual(c.sizeof(m.FileTime),8)
        self.assertEqual(m.FileTime(1,2).ticks(), (2<<32)+1)
        self.assertEqual(c.sizeof(m.IoCounters),48)
        self.assertEqual(c.sizeof(m.PrivateCounters),8+9*c.sizeof(c.c_size_t))
        self.assertEqual(m.QUERY_AND_SYNC,0x101000)

    def test_cli_no_result_on_failure_or_cancel(self):
        for error,code in ((OSError(),2),(KeyboardInterrupt(),130)):
            with patch.object(m,'WindowsHost',side_effect=error), patch('builtins.print') as out:
                self.assertEqual(m.main(['--pid','1']),code)
                self.assertEqual(out.call_count,1)
                self.assertIs(out.call_args.kwargs['file'],sys.stderr)

    def test_cli_success_closes_handle_and_emits_json(self):
        host = MagicMock()
        expected = m.summarize([self.sample(0),self.sample(2)])
        with patch.object(m,'WindowsHost',return_value=host), patch.object(m,'observe',return_value=expected), patch('builtins.print') as out:
            self.assertEqual(m.main(['--pid','1']),0)
            host.__exit__.assert_called_once()
            self.assertEqual(json.loads(out.call_args.args[0]),expected)
