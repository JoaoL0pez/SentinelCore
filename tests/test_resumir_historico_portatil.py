"""Fixtures matching the closed PortableArchive/PortableCycle contract."""
import json
from pathlib import Path
import subprocess
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import resumir_historico_portatil as h


def row(**changes):
    value = dict(Schema=2, ColetaUtc='2026-12-04T12:00:00.1234567+00:00',
                 MedidaUtc='2026-12-04T11:59:59Z',CpuPct=0,RamPct=40,DiscoPctLivre=90,
                 DuracaoMs=1000,Origem='manual',TempoLimite=False,Conhecidas=14,SemAlerta=12,Atencao=1,Critico=1)
    value.update(changes)
    return value


def archive(*rows):
    return json.dumps({'Schema':1,'Registros':list(rows)}).encode()


class HistorySummaryTests(unittest.TestCase):
    def test_groups_and_median(self):
        r = h.summarize(archive(row(DuracaoMs=0),row(DuracaoMs=2000),row(Origem='periodica',DuracaoMs=5000)))
        self.assertEqual(r['by_origin']['manual']['median_duration_ms'],1000)
        self.assertEqual(r['by_origin']['periodica']['max_duration_ms'],5000)
        self.assertEqual(r['retained_records'],3)

    def test_no_records_distinct_from_zero(self):
        r = h.summarize(archive(row(DuracaoMs=0)))['by_origin']
        self.assertIsNone(r['periodica']['max_duration_ms'])
        self.assertEqual(r['manual']['max_duration_ms'],0)

    def test_timeout_and_partial_counts(self):
        r = h.summarize(archive(row(TempoLimite=True,CpuPct=None,Conhecidas=13,SemAlerta=11)))['by_origin']['manual']
        self.assertEqual((r['timeout_flagged_records'],r['incomplete_rule_coverage_records'],r['unknown_machine_metric_records']),(1,1,1))

    def test_no_gate_or_timestamps(self):
        r = h.summarize(archive(row()))
        for k in ('authenticated','coverage_complete','gate_approved'): self.assertFalse(r[k])
        self.assertNotIn('2026',json.dumps(r))

    def test_bad_utc_and_missing_sample(self):
        for changes in ({'ColetaUtc':'2026-12-04'},{'ColetaUtc':'2026-12-04T12:00:00+01:00'},
                        {'MedidaUtc':None},{'ColetaUtc':'0001-01-01T00:00:00Z'}):
            with self.assertRaises(ValueError): h.summarize(archive(row(**changes)))
        h.summarize(archive(row(MedidaUtc=None,CpuPct=None,RamPct=None,DiscoPctLivre=None)))

    def test_invalid_cycle_metrics_counts(self):
        for changes in ({'CpuPct':True},{'RamPct':101},{'DuracaoMs':-1},{'TempoLimite':1},
                        {'Origem':'service'},{'Conhecidas':13},{'Critico':-1},{'Schema':True}):
            with self.assertRaises(ValueError): h.summarize(archive(row(**changes)))

    def test_closed_fields_and_duplicate(self):
        for raw in (archive(row(Estacao='fixture')),archive(row()).replace(b'"Schema": 1',b'"Schema": 1, "Schema": 1'),
                    archive({k:v for k,v in row().items() if k!='CpuPct'})):
            with self.assertRaises(ValueError): h.summarize(raw)

    def test_bounds_and_malformed(self):
        self.assertEqual(h.summarize(archive(*[row()]*20))['retained_records'],20)
        for raw in (archive(),archive(*[row()]*21),b' '*(h.MAX_BYTES+1),b'\xff',b'{'):
            with self.assertRaises(ValueError): h.summarize(raw)

    def test_cli(self):
        for raw,code in ((archive(row()),0),(b'{}',2)):
            r = subprocess.run([sys.executable,str(Path(h.__file__))],input=raw,capture_output=True)
            self.assertEqual(r.returncode,code)
            if code: self.assertEqual(r.stdout,b'')
            else: self.assertFalse(json.loads(r.stdout)['gate_approved'])
