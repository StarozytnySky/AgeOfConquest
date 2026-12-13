#!/usr/bin/env python3
"""Synthetic coverage for the native HPFS reader and local map catalog."""
import importlib.util
import json
from pathlib import Path
import struct
import tempfile
import unittest

spec = importlib.util.spec_from_file_location("native_maps", Path(__file__).with_name("prepare-ck-maps.py"))
maps = importlib.util.module_from_spec(spec)
spec.loader.exec_module(maps)


class NativeMapTests(unittest.TestCase):
    def fixture(self, count):
        raw = bytearray(count * 512)
        struct.pack_into("<4sII", raw, 0, b"HPFS", 512, count)
        return raw

    def inode(self, raw, index, length, depth, pointers):
        struct.pack_into("<II" + "I" * len(pointers), raw, index * 512, length, depth, *pointers)

    def test_fragmented_direct_inode(self):
        raw = self.fixture(6)
        self.inode(raw, 1, 520, 0, [4, 2])
        raw[4*512:5*512] = b"A" * 512
        raw[2*512:2*512+8] = b"B" * 8
        self.assertEqual(maps.Hpfs(raw).read(1), b"A" * 512 + b"B" * 8)

    def test_indirect_inode_and_partial_tail(self):
        raw = self.fixture(136)
        ids = list(range(4, 133))
        self.inode(raw, 1, 128*512 + 17, 1, [2, 3])
        struct.pack_into("<128I", raw, 2*512, *ids[:128])
        struct.pack_into("<I", raw, 3*512, ids[-1])
        for i, index in enumerate(ids):
            raw[index*512:(index+1)*512] = bytes([i]) * 512
        self.assertEqual(maps.Hpfs(raw).read(1), b"".join(bytes([i])*512 for i in range(128)) + bytes([128])*17)

    def test_duplicate_and_out_of_range_sectors_rejected(self):
        for pointers in ([2, 2], [2, 6], [1, 2], [2, 0]):
            with self.subTest(pointers=pointers):
                raw = self.fixture(6)
                self.inode(raw, 1, 1024, 0, pointers)
                with self.assertRaises(ValueError):
                    maps.Hpfs(raw).read(1)

    def test_unsupported_inode_depth_rejected(self):
        raw = self.fixture(4)
        self.inode(raw, 1, 4, 2, [2])
        with self.assertRaises(ValueError):
            maps.Hpfs(raw).read(1)

    def test_directory_entry_and_unsafe_names(self):
        for name, valid in ((b"map.xml", True), (b"../bad", False), (b"a\\\\b", False), (b"..", False)):
            with self.subTest(name=name):
                raw = self.fixture(5)
                entry = struct.pack("<IHH", 3, 0, len(name)) + name
                self.inode(raw, 1, len(entry), 0, [2])
                raw[1024:1024+len(entry)] = entry
                if valid:
                    self.assertEqual(maps.Hpfs(raw).directory(1), {"map.xml": (3, 0)})
                else:
                    with self.assertRaises(ValueError):
                        maps.Hpfs(raw).directory(1)

    def test_truncated_sector_rejected(self):
        raw = self.fixture(4)
        self.inode(raw, 1, 8, 0, [3])
        with self.assertRaises(ValueError):
            maps.Hpfs(raw[:3*512+4]).read(1)

    def test_grid_size_and_bit_depth(self):
        data = struct.pack("<4s4I", b"DIRG", 64, 4, 128, 128) + b"\x12\x34"
        self.assertEqual(maps.grid_header(data, "Terrain.terrain.grid", 128, 128)["columns"], 2)
        with self.assertRaises(ValueError):
            maps.grid_header(data[:-1], "Terrain.terrain.grid", 128, 128)
        with self.assertRaises(ValueError):
            maps.grid_header(data, "Terrain.decor.grid", 128, 128)

    def test_low_nibble_first_and_row_order(self):
        raw = struct.pack("<4s4I", b"DIRG", 64, 4, 128, 128) + b"\x21\x43"
        self.assertEqual(list(maps.grid_samples(raw, "Terrain.terrain.grid", 128, 128)), [1,2,3,4])

    def test_low_bit_first_with_partial_byte(self):
        raw = struct.pack("<4s4I", b"DIRG", 16, 1, 48, 16) + b"\xfd"
        self.assertEqual(list(maps.grid_samples(raw, "Terrain.pass.grid", 48, 16)), [1,0,1])

    def test_unsigned_byte_and_little_endian_word(self):
        raw = struct.pack("<4s4I", b"DIRG", 32, 8, 64, 32) + b"\x80\xff"
        self.assertEqual(list(maps.grid_samples(raw, "Terrain.height.grid", 64, 32)), [128,255])
        raw = struct.pack("<4s4I", b"DIRG", 64, 16, 128, 64) + b"\x34\x12\xff\xff"
        self.assertEqual(list(maps.grid_samples(raw, "Terrain.decor.grid", 128, 64)), [4660,65535])

    def test_grid_sample_decoder_rejects_bad_length(self):
        raw = struct.pack("<4s4I", b"DIRG", 64, 4, 128, 128) + b"\x21"
        with self.assertRaises(ValueError):
            list(maps.grid_samples(raw, "Terrain.terrain.grid", 128, 128))

    def test_xml_entity_declaration_rejected(self):
        with self.assertRaises(ValueError):
            maps.xml(b'<!DOCTYPE game [<!ENTITY x "x">]><game>&x;</game>', "game")

    def test_invalid_catalog_id_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            pack = Path(temp)
            (pack/"catalog.json").write_text(json.dumps({"schema":1,"maps":[{"id":"../unsafe"}]}))
            with self.assertRaises(ValueError):
                maps.verify(pack)

    def test_catalog_cannot_claim_playability(self):
        with tempfile.TemporaryDirectory() as temp:
            pack = Path(temp)
            (pack/"catalog.json").write_text(json.dumps({"schema":1,"maps":[{"id":"0"*24,"playable":True}]}))
            with self.assertRaises(ValueError):
                maps.verify(pack)


if __name__ == "__main__":
    unittest.main()
