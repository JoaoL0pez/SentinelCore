"""SVC-07A/B: offline benchmark evidence evaluator, no OS collection or gate approval."""
import json
import sys

MAX_BYTES = 8192
MIB = 1024 * 1024
# Proposed budgets only. CPU is average milli-logical-cores, not percent of machine.
# Memory is sampled peak private bytes for the entire attributed process set.
BUDGETS = {
    'portable_5m': (250, 768 * MIB, 64 * MIB, 180000),
    'portable_15m': (250, 768 * MIB, 64 * MIB, 180000),
    'service_60s': (100, 128 * MIB, 16 * MIB, 20000),
}
KEYS = {'schema', 'scenario', 'elapsed_ms', 'logical_processors', 'cpu_ms',
        'peak_private_bytes', 'write_bytes', 'max_cycle_ms', 'cycles_started',
        'cycles_finished', 'timeouts', 'overlaps', 'coverage_complete'}
METRICS = ('cpu_ms', 'peak_private_bytes', 'write_bytes', 'max_cycle_ms')
COUNTS = ('cycles_started', 'cycles_finished', 'timeouts', 'overlaps')


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError('duplicate field')
        result[key] = value
    return result


def integer(value, low, high):
    return type(value) is int and low <= value <= high


def evaluate(raw):
    """Evaluate a bounded, externally supplied aggregate; no trust in its provenance."""
    if type(raw) is not bytes or not 0 < len(raw) <= MAX_BYTES:
        raise ValueError('invalid input size')
    try:
        data = json.loads(raw.decode('utf-8'), object_pairs_hook=unique_object)
    except (UnicodeError, ValueError, RecursionError) as exc:
        raise ValueError('invalid JSON') from exc
    if type(data) is not dict or data.keys() != KEYS or not integer(data['schema'], 1, 1):
        raise ValueError('invalid schema or fields')
    scenario = data['scenario']
    if type(scenario) is not str or scenario not in BUDGETS:
        raise ValueError('invalid scenario')
    elapsed = data['elapsed_ms']
    cores = data['logical_processors']
    if not integer(elapsed, 1, 7 * 86400000) or not integer(cores, 1, 1024):
        raise ValueError('invalid observation window')
    bounds = (elapsed * cores, 1 << 50, 1 << 60, elapsed)
    for key, upper in zip(METRICS, bounds):
        if data[key] is not None and not integer(data[key], 0, upper):
            raise ValueError('invalid measurement')
    if not all(integer(data[k], 0, 1000000) for k in COUNTS):
        raise ValueError('invalid cycle counts')
    started, finished, timeouts, overlaps = (data[k] for k in COUNTS)
    if finished > started or timeouts > finished or overlaps > started:
        raise ValueError('inconsistent cycle counts')
    if not finished and data['max_cycle_ms'] is not None:
        raise ValueError('duration without completed cycle')
    if type(data['coverage_complete']) is not bool:
        raise ValueError('invalid coverage flag')
    cpu, ram, writes, duration = (data[k] for k in METRICS)
    cpu_limit, ram_limit, write_limit, duration_limit = BUDGETS[scenario]
    # Integer cross-products prevent rounded display from changing a boundary verdict.
    checks = {
        'cpu': None if cpu is None else cpu * 1000 <= cpu_limit * elapsed,
        'memory': None if ram is None else ram <= ram_limit,
        'writes': None if writes is None else writes * 3600000 <= write_limit * elapsed,
        'cycle_duration': None if duration is None else duration <= duration_limit,
        'no_timeout': timeouts == 0,
        'no_overlap': overlaps == 0,
    }
    sufficient = (data['coverage_complete'] and elapsed >= 3600000 and
                  finished >= 3 and started == finished and all(v is not None for v in checks.values()))
    result = ('exceeds_proposed_limits' if False in checks.values() else
              'within_proposed_limits' if sufficient else 'insufficient_evidence')
    return {'schema': 1, 'scenario': scenario, 'result': result,
            'sufficient_evidence': sufficient, 'checks': checks,
            'measurements': {'average_millicores': None if cpu is None else round(cpu * 1000 / elapsed, 3),
                             'average_machine_cpu_percent': None if cpu is None else round(cpu * 100 / (elapsed * cores), 3),
                             'peak_private_bytes': ram,
                             'write_bytes_per_hour': None if writes is None else round(writes * 3600000 / elapsed, 3),
                             'max_cycle_ms': duration},
            'proposed_limits': {'average_millicores': cpu_limit, 'peak_private_bytes': ram_limit,
                                'write_bytes_per_hour': write_limit, 'max_cycle_ms': duration_limit},
            'gate_approved': False}


def main():
    try:
        result = evaluate(sys.stdin.buffer.read(MAX_BYTES + 1))
    except ValueError:
        print('Invalid benchmark evidence.', file=sys.stderr)
        return 2
    print(json.dumps(result, allow_nan=False, sort_keys=True))
    return {'within_proposed_limits': 0, 'exceeds_proposed_limits': 3,
            'insufficient_evidence': 4}[result['result']]


if __name__ == '__main__':
    raise SystemExit(main())
