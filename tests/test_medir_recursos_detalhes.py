"""Fixture-only SVC-07G/H: aligned anonymous breakdown and progress."""
import io
import json
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path
import sys
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import medir_arvore_portatil as tree
import medir_recursos_portatil as host


class DetailsTests(unittest.TestCase):
    def traces(self):
        def series(cpu, mem, writes):
            return [host.Sample(i * 2_000_000_000, cpu[i], mem[i], writes[i]) for i in range(3)]
        return (series([0, 10000, 20000], [7, 9, 8], [0, 1, 2]),
                series([0, 20000, 40000], [10, 1, 2], [0, 3, 6]),
                series([0, 30000, 60000], [1, 10, 2], [0, 4, 8]))

    def test_partition_deltas(self):
        r = tree.breakdown(self.traces())
        self.assertEqual(r['host']['cpu_ms'], 2)
        self.assertEqual(r['webview_combined']['cpu_ms'], 10)
        self.assertEqual(r['webview_combined']['write_transfer_bytes'], 14)
        self.assertEqual([x['cpu_ms'] for x in r['webview_members']], [4, 6])

    def test_group_peak_not_sum_of_peaks(self):
        r = tree.breakdown(self.traces())
        self.assertEqual(r['webview_combined']['peak_sampled_private_bytes'], 11)
        self.assertEqual(sum(x['peak_sampled_private_bytes'] for x in r['webview_members']), 20)

    def test_anonymous_slots_only(self):
        r = tree.breakdown(self.traces())
        self.assertEqual([x['slot'] for x in r['webview_members']], [1, 2])
        self.assertEqual(set(r['webview_members'][0]), {'slot','cpu_ms','average_millicores','peak_sampled_private_bytes','write_transfer_bytes'})

    def test_unaligned_rejected(self):
        a, b, c = self.traces()
        c[1] = host.Sample(2_000_000_001, 30000, 10, 4)
        with self.assertRaises(ValueError): tree.breakdown((a,b,c))

    def test_counter_regression_rejected(self):
        a, b, c = self.traces()
        b[-1] = host.Sample(4_000_000_000, 0, 2, 6)
        with self.assertRaises(ValueError): tree.breakdown((a,b,c))

    def test_count_bounds(self):
        for n in (0, 1, 65):
            with self.assertRaises(ValueError): tree.breakdown([self.traces()[0]] * n)

    def test_zero_preserved(self):
        zero = [host.Sample(0,0,0,0),host.Sample(2_000_000_000,0,0,0)]
        r = tree.breakdown((zero,zero))
        self.assertTrue(all(v == 0 for v in r['webview_combined'].values()))

    def test_progress_monotonic_and_bounded(self):
        clock = [0]
        calls = []
        def read(): return host.Sample(clock[0],0,0,0)
        def sleep(s): clock[0] += round((s+1)*1e9)
        host.observe(read,60,lambda:clock[0],sleep,progress=lambda a,b:calls.append((a,b)))
        self.assertEqual(calls[0], (0,60))
        self.assertEqual(calls[-1], (60,60))
        self.assertTrue(all(a[0] < b[0] for a,b in zip(calls,calls[1:])))

    def test_progress_stderr_throttled(self):
        out, err = io.StringIO(), io.StringIO()
        with redirect_stdout(out), redirect_stderr(err):
            p = host.console_progress()
            for n in range(0,24,2): p(n,22)
        self.assertEqual(out.getvalue(), '')
        self.assertEqual(err.getvalue().splitlines(), ['Medicao: 0/22 s','Medicao: 10/22 s','Medicao: 20/22 s','Medicao: 22/22 s'])

    def test_cli_details_opt_in(self):
        out = io.StringIO()
        with patch.object(tree,'measure',return_value={'gate_approved':False}) as m, redirect_stdout(out):
            self.assertEqual(tree.main(['--pid','10','--details','--progress']),0)
        self.assertTrue(m.call_args.kwargs['details'])
        self.assertTrue(callable(m.call_args.kwargs['progress']))
        self.assertFalse(json.loads(out.getvalue())['gate_approved'])
