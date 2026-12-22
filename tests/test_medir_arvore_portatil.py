"""Fixture-only cohort observations; no Windows handles opened."""
import ctypes as c
from pathlib import Path
import sys
import unittest
from unittest.mock import patch, MagicMock

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import medir_arvore_portatil as m
import medir_recursos_portatil as host


class FakeProcess:
    def __init__(self, pid, clock, created=None):
        self.pid, self.clock = pid, clock
        self.created = pid if created is None else created
        self.closed = False
        self.live = True

    def creation_ticks(self): return self.created
    def assert_live(self):
        if not self.live: raise OSError('ended')
    def sample(self):
        self.assert_live()
        return host.Sample(self.clock[0], self.clock[0] // 1000 * self.pid, self.pid * 100, self.clock[0] // 10**9 * self.pid)
    def __enter__(self): return self
    def __exit__(self, *exc): self.closed = True


class CohortTests(unittest.TestCase):
    def setUp(self):
        self.entries = [m.Entry(10, 1, 'SentinelCore.exe'), m.Entry(20, 10, 'msedgewebview2.exe'),
                        m.Entry(30, 20, 'MSEDGEWEBVIEW2.EXE'), m.Entry(40, 10, 'other.exe'),
                        m.Entry(50, 40, 'msedgewebview2.exe'), m.Entry(60, 1, 'msedgewebview2.exe')]
        self.clock = [0]
        self.opened = []

    def open(self, pid, expected, **kw):
        p = FakeProcess(pid, self.clock)
        self.opened.append(p)
        return p

    def run_measure(self, read=None, opener=None, **options):
        return m.measure(10, r'C:\SentinelCore.exe', 60, read_snapshot=read or (lambda: self.entries),
                         open_host=opener or self.open, now=lambda: self.clock[0],
                         sleep=lambda s: self.clock.__setitem__(0, self.clock[0]+round(s*1e9)), **options)

    def test_closed_tree_excludes_unrelated_and_other_branches(self):
        self.assertEqual(m.cohort(self.entries, 10), ((10,None),(20,10),(30,20)))
        self.assertEqual(m.cohort(self.entries[::-1],10),m.cohort(self.entries,10))

    def test_missing_or_wrong_root(self):
        for rows in (self.entries[1:], [m.Entry(10,1,'other.exe')]+self.entries[1:]):
            with self.assertRaises(ValueError): m.cohort(rows,10)

    def test_no_children_or_duplicate_pid_rejected(self):
        for rows in (self.entries[:1], self.entries + self.entries[:1]):
            with self.assertRaises(ValueError): m.cohort(rows,10)

    def test_size_limits(self):
        with patch.object(m,'MAX_COHORT',2):
            with self.assertRaises(ValueError): m.cohort(self.entries,10)
        with patch.object(m,'MAX_SNAPSHOT',3):
            with self.assertRaises(ValueError): m.cohort(self.entries,10)

    def test_absolute_webview_name(self):
        self.assertTrue(m.webview_image(r'C:\Runtime\msedgewebview2.exe',m.WEBVIEW))
        for image in ('msedgewebview2.exe',r'C:\Runtime\msedge.exe'):
            self.assertFalse(m.webview_image(image,m.WEBVIEW))

    def test_aggregate_and_simultaneous_sample_peak(self):
        r = self.run_measure()
        self.assertEqual([p.pid for p in self.opened],[10,20,30])
        self.assertEqual((r['samples'],r['elapsed_ms'],r['webview_processes']),(31,60000,2))
        self.assertEqual((r['cpu_ms'],r['peak_sampled_private_bytes'],r['write_transfer_bytes']),(360000,6000,3600))
        self.assertTrue(all(p.closed for p in self.opened))

    def test_scope_never_approved_and_no_identifiers(self):
        r = self.run_measure()
        self.assertEqual(r['schema'],'sentinelcore-cohort-observation-1')
        for key in ('attribution_verified','coverage_complete','gate_approved'): self.assertFalse(r[key])
        for key in ('pid','path','processes','names','cycles_started'): self.assertNotIn(key,r)

    def test_detailed_measurement_reconciles(self):
        r = self.run_measure(details=True)
        self.assertEqual(r['schema'], 'sentinelcore-cohort-observation-2')
        d = r['breakdown']
        for k in ('cpu_ms', 'write_transfer_bytes'):
            self.assertEqual(r[k], d['host'][k]+d['webview_combined'][k])
        self.assertFalse(r['gate_approved'])
        self.assertFalse(r['attribution_verified'])
        self.assertFalse(r['coverage_complete'])
        self.assertTrue(all(p.closed for p in self.opened))

    def test_changed_cohort_rejected(self):
        calls = iter([self.entries,self.entries,self.entries+[m.Entry(70,20,m.WEBVIEW)]])
        with self.assertRaises(ValueError): self.run_measure(lambda:next(calls))
        self.assertTrue(all(p.closed for p in self.opened))

    def test_old_child_rejected(self):
        def opener(pid, expected, **kw):
            p = self.open(pid,expected,**kw)
            if pid==20: p.created=1
            return p
        with self.assertRaises(ValueError): self.run_measure(opener=opener)
        self.assertTrue(all(p.closed for p in self.opened))

    def test_dead_process_rejected(self):
        def opener(pid, expected, **kw):
            p=self.open(pid,expected,**kw)
            if pid==30: p.live=False
            return p
        with self.assertRaises(OSError): self.run_measure(opener=opener)
        self.assertTrue(all(p.closed for p in self.opened))

    def test_denied_open_closes_earlier_handles(self):
        def opener(pid, expected, **kw):
            if pid==30: raise OSError('denied')
            return self.open(pid,expected,**kw)
        with self.assertRaises(OSError): self.run_measure(opener=opener)
        self.assertTrue(all(p.closed for p in self.opened))

    def test_individual_regression_not_masked_by_aggregate(self):
        def opener(pid,expected,**kw):
            p=self.open(pid,expected,**kw)
            if pid==20:
                p.sample=lambda: host.Sample(self.clock[0],100 if self.clock[0]==0 else 0,100,0)
            return p
        with self.assertRaises(ValueError): self.run_measure(opener=opener)

    def test_cli_errors_no_json(self):
        for err,code in ((OSError(),2),(ValueError(),2),(KeyboardInterrupt(),130)):
            with patch.object(m,'measure',side_effect=err),patch('builtins.print') as out:
                self.assertEqual(m.main(['--pid','10']),code)
                self.assertEqual(out.call_count,1)
                self.assertIs(out.call_args.kwargs['file'],sys.stderr)

    def test_windows_struct_layout(self):
        self.assertEqual(m.ProcessEntry.pid.offset,8)
        self.assertEqual(m.ProcessEntry.parent.offset,32 if c.sizeof(c.c_size_t)==8 else 24)
        if sys.platform=='win32':
            self.assertEqual(c.sizeof(m.ProcessEntry),568 if c.sizeof(c.c_size_t)==8 else 556)
