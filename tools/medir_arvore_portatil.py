"""SVC-07E/F: bounded partial observation of a stable WebView2 descendant cohort.
No complete attribution, no arbitrary process counter reads or privileged actions.
"""
import argparse
from contextlib import ExitStack
import ctypes as c
from dataclasses import dataclass
import json
import ntpath
from pathlib import Path
import sys
import time

from contexto_integridade import DESKTOP_EXE
from medir_recursos_portatil import WindowsHost, Sample, bind, observe, summarize, console_progress

WEBVIEW = 'msedgewebview2.exe'
MAX_COHORT = 64
MAX_SNAPSHOT = 65536


class ProcessEntry(c.Structure):
    _fields_ = [('size', c.c_uint32), ('usage', c.c_uint32), ('pid', c.c_uint32),
                ('heap', c.c_size_t), ('module', c.c_uint32), ('threads', c.c_uint32),
                ('parent', c.c_uint32), ('priority', c.c_int32), ('flags', c.c_uint32),
                ('name', c.c_wchar * 260)]


@dataclass(frozen=True)
class Entry:
    pid: int
    parent: int
    name: str


def snapshot():
    if sys.platform != 'win32':
        raise OSError('Windows required')
    k = c.WinDLL('kernel32', use_last_error=True)
    handle, dword = c.c_void_p, c.c_uint32
    create = bind(k, 'CreateToolhelp32Snapshot', handle, dword, dword)
    first = bind(k, 'Process32FirstW', c.c_int, handle, c.POINTER(ProcessEntry))
    advance = bind(k, 'Process32NextW', c.c_int, handle, c.POINTER(ProcessEntry))
    close = bind(k, 'CloseHandle', c.c_int, handle)
    h = create(2, 0)  # process metadata only
    if not h or h == c.c_void_p(-1).value:
        raise OSError('snapshot unavailable')
    try:
        row = ProcessEntry()
        row.size = c.sizeof(row)
        if not first(h, c.byref(row)):
            raise OSError('empty snapshot')
        result = []
        while True:
            result.append(Entry(row.pid, row.parent, row.name))
            if len(result) > MAX_SNAPSHOT:
                raise ValueError('snapshot limit')
            row.size = c.sizeof(row)
            if not advance(h, c.byref(row)):
                if c.get_last_error() != 18:  # ERROR_NO_MORE_FILES
                    raise OSError('snapshot incomplete')
                return result
    finally:
        close(h)


def cohort(entries, root):
    """Follow only named WebView2 children of the exact root or admitted peers."""
    if not 0 < len(entries) <= MAX_SNAPSHOT:
        raise ValueError('snapshot limit')
    indexed = {r.pid: r for r in entries}
    if len(indexed) != len(entries) or root not in indexed:
        raise ValueError('ambiguous snapshot or missing root')
    if indexed[root].name.casefold() != 'sentinelcore.exe':
        raise ValueError('unexpected root')
    children = {}
    for row in entries:
        if row.pid != root and row.pid > 0:
            children.setdefault(row.parent, []).append(row)
    ordered = [(root, None)]
    admitted = {root}
    for pid, _ in ordered:
        for row in sorted(children.get(pid, ()), key=lambda r: r.pid):
            if row.name.casefold() != WEBVIEW:
                continue  # never open unrelated executables or traverse their branches
            if row.pid in admitted or len(ordered) >= MAX_COHORT:
                raise ValueError('ambiguous or oversized cohort')
            admitted.add(row.pid)
            ordered.append((row.pid, pid))
    if len(ordered) == 1:
        raise ValueError('no attributable WebView2 descendants observed')
    return tuple(ordered)


def webview_image(actual, expected):
    # Name and ancestry are observational heuristics, not publisher authentication.
    return expected == WEBVIEW and ntpath.isabs(actual) and ntpath.basename(actual).casefold() == WEBVIEW


