"""Loopback-only integration checks using fictitious mock credentials."""
import http.client
from pathlib import Path
import sys
import threading
import unittest
from http.server import ThreadingHTTPServer
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import mock_server as m

class MockAuthTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = ThreadingHTTPServer(('127.0.0.1', 0), m.H)
        cls.thread = threading.Thread(target=cls.server.serve_forever, daemon=True)
        cls.thread.start()
    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown(); cls.server.server_close(); cls.thread.join()
    def request(self, path, token=None, method='GET', extra=None):
        headers = dict(extra or {})
        if token is not None: headers['X-Token'] = token
        c = http.client.HTTPConnection('127.0.0.1', self.server.server_port, timeout=5)
        try:
            c.request(method, path, headers=headers)
            r = c.getresponse(); return r.status, r.read(), dict(r.getheaders())
        finally: c.close()
    def test_public_shell(self):
        status, body, headers = self.request('/')
        self.assertEqual(status, 200)
        self.assertEqual(headers['Referrer-Policy'], 'no-referrer')
        self.assertNotIn(m.MOCK_TOKEN.encode(), body)
    def test_ping(self):
        self.assertEqual(self.request('/api/ping')[0],403)
        self.assertEqual(self.request('/api/ping',m.MOCK_TOKEN)[0],200)
    def test_minimized_history_download(self):
        import json
        path = '/api/historico/exportar'
        self.assertEqual(self.request(path)[0], 403)
        self.assertEqual(self.request(path, m.MOCK_TOKEN, 'POST')[0], 405)
        status, raw, headers = self.request(path, m.MOCK_TOKEN)
        self.assertEqual(status, 200)
        data = json.loads(raw)
        self.assertEqual(data['exportados'], 1)
        self.assertEqual(data['omitidos_legados'], 1)
        self.assertEqual(data['itens'][0]['execucao_id'], '7e83acbd-698b-4ebf-8863-7342e5c08aba')
        self.assertIsNone(data['itens'][0]['subetapas'])
        for private in ('usuario', 'estacao', 'resumo', 'titulo', 'suporte.ti', 'PC-FINANCEIRO'):
            self.assertNotIn(private.encode(), raw)
        self.assertEqual(headers['Cache-Control'], 'no-store')

    def test_query_rejected(self):
        self.assertEqual(self.request('/api/status?t='+m.MOCK_TOKEN,m.MOCK_TOKEN)[0],403)
        self.assertEqual(self.request('/api/status?T=')[0],403)
    def test_origin_and_host(self):
        self.assertEqual(self.request('/api/status',m.MOCK_TOKEN,extra={'Origin':'http://example.invalid'})[0],403)
        self.assertEqual(self.request('/api/status',m.MOCK_TOKEN,extra={'Host':'example.invalid'})[0],403)
        self.assertEqual(self.request('/api/status',m.MOCK_TOKEN,extra={'Origin':f'http://127.0.0.1:{self.server.server_port}'})[0],200)
    def test_file(self):
        path='/arquivo/PC-FINANCEIRO-03_2026-11-29_18-40.html'
        self.assertEqual(self.request(path)[0],403)
        self.assertEqual(self.request(path,m.MOCK_TOKEN)[0],200)
    def test_unauthenticated_post(self):
        self.assertEqual(self.request('/api/executar',method='POST')[0],403)
        self.assertEqual(self.request('/api/cancelar',m.MOCK_TOKEN)[0],405)
