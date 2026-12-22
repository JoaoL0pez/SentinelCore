"""SVC-07C/D: explicit, read-only Windows observation of one desktop host.

No child-process attribution, cycle measurement, service, elevation or gate approval.
The output is deliberately incompatible with the SVC-07A/B aggregate schema.
"""
import argparse
import ctypes as c
from dataclasses import dataclass
import json
import ntpath
from pathlib import Path
import sys
import time

from contexto_integridade import DESKTOP_EXE

QUERY_AND_SYNC = 0x1000 | 0x00100000
WAIT_TIMEOUT = 258
INTERVAL_NS = 2_000_000_000
MAX_GAP_NS = 5_000_000_000


class FileTime(c.Structure):
    _fields_ = [('low', c.c_uint32), ('high', c.c_uint32)]

    def ticks(self):
        return (self.high << 32) | self.low


class IoCounters(c.Structure):
    _fields_ = [(name, c.c_uint64) for name in ('reads', 'writes', 'other',
                 'read_bytes', 'write_bytes', 'other_bytes')]


class PrivateCounters(c.Structure):
    _fields_ = [('cb', c.c_uint32), ('faults', c.c_uint32)] + [
        (name, c.c_size_t) for name in ('peak_working_set', 'working_set',
        'peak_paged_pool', 'paged_pool', 'peak_nonpaged_pool', 'nonpaged_pool',
        'pagefile', 'peak_pagefile', 'private_usage')]


def bind(dll, name, result, *args):
    fn = getattr(dll, name)
    fn.restype = result
    fn.argtypes = args
    return fn


def same_image(actual, expected):
    # Exact build path, not a basename match; no target enumeration or fallback.
    return ntpath.isabs(actual) and ntpath.isabs(expected) and (
        ntpath.normcase(ntpath.normpath(actual)) == ntpath.normcase(ntpath.normpath(expected)))


@dataclass(frozen=True)
class Sample:
    ns: int
    cpu_100ns: int
    private_bytes: int
    write_transfer_bytes: int


class WindowsHost:
    def __init__(self, pid, expected, *, image_check=same_image):
        if sys.platform != 'win32':
            raise OSError('Windows required')
        k = c.WinDLL('kernel32', use_last_error=True)
        handle = c.c_void_p
        dword = c.c_uint32
        self.close_handle = bind(k, 'CloseHandle', c.c_int, handle)
        self.wait = bind(k, 'WaitForSingleObject', dword, handle, dword)
        self.times = bind(k, 'GetProcessTimes', c.c_int, handle, *([c.POINTER(FileTime)] * 4))
        self.io = bind(k, 'GetProcessIoCounters', c.c_int, handle, c.POINTER(IoCounters))
        self.mem = bind(k, 'K32GetProcessMemoryInfo', c.c_int, handle, c.POINTER(PrivateCounters), dword)
        image = bind(k, 'QueryFullProcessImageNameW', c.c_int, handle, dword, c.POINTER(c.c_wchar), c.POINTER(dword))
        open_process = bind(k, 'OpenProcess', handle, dword, c.c_int, dword)
        self.handle = open_process(QUERY_AND_SYNC, False, pid)
        if not self.handle:
            raise OSError('process unavailable')
        try:
            buf = c.create_unicode_buffer(32768)
            size = dword(len(buf))
            if not image(self.handle, 0, buf, c.byref(size)) or not image_check(buf.value, expected):
                raise OSError('unexpected executable')
            self.assert_live()
        except BaseException:
            self.close()
            raise

    def assert_live(self):
        if self.wait(self.handle, 0) != WAIT_TIMEOUT:
            raise OSError('process ended or unavailable')

    def creation_ticks(self):
        self.assert_live()
        creation, exit_time, kernel, user = (FileTime() for _ in range(4))
        if not self.times(self.handle, c.byref(creation), c.byref(exit_time), c.byref(kernel), c.byref(user)):
            raise OSError('creation time unavailable')
        self.assert_live()
        return creation.ticks()

    def sample(self):
        self.assert_live()
        creation, exit_time, kernel, user = (FileTime() for _ in range(4))
        io, mem = IoCounters(), PrivateCounters()
        mem.cb = c.sizeof(mem)
        if not self.times(self.handle, c.byref(creation), c.byref(exit_time), c.byref(kernel), c.byref(user)):
            raise OSError('CPU unavailable')
        if not self.io(self.handle, c.byref(io)) or not self.mem(self.handle, c.byref(mem), mem.cb):
            raise OSError('I/O or memory unavailable')
        self.assert_live()
        return Sample(time.monotonic_ns(), kernel.ticks() + user.ticks(), mem.private_usage, io.write_bytes)

    def close(self):
        if self.handle:
            self.close_handle(self.handle)
            self.handle = None

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()