def measure(root, expected, seconds, *, read_snapshot=snapshot, open_host=WindowsHost,
            now=time.monotonic_ns, sleep=time.sleep, details=False, progress=None):
    if type(seconds) is not int or not 60 <= seconds <= 3600:
        raise ValueError('invalid duration')
    with ExitStack() as stack:
        host = stack.enter_context(open_host(root, expected))
        initial = cohort(read_snapshot(), root)
        handles = {root: host}
        creations = {root: host.creation_ticks()}
        for pid, parent in initial[1:]:
            proc = stack.enter_context(open_host(pid, WEBVIEW, image_check=webview_image))
            created = proc.creation_ticks()
            if not created > creations[parent]:
                raise ValueError('child creation order inconsistent')
            handles[pid], creations[pid] = proc, created

        def check():
            if cohort(read_snapshot(), root) != initial:
                raise ValueError('cohort changed')
            for proc in handles.values():
                proc.assert_live()

        previous = {}
        traces = {pid: [] for pid in handles} if details else None
        def sample():
            check()
            metrics = {pid: proc.sample() for pid, proc in handles.items()}
            check()
            for pid, s in metrics.items():
                if pid in previous:
                    a = previous[pid]
                    if s.ns <= a.ns or s.cpu_100ns < a.cpu_100ns or s.write_transfer_bytes < a.write_transfer_bytes:
                        raise ValueError('individual counter regression')
                previous[pid] = s
            stamp = now()
            if traces is not None:
                for pid, s in metrics.items():
                    traces[pid].append(Sample(stamp, s.cpu_100ns, s.private_bytes, s.write_transfer_bytes))
            return Sample(stamp, sum(s.cpu_100ns for s in metrics.values()),
                          sum(s.private_bytes for s in metrics.values()),
                          sum(s.write_transfer_bytes for s in metrics.values()))

        result = observe(sample, seconds, now, sleep, progress=progress)
        result.update(schema='sentinelcore-cohort-observation-1', scope='stable_host_webview_descendants_only',
                      webview_processes=len(handles)-1, attribution_verified=False)
        if traces is not None:
            result.update(schema='sentinelcore-cohort-observation-2',
                          breakdown=breakdown(tuple(traces.values())))
        return result


def breakdown(traces):
    """Same sampling rounds for all rows; anonymous labels local to this window."""
    def project(series):
        r = summarize(series)
        return {k: r[k] for k in ('cpu_ms', 'average_millicores',
                                 'peak_sampled_private_bytes', 'write_transfer_bytes')}

    if not 2 <= len(traces) <= MAX_COHORT:
        raise ValueError('invalid trace count')
    # Validate individual series before combining; no masking of regressions.
    rows = [project(series) for series in traces]
    stamps = tuple(s.ns for s in traces[0])
    if any(tuple(s.ns for s in series) != stamps for series in traces[1:]):
        raise ValueError('unaligned samples')
    combined = [Sample(stamp, sum(s.cpu_100ns for s in group),
                       sum(s.private_bytes for s in group),
                       sum(s.write_transfer_bytes for s in group))
                for stamp, group in zip(stamps, zip(*traces[1:]))]
    return {'host': rows[0], 'webview_combined': project(combined),
            'webview_members': [dict(slot=i, **row) for i, row in enumerate(rows[1:], 1)]}


def main(argv=None):
    parser = argparse.ArgumentParser(description='Observacao parcial de coorte WebView2 estavel, sem elevacao.')
    parser.add_argument('--pid', required=True, type=int)
    parser.add_argument('--seconds', type=int, default=60)
    parser.add_argument('--details', action='store_true', help='Detalhamento anonimo (schema 2)')
    parser.add_argument('--progress', action='store_true', help='Progresso no stderr')
    args = parser.parse_args(argv)
    if not 0 < args.pid <= 0xffffffff or not 60 <= args.seconds <= 3600:
        parser.error('PID ou duracao invalida (60 a 3600 segundos)')
    expected = str(Path(__file__).resolve().parents[1] / DESKTOP_EXE)
    try:
        result = measure(args.pid, expected, args.seconds, details=args.details,
                         progress=console_progress() if args.progress else None)
    except KeyboardInterrupt:
        print('Observacao cancelada; nenhum resultado emitido.', file=sys.stderr)
        return 130
    except (OSError, ValueError, AttributeError):
        print('Coorte indisponivel ou alterada; nenhum resultado emitido.', file=sys.stderr)
        return 2
    print(json.dumps(result, sort_keys=True, allow_nan=False))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
