"""DESK-08G: offline summary of explicitly exported, untrusted portable history."""
import datetime as dt
import json
import re
import sys
from statistics import median

from avaliar_recursos import unique_object, integer

MAX_BYTES = 32768
FIELDS = {'Schema', 'ColetaUtc', 'MedidaUtc', 'CpuPct', 'RamPct', 'DiscoPctLivre',
          'DuracaoMs', 'Origem', 'TempoLimite', 'Conhecidas', 'SemAlerta', 'Atencao', 'Critico'}
PERCENT_FIELDS = ('CpuPct', 'RamPct', 'DiscoPctLivre')
COUNT_FIELDS = ('Conhecidas', 'SemAlerta', 'Atencao', 'Critico')
UTC = re.compile(r'\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|\+00:00)', re.ASCII)


def timestamp(value):
    if type(value) is not str or not UTC.fullmatch(value):
        raise ValueError('invalid UTC')
    parsed = dt.datetime.fromisoformat(value.replace('Z', '+00:00'))
    if parsed == dt.datetime.min.replace(tzinfo=dt.timezone.utc):
        raise ValueError('default UTC')


def summarize(raw):
    if type(raw) is not bytes or not 0 < len(raw) <= MAX_BYTES:
        raise ValueError('invalid size')
    try:
        archive = json.loads(raw.decode('utf-8'), object_pairs_hook=unique_object)
    except (UnicodeError, ValueError, RecursionError) as exc:
        raise ValueError('invalid JSON') from exc
    if type(archive) is not dict or archive.keys() != {'Schema', 'Registros'} or not integer(archive['Schema'],1,1):
        raise ValueError('invalid archive')
    rows = archive['Registros']
    if type(rows) is not list or not 1 <= len(rows) <= 20:
        raise ValueError('invalid retention')
    for row in rows:
        if type(row) is not dict or row.keys() != FIELDS or not integer(row['Schema'],2,2):
            raise ValueError('invalid row')
        timestamp(row['ColetaUtc'])
        if row['MedidaUtc'] is not None:
            timestamp(row['MedidaUtc'])
        elif any(row[k] is not None for k in PERCENT_FIELDS):
            raise ValueError('metrics without sample')
        if not all(row[k] is None or integer(row[k],0,100) for k in PERCENT_FIELDS):
            raise ValueError('invalid percentage')
        if not integer(row['DuracaoMs'],0,9007199254740991) or row['Origem'] not in ('manual','periodica') or type(row['TempoLimite']) is not bool:
            raise ValueError('invalid cycle')
        if not all(integer(row[k],0,14) for k in COUNT_FIELDS) or row['Conhecidas'] != sum(row[k] for k in COUNT_FIELDS[1:]):
            raise ValueError('invalid coverage')
    groups = {}
    for origin in ('manual','periodica'):
        selected = [r for r in rows if r['Origem'] == origin]
        durations = [r['DuracaoMs'] for r in selected]
        groups[origin] = {'records': len(selected), 'median_duration_ms': median(durations) if durations else None,
                          'max_duration_ms': max(durations) if durations else None,
                          'timeout_flagged_records': sum(r['TempoLimite'] for r in selected),
                          'incomplete_rule_coverage_records': sum(r['Conhecidas'] < 14 for r in selected),
                          'unknown_machine_metric_records': sum(any(r[k] is None for k in PERCENT_FIELDS) for r in selected)}
    return {'schema': 'sentinelcore-portable-history-summary-1', 'retained_records': len(rows),
            'by_origin': groups, 'authenticated': False, 'coverage_complete': False, 'gate_approved': False}


def main():
    try:
        result = summarize(sys.stdin.buffer.read(MAX_BYTES + 1))
    except ValueError:
        print('Historico invalido; nenhum resumo emitido.', file=sys.stderr)
        return 2
    print(json.dumps(result, sort_keys=True, allow_nan=False))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
