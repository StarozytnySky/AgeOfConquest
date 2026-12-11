"""Offline regression tests for canonical exporter validation (not the C# decoder)."""
import hashlib
import importlib.util
from pathlib import Path
import sys
import unittest
import zlib


def load(name,file):
    spec = importlib.util.spec_from_file_location(name,Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


ck = load('stream_test_import','import-ck-art.py')
verify = load('stream_test_verify','verify-ck-atlas-streaming.py')


class AtlasStreamingTests(unittest.TestCase):
    def setUp(self):
        self.png = ck.png_bytes(2,2,bytes([10,20,30,254,40,50,60,255,70,80,90,128,100,110,120,0]))
        self.digest = hashlib.sha256(self.png).hexdigest()

    def test_exact_rgba_and_team_marker(self):
        value = verify.verify_png(self.png,2,2,self.digest,False)
        self.assertEqual(value['alpha_254'],1)
        self.assertEqual(value['resident_bytes'],16)

    def test_exact_alpha_and_memory(self):
        value = verify.verify_png(self.png,2,2,self.digest,True)
        self.assertEqual(value['resident_bytes'],4)
        self.assertEqual(value['rgba_bytes'],16)

    def test_digest_rejected(self):
        with self.assertRaises(ValueError):
            verify.verify_png(self.png,2,2,'0'*64,False)

    def test_crc_rejected_even_with_matching_digest(self):
        damaged = bytearray(self.png)
        damaged[-1] ^= 1
        with self.assertRaises(ValueError):
            verify.verify_png(bytes(damaged),2,2,hashlib.sha256(damaged).hexdigest(),True)

    def test_invalid_bounds(self):
        with self.assertRaises(ValueError):
            verify.verify_png(self.png,4097,2,self.digest,False)
        with self.assertRaises(ValueError):
            verify.verify_png(self.png,2,3,self.digest,False)


if __name__ == '__main__':
    unittest.main()
