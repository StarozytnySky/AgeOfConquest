"""Regression tests for local CK audio export without game data."""
import importlib.util
import io
import struct
import hashlib
import json
import tempfile
from pathlib import Path
import sys
import unittest
import wave
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("audio_export_test", Path(__file__).with_name("prepare-ck-audio.py"))
audio = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audio
spec.loader.exec_module(audio)


class AudioExportTests(unittest.TestCase):
    def make_wav(self, channels=1, rate=22050, width=2, pcm=b"\x00\x80\xff\x7f"):
        stream = io.BytesIO()
        with wave.open(stream, "wb") as w:
            w.setnchannels(channels)
            w.setsampwidth(width)
            w.setframerate(rate)
            w.writeframes(pcm)
        return stream.getvalue()

    def test_exact_pcm(self):
        for channels in (1, 2):
            with self.subTest(channels=channels):
                pcm, count, rate, frames = audio.decode_pcm(self.make_wav(channels))
                self.assertEqual(pcm, b"\x00\x80\xff\x7f")
                self.assertEqual((count, rate, frames), (channels, 22050, 2 // channels))

    def test_reject_unsupported_geometry(self):
        for args in (dict(width=1), dict(rate=8000), dict(channels=3, pcm=bytes(6)), dict(pcm=b"")):
            with self.subTest(args=args), self.assertRaises(ValueError):
                audio.decode_pcm(self.make_wav(**args))

    def test_reject_truncation(self):
        with self.assertRaises(ValueError):
            audio.decode_pcm(self.make_wav()[:-2])

    def test_nearest_role_override_and_inheritance(self):
        classes = {
            "parent": ET.fromstring('<class id="Parent"><sounds command="voice" die="death"/></class>'),
            "child": ET.fromstring('<class id="Child" parent="Parent"><sounds command="local"/></class>'),
            "silent": ET.fromstring('<class id="Silent" parent="Child"><sounds command=""/></class>'),
        }
        self.assertEqual(audio.resolve_role(classes, "child", "command"), "local")
        self.assertEqual(audio.resolve_role(classes, "child", "die"), "death")
        self.assertEqual(audio.resolve_role(classes, "silent", "command"), "")
        self.assertIsNone(audio.resolve_role(classes, "child", "attack"))

    def test_cycle_rejected(self):
        classes = {"x": ET.fromstring('<class id="x" parent="x"/>')}
        with self.assertRaises(ValueError):
            audio.resolve_role(classes, "x", "die")

    def test_sound_group_paths_and_weights(self):
        class Pack:
            def read(self, key):
                self.key = key
                return b'<entity><files><sound file="assets/sounds/a.wav" frequency="7"/></files></entity>'
        pack = Pack()
        self.assertEqual(audio.sound_entries(pack, "UnitDeath"), [("SOUNDS\\A.WAV", 7)])
        self.assertEqual(pack.key, "SOUND ENTITIES\\UNITDEATH.XML")
        self.assertEqual(audio.sound_entries(pack, "assets/sounds/b.wav"), [("SOUNDS\\B.WAV", 100)])

    def test_ms_adpcm_fact_and_interleaving(self):
        def chunk(name, body):
            return name + struct.pack("<I", len(body)) + body + (b"\x00" if len(body) % 2 else b"")
        # Stereo, one predictor per channel, 3 samples per block, two initial sample frames.
        fmt = struct.pack("<HHIIHHHHHhh", 2, 2, 22050, 110250, 15, 4, 8, 3, 1, 256, 0)
        block = bytes([0,0]) + struct.pack("<hhhhhh",16,16,100,200,50,150) + bytes([0x1f])
        body = b"WAVE" + chunk(b"fmt ",fmt) + chunk(b"fact",struct.pack("<I",3)) + chunk(b"data",block)
        raw = b"RIFF" + struct.pack("<I",len(body)) + body
        pcm, channels, rate, frames = audio.decode_ms_adpcm(raw)
        self.assertEqual((channels,rate,frames),(2,22050,3))
        self.assertEqual(struct.unpack("<hhhhhh",pcm),(50,150,100,200,116,184))
        with self.assertRaises(ValueError):
            audio.decode_ms_adpcm(raw[:-2])

    def test_verify_music_integrity_and_legacy_compatibility(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            pcm = b"\x00\x80"
            sha = hashlib.sha256(pcm).hexdigest()
            ident = sha[:32]
            (root / (ident + ".pcm")).write_bytes(pcm)
            track = b"OggS" + b"fixture"
            digest = hashlib.sha256(track).hexdigest()
            music = root / ("music-" + digest[:32] + ".ogg")
            music.write_bytes(track)
            manifest = dict(schema=1, clips=[dict(id=ident,sha256=sha,frames=1,channels=1,rate=22050)],
                groups=[dict(id="voice",variants=[dict(id=ident,weight=1)])],
                bindings=[dict(id="unit",command="voice")],
                music=[dict(id=digest[:32],sha256=digest,bytes=len(track))])
            (root / "audio.json").write_text(json.dumps(manifest))
            self.assertEqual(audio.verify(root),1)
            music.write_bytes(b"OggS" + b"changed")
            with self.assertRaises(ValueError):
                audio.verify(root)

    def test_verify_rejects_modified_pcm(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            pcm = b"\x00\x80"
            sha = hashlib.sha256(pcm).hexdigest()
            ident = sha[:32]
            file = root / (ident + ".pcm")
            file.write_bytes(pcm)
            (root / "audio.json").write_text(json.dumps(dict(schema=1,
                clips=[dict(id=ident,sha256=sha,frames=1,channels=1,rate=22050)],
                groups=[dict(id="voice",variants=[dict(id=ident,weight=1)])],
                bindings=[dict(id="unit",command="voice")])))
            self.assertEqual(audio.verify(root), 1)
            file.write_bytes(b"\x00\x00")
            with self.assertRaises(ValueError):
                audio.verify(root)


if __name__ == "__main__":
    unittest.main()
