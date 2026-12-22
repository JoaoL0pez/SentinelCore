"""PROT-03A: inert package parsing and digest checks, never a production updater."""
import hashlib
import hmac
import json
import unittest
from datetime import datetime, timezone

from test_protection_contract_lab import Fixture, assess


FIELDS = {'schema', 'version', 'expires', 'size', 'sha256'}


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError('duplicate')
        result[key] = value
    return result


def evaluate(metadata, payload, current, now, *, trusted_origin=False, clock_trusted=False):
    """Only synthetic bytes; trusted_origin is injected, not cryptographic proof."""
    if type(metadata) is not bytes or not 1 <= len(metadata) <= 1024:
        return 'metadata_rejected'
    if type(payload) is not bytes or not 1 <= len(payload) <= 1024:
        return 'size_rejected'
    try:
        obj = json.loads(metadata.decode('utf-8'), object_pairs_hook=unique_object)
        if type(obj) is not dict or set(obj) != FIELDS:
            return 'metadata_rejected'
        if type(obj['schema']) is not int or obj['schema'] != 1:
            return 'schema_rejected'
        if type(obj['size']) is not int or obj['size'] != len(payload):
            return 'size_rejected'
        digest = obj['sha256']
        if type(digest) is not str or len(digest) != 64 or any(c not in '0123456789abcdef' for c in digest):
            return 'metadata_rejected'
        expires = datetime.strptime(obj['expires'], '%Y-%m-%dT%H:%M:%SZ').replace(tzinfo=timezone.utc)
        if expires.strftime('%Y-%m-%dT%H:%M:%SZ') != obj['expires']:
            return 'metadata_rejected'
    except (ValueError, TypeError, UnicodeError, RecursionError):
        return 'metadata_rejected'
    if type(current) is not int or current < 0:
        return 'version_invalid'
    candidate = Fixture(obj['version'], expires, len(payload),
                        authenticated=trusted_origin is True,
                        intact=hmac.compare_digest(digest, hashlib.sha256(payload).hexdigest()))
    return assess(candidate, current, now, clock_trusted is True)


class IntelligencePackageLabTests(unittest.TestCase):
    def setUp(self):
        self.now = datetime(2026, 12, 4, tzinfo=timezone.utc)
        self.payload = b'inert-example'
        self.meta = dict(schema=1, version=2, expires='2026-12-05T00:00:00Z',
                         size=len(self.payload), sha256=hashlib.sha256(self.payload).hexdigest())

    def run_case(self, expected, metadata=None, payload=None, current=1, origin=True, clock=True):
        self.assertEqual(expected, evaluate(json.dumps(self.meta).encode() if metadata is None else metadata,
            self.payload if payload is None else payload, current, self.now,
            trusted_origin=origin, clock_trusted=clock))

    def test_valid(self): self.run_case('fixture_eligible')
    def test_origin_default(self): self.run_case('origin_rejected', origin=False)
    def test_origin_wrong_type(self): self.run_case('origin_rejected', origin=1)
    def test_clock(self): self.run_case('clock_unknown', clock=False)
    def test_tampered_payload(self): self.run_case('integrity_rejected', payload=b'X'+self.payload[1:])
    def test_truncated_payload(self): self.run_case('size_rejected', payload=self.payload[:-1])
    def test_empty_payload(self): self.run_case('size_rejected', payload=b'')
    def test_large_payload(self): self.run_case('size_rejected', payload=b'x'*1025)
    def test_large_metadata(self): self.run_case('metadata_rejected', metadata=b'x'*1025)
    def test_invalid_utf8(self): self.run_case('metadata_rejected', metadata=b'\xff')
    def test_duplicate(self): self.run_case('metadata_rejected', metadata=b'{"schema":1,"schema":1}')
    def test_extra_field(self):
        self.meta['extra'] = 1
        self.run_case('metadata_rejected')
    def test_missing_field(self):
        del self.meta['sha256']
        self.run_case('metadata_rejected')
    def test_schema(self):
        self.meta['schema'] = True
        self.run_case('schema_rejected')
    def test_bad_digest(self):
        self.meta['sha256'] = 'g'*64
        self.run_case('metadata_rejected')
    def test_expired(self):
        self.meta['expires'] = '2026-12-04T00:00:00Z'
        self.run_case('expired')
    def test_bad_expiry(self):
        self.meta['expires'] = '2026-12-05'
        self.run_case('metadata_rejected')
    def test_downgrade(self): self.run_case('version_not_newer', current=3)
    def test_invalid_current(self): self.run_case('version_invalid', current=True)
    def test_invalid_version(self):
        self.meta['version'] = True
        self.run_case('version_invalid')
