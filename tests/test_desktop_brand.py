"""DESK-06D: static contracts; Windows icon rendering remains a manual gate."""
import re
import struct
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import build_desktop as d
from contexto_integridade import fingerprint


class DesktopBrandTests(unittest.TestCase):
    project = d.ROOT / d.PROJECT
    assets = project / 'Assets'

    def test_svg_local_closed_geometry(self):
        # Identidade orbital aprovada (Dev, 2026-12-28): cubo facetado em
        # hexagono ciano, diamante luminoso e orbita turquesa, tudo local.
        root = ET.parse(self.assets / 'sentinelcore.svg').getroot()
        ns = '{http://www.w3.org/2000/svg}'
        self.assertEqual(root.tag, ns + 'svg')
        self.assertEqual(root.get('viewBox'), '0 0 260 260')
        text = (self.assets / 'sentinelcore.svg').read_text(encoding='utf-8')
        for forbidden in ('<script', 'http://', 'https://', 'href', '@import'):
            self.assertNotIn(forbidden, text.replace(
                'xmlns="http://www.w3.org/2000/svg"', ''))
        classes = {x.get('class') for x in root.iter() if x.get('class')}
        self.assertEqual(classes, {'orbit-spin', 'diamond'})

    def test_panel_mark_matches_source_and_keeps_visible_name(self):
        # DESK-63 + identidade orbital: a logo do painel reusa a geometria
        # do asset fonte (orbita/hexagono/cubo/diamante), sem redesenho;
        # ids de gradiente ganham sufixo -brand para nao colidir.
        html = d.render_desktop()
        match = re.search(r'<div class="brand">(<svg.*?</svg>)<div><strong>SentinelCore</strong>', html, re.S)
        self.assertIsNotNone(match)
        ns = '{http://www.w3.org/2000/svg}'
        source = ET.parse(self.assets/'sentinelcore.svg').getroot()
        panel = ET.fromstring(match[1])
        self.assertEqual(panel.get('class'), 'brand-logo')
        self.assertEqual(panel.get('viewBox'), source.get('viewBox'))
        def geometry(root):
            return sorted(
                (x.tag, x.get('points') or x.get('d') or '',
                 x.get('cx') or '', x.get('cy') or '', x.get('r') or '')
                for x in root.iter()
                if x.tag in (ns+'polygon', ns+'path', ns+'circle'))
        self.assertEqual(geometry(panel), geometry(source))
        self.assertIn("connect-src 'none'", html)

    def test_png_and_icon_directory_bounds(self):
        png = (self.assets/'sentinelcore.png').read_bytes()
        self.assertEqual(png[:16], b'\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR')
        self.assertEqual(struct.unpack_from('>II',png,16), (256,256))
        ico = (self.assets/'sentinelcore.ico').read_bytes()
        self.assertEqual(struct.unpack_from('<HHH', ico), (0,1,9))
        end = 6 + 9*16
        sizes = []
        for i in range(9):
            w,h,_,reserved,planes,bits,length,offset = struct.unpack_from('<BBBBHHII',ico,6+i*16)
            w,h=w or 256,h or 256
            self.assertEqual((w,reserved,bits),(h,0,32))
            self.assertIn(planes,(0,1))
            self.assertEqual(offset,end)
            self.assertGreater(length,24)
            end=offset+length
            self.assertLessEqual(end,len(ico))
            self.assertEqual(ico[offset:offset+8],png[:8])
            self.assertEqual(struct.unpack_from('>II',ico,offset+16),(w,h))
            sizes.append(w)
        self.assertEqual(end,len(ico))
        self.assertEqual(sizes,[16,20,24,32,40,48,64,128,256])

    def test_wpf_and_apphost_share_embedded_icon(self):
        proj = ET.parse(self.project/'SentinelCore.Desktop.csproj').getroot()
        icon = 'Assets/sentinelcore.ico'
        self.assertEqual(proj.findtext('./PropertyGroup/ApplicationIcon'),icon)
        self.assertEqual([x.attrib['Include'] for x in proj.findall('./ItemGroup/Resource')],[icon])
        window = ET.parse(self.project/'MainWindow.xaml').getroot()
        self.assertEqual(window.attrib['Icon'],icon)
        self.assertTrue((self.project/icon).is_file())

    def test_assets_are_in_technical_fingerprint(self):
        with tempfile.TemporaryDirectory() as td:
            p = Path(td)/d.PROJECT/'Assets'; p.mkdir(parents=True)
            previous = fingerprint(td)
            for ext in ('svg','png','ico'):
                (p/('mark.'+ext)).write_bytes(b'fixture')
                current = fingerprint(td)
                self.assertNotEqual(previous,current)
                previous = current


if __name__ == '__main__':
    unittest.main()
