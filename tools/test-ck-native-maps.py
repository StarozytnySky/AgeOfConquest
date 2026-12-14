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


assembly_spec = importlib.util.spec_from_file_location("native_assembly_audit", Path(__file__).with_name("inspect-ck-native-world.py"))
assembly = importlib.util.module_from_spec(assembly_spec)
assembly_spec.loader.exec_module(assembly)


footprint_spec = importlib.util.spec_from_file_location("native_footprint_audit", Path(__file__).with_name("inspect-ck-native-footprints.py"))
footprints = importlib.util.module_from_spec(footprint_spec)
footprint_spec.loader.exec_module(footprints)


class NativeMapTests(unittest.TestCase):
    def test_native_footprint_center_and_bounds(self):
        raw = bytearray(struct.pack("<4s4I", b"DIRG", 16, 1, 2048, 2048) + bytes(2048))
        for x, y in ((63, 64), (65, 66)):
            bit = y * 128 + x
            raw[20 + bit // 8] |= 1 << (bit % 8)
        points, metadata = footprints.mask_summary(bytes(raw))
        self.assertEqual(points, [(-1, 0), (1, 2)])
        self.assertEqual(metadata["centered_bounds"], [-1, 0, 1, 2])
        self.assertEqual(metadata["blocked"], 2)

    def test_native_footprint_overlap_clips_edges(self):
        raw = struct.pack("<4s4I", b"DIRG", 16, 1, 128, 128) + bytes([1] + [0]*7)
        candidate = footprints.compare_centered_mask([(0, 0), (-8, 0)], raw, 128, 128, 0, 0)
        self.assertEqual(candidate, dict(dx=0, dy=0, in_bounds=1, overlap=1))

    def fixture(self, count):
        raw = bytearray(count * 512)
        struct.pack_into("<4sII", raw, 0, b"HPFS", 512, count)
        return raw

    def inode(self, raw, index, length, depth, pointers):
        struct.pack_into("<II" + "I" * len(pointers), raw, index * 512, length, depth, *pointers)

    def test_diagnostic_navigation_does_not_double_count_water_and_pass(self):
        # 128 x 128 source units = one coarse cell and 64 fine samples.
        raw_pass = struct.pack("<4s4I", b"DIRG", 16, 1, 128, 128) + bytes([0x81] + [0]*7)
        raw_terrain = struct.pack("<4s4I", b"DIRG", 64, 4, 128, 128) + bytes([0x0d, 0])
        result = assembly.coarse_navigation(raw_pass, raw_terrain, 128, 128)
        self.assertEqual(result["cells"], 1)
        self.assertEqual(result["both"], 1)
        self.assertEqual(result["blocked"], 1)
        self.assertEqual(result["fineBlocked"], 17)
        self.assertEqual(result["fineClear"], 47)

    def test_diagnostic_navigation_retains_fine_clear_cells(self):
        raw_pass = struct.pack("<4s4I", b"DIRG", 16, 1, 128, 128) + bytes([1]+[0]*7)
        raw_terrain = struct.pack("<4s4I", b"DIRG", 64, 4, 128, 128) + bytes(2)
        result = assembly.coarse_navigation(raw_pass, raw_terrain, 128, 128)
        self.assertEqual(result["clear"], 0)
        self.assertEqual(result["fineClear"], 63)

    def test_runtime_offsets_cover_exact_source_variants(self):
        code = (Path(__file__).resolve().parents[1] / "Assets/Game/Simulation/NativeWorldAssembly.cs").read_text(encoding="utf-8")
        offsets = assembly.runtime_offsets(code)
        self.assertEqual(len(offsets), 32)
        self.assertEqual(offsets["rwalls2"], [[110,-1],[-110,-1]])
        self.assertEqual(offsets["ggate1"], [[220,110],[-220,-110]])
        self.assertEqual(offsets["gwalls6"], [[-110,8],[110,8]])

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

    def test_object_index_preserves_grouped_objects_and_inclusive_edges(self):
        node = maps.xml(b"<mapobject><settlement id='8' player='16'><group>"
                        b"<scriptobj num='7' class='RVillage' x='0' y='64'/>"
                        b"</group></settlement><scriptobj num='8' class='Crow' x='64' y='0' dir.x='-1'/>"
                        b"</mapobject>", "mapobject")
        self.assertEqual(maps.validate_object_index(node, 64, 64), (2, 1))

    def test_object_index_rejects_runtime_invalid_records(self):
        records = (
            "<scriptobj num='7' class='Crow' x='0' y='0'/><scriptobj num='7' class='Fish' x='0' y='0'/>",
            "<scriptobj num='7' class='Crow' x='65' y='0'/>",
            "<scriptobj num='7' class='Crow' x='0' y='-1'/>",
            "<scriptobj num='7' class='Crow' x='0' y='0' healthperc='2147483648'/>",
            "<scriptobj num='7' class='Crow' x='0' y='0' dir.x='1_0'/>",
            "<scriptobj num='7' class=' ' x='0' y='0'/>",
            "<scriptobj class='Crow' x='0' y='0'/>",
            "<settlement id='8'/><settlement id='8'/>",
            "<settlement id='8' gold='bad'/>",
            "<group><settlement id='8'><scriptobj num='7' class='Crow' x='0' y='0'/></settlement></group>",
        )
        for record in records:
            with self.subTest(record=record), self.assertRaises(ValueError):
                node = maps.xml(("<mapobject>" + record + "</mapobject>").encode(), "mapobject")
                maps.validate_object_index(node, 64, 64)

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