def summarize(samples):
    if not 2 <= len(samples) <= 1802:
        raise ValueError('invalid sample count')
    for s in samples:
        if not isinstance(s, Sample) or any(type(v) is not int or v < 0 for v in (
            s.ns, s.cpu_100ns, s.private_bytes, s.write_transfer_bytes)):
            raise ValueError('invalid sample')
    for a, b in zip(samples, samples[1:]):
        if b.ns <= a.ns or b.cpu_100ns < a.cpu_100ns or b.write_transfer_bytes < a.write_transfer_bytes:
            raise ValueError('counter or clock regression')
    first, last = samples[0], samples[-1]
    elapsed = last.ns - first.ns
    cpu = last.cpu_100ns - first.cpu_100ns
    writes = last.write_transfer_bytes - first.write_transfer_bytes
    gaps = [b.ns - a.ns for a, b in zip(samples, samples[1:])]
    return {'schema': 'sentinelcore-host-observation-1', 'scope': 'desktop_host_only',
            'elapsed_ms': elapsed // 1_000_000, 'samples': len(samples),
            'max_gap_ms': max(gaps) // 1_000_000,
            'gaps_over_5s': sum(g > MAX_GAP_NS for g in gaps),
            'cpu_ms': cpu / 10000, 'average_millicores': round(cpu * 100000 / elapsed, 3),
            'peak_sampled_private_bytes': max(s.private_bytes for s in samples),
            'write_transfer_bytes': writes,
            'coverage_complete': False, 'gate_approved': False}


def observe(read, seconds, now=time.monotonic_ns, sleep=time.sleep, *, progress=None):
    if type(seconds) is not int or not 60 <= seconds <= 3600:
        raise ValueError('invalid duration')
    samples = [read()]
    deadline = samples[0].ns + seconds * 1_000_000_000
    if progress is not None:
        progress(0, seconds)
    while samples[-1].ns < deadline:
        target = min(deadline, samples[-1].ns + INTERVAL_NS)
        sleep(max(0, (target - now()) / 1_000_000_000))
        samples.append(read())
        if samples[-1].ns <= samples[-2].ns or len(samples) > 1802:
            raise ValueError('invalid sampling cadence')
        if progress is not None:
            progress(min(seconds, (samples[-1].ns - samples[0].ns) // 1_000_000_000), seconds)
    return summarize(samples)


def console_progress():
    """Throttled stderr only; keep stdout exclusively machine-readable JSON."""
    last = -10

    def report(elapsed, total):
        nonlocal last
        if elapsed == total or elapsed >= last + 10:
            print(f"Medicao: {elapsed}/{total} s", file=sys.stderr, flush=True)
            last = elapsed
    return report


def main(argv=None):
    parser = argparse.ArgumentParser(description='Observacao parcial do processo principal, sem elevacao.')
    parser.add_argument('--pid', required=True, type=int)
    parser.add_argument('--seconds', type=int, default=60)
    parser.add_argument('--progress', action='store_true', help='Progresso no stderr')
    args = parser.parse_args(argv)
    if not 0 < args.pid <= 0xffffffff or not 60 <= args.seconds <= 3600:
        parser.error('PID ou duracao invalida (60 a 3600 segundos)')
    expected = str(Path(__file__).resolve().parents[1] / DESKTOP_EXE)
    try:
        with WindowsHost(args.pid, expected) as host:
            result = observe(host.sample, args.seconds, progress=console_progress() if args.progress else None)
    except KeyboardInterrupt:
        print('Observacao cancelada; nenhum resultado emitido.', file=sys.stderr)
        return 130
    except (OSError, ValueError, AttributeError):
        print('Observacao indisponivel; confira Windows, processo e caminho do build. Nenhum resultado emitido.', file=sys.stderr)
        return 2
    print(json.dumps(result, sort_keys=True, allow_nan=False))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
