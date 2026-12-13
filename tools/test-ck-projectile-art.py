"""Regression tests for source projectile exports and offline dependency diagnostics."""
import importlib.util
import json
import io
import struct
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch


def load(name, file):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


fidelity = load("projectile_fidelity", "prepare-ck-fidelity-art.py")
verify = load("projectile_verify", "verify-ck-fidelity-art.py")


class ProjectileTests(unittest.TestCase):
    def test_four_original_variants_require_32_directions_and_matching_shadows(self):
        evidence = dict(bodies=[], shadows=[])
        assets = type("Pack", (), {"read": lambda self, key: b"<entity/>"})()
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            with patch.object(fidelity.extra, "body_clip", return_value={"frames": 512}) as body, \
                 patch.object(fidelity.shadows, "unit_clip", return_value={"entries": [{}] * 512}) as shadow:
                fidelity.export_projectiles(assets, None, path, evidence)
                self.assertEqual(body.call_count, 4)
                self.assertEqual(shadow.call_count, 4)
                self.assertTrue(all(call.kwargs["allowed_directions"] == (32,) for call in body.call_args_list))
                self.assertEqual([x["id"] for x in evidence["bodies"]], ["Arrow1", "Arrow2", "Arrow3", "FireArrow"])

    def test_mismatched_shadow_fails_export(self):
        assets = type("Pack", (), {"read": lambda self, key: b"<entity/>"})()
        with tempfile.TemporaryDirectory() as temp:
            with patch.object(fidelity.extra, "body_clip", return_value={"frames": 512}), \
                 patch.object(fidelity.shadows, "unit_clip", return_value={"entries": [{}] * 511}):
                with self.assertRaises(ValueError):
                    fidelity.export_projectiles(assets, None, Path(temp), dict(bodies=[], shadows=[]))

    @staticmethod
    def direct_effect(before=False, after=False, middle=False):
        """One opaque RGB555 pixel and optional compact empty boundary records."""
        raw = struct.pack("<H",2) + bytes((0,1)) + struct.pack("<H",0x7c00)
        frame = (struct.pack("<4i",2,3,2,3) + b"RLE2" +
                 struct.pack("<2IHI",1,1,3,len(raw)) + bytes(12) + b"pamm" + bytes(4))
        empty = struct.pack("<4i",10,10,0,0)
        records = [empty]*int(before) + [frame] + ([empty,frame] if middle else []) + [empty]*int(after)
        return b"IMGRLE"+struct.pack("<5I",5,0,0,1,len(records))+b"".join(records)+bytes(4),raw

    def test_type5_direct_color_samples(self):
        payload,raw = self.direct_effect()
        sprite,empty = fidelity.effect_sprite(payload,1,1)
        self.assertEqual(empty,0)
        self.assertEqual(sprite.decode(io.BytesIO(raw),0),bytes((255,0,0,255)))

    def test_type5_compact_boundary_records(self):
        for before,after in [(True,False),(False,True),(True,True)]:
            payload,raw = self.direct_effect(before,after)
            sprite,empty = fidelity.effect_sprite(payload,1,1)
            self.assertEqual(empty,int(before)+int(after))
            self.assertEqual(sprite.rows,1)
            self.assertEqual(sprite.decode(io.BytesIO(raw),0),bytes((255,0,0,255)))

    def test_type5_rejects_middle_empty_and_truncation(self):
        payload,_ = self.direct_effect(middle=True)
        with self.assertRaises(ValueError):
            fidelity.effect_sprite(payload,2,1)
        payload,_ = self.direct_effect()
        with self.assertRaises(ValueError):
            fidelity.effect_sprite(payload[:-1],1,1)
        with self.assertRaises(ValueError):
            fidelity.effect_sprite(payload,1,8)

    def test_world_effect_keeps_frame_sum_and_declared_duration(self):
        payload,raw = self.direct_effect(before=True)
        xml = b"""<entity><images><image idx="1" file="heal" drawmode="normal" rows="1" columns="1"/></images><anims>
            <anim name="Heal" frames="3" duration="150"><replace layer="1" image="1" offsetx="-3" offsety="-5"/>
            <frame duration="0"/><frame duration="200"/><frame duration="0"/></anim></anims></entity>"""
        pack = type("Pack", (), {"read":lambda self,key: xml if key.endswith(".XML") else payload})()
        with tempfile.TemporaryDirectory() as temp, patch.object(fidelity,"WORLD_EFFECTS",(("HealEffect","HEAL","HEAL","heal"),)):
            evidence = dict(bodies=[])
            fidelity.export_world_effects(pack,io.BytesIO(raw),Path(temp),evidence)
            clip = evidence["bodies"][0]["clips"][0]
            self.assertEqual((clip["declaredDuration"],clip["frameDuration"],clip["emptyBoundaries"]),(150,200,1))
            desc = json.loads((Path(temp)/"HealEffect"/"idle.json").read_text())
            self.assertEqual((desc["duration"],desc["timelineRows"],desc["entries"][0]["left"],desc["entries"][0]["top"]),(200,[0],-1,-2))

    def test_catapult_complete_body_shadow_grids(self):
        with tempfile.TemporaryDirectory() as temp:
            pack=Path(temp)
            import shutil
            bodies=[]
            shadows=[]
            for pose,rows,directions in (("idle",1,8),("walk",7,1),("attack",14,8)):
                count=rows*directions
                crops=[(0,0,1,1,bytes([0,0,0,255]))]*count
                d=fidelity.extra.write_clip(pack/"Catapult",pose,crops,rows,directions,[55]*rows,list(range(rows)))
                shadow=pack/"shadows"/"Catapult"
                shadow.mkdir(parents=True,exist_ok=True)
                shutil.copyfile(pack/"Catapult"/(pose+".png"),shadow/(pose+".png"))
                (shadow/(pose+".json")).write_text(json.dumps(d),encoding="utf-8")
                bodies.append(dict(pose=pose,frames=count))
                shadows.append(dict(id="Catapult",pose=pose,frames=count))
            (pack/"hud").mkdir()
            (pack/"hud"/"hud.json").write_text(json.dumps(dict(schema=1,entries=[])),encoding="utf-8")
            evidence=dict(schema=1,bodies=[dict(id="Catapult",clips=bodies)],shadows=shadows,hud=[])
            (pack/"fidelity.json").write_text(json.dumps(evidence),encoding="utf-8")
            result=verify.verify(pack)
            self.assertEqual((result["bodyFrames"],result["shadowFrames"]),(127,127))

    def test_catapult_destruction_preview_rejects_missing_shadow(self):
        with tempfile.TemporaryDirectory() as temp:
            pack=Path(temp)
            crops=[(0,0,1,1,bytes([0,0,0,255]))]*80
            fidelity.extra.write_clip(pack/"CatapultDestroy","idle",crops,10,8,[55]*10,list(range(10)))
            evidence=dict(schema=1,bodies=[dict(id="CatapultDestroy",clips=[dict(pose="idle",frames=80)])],
                          shadows=[],hud=[])
            (pack/"fidelity.json").write_text(json.dumps(evidence),encoding="utf-8")
            with self.assertRaisesRegex(ValueError,"Incomplete catapult destruction"):
                verify.verify(pack)

    def test_catapult_destruction_preview_rejects_wrong_timeline(self):
        with tempfile.TemporaryDirectory() as temp:
            pack=Path(temp)
            crops=[(0,0,1,1,bytes([0,0,0,255]))]*80
            d=fidelity.extra.write_clip(pack/"CatapultDestroy","idle",crops,10,8,[50]*10,list(range(10)))
            shadow=pack/"shadows"/"CatapultDestroy"
            shadow.mkdir(parents=True)
            import shutil
            shutil.copyfile(pack/"CatapultDestroy"/"idle.png",shadow/"idle.png")
            (shadow/"idle.json").write_text(json.dumps(d),encoding="utf-8")
            evidence=dict(schema=1,bodies=[dict(id="CatapultDestroy",clips=[dict(pose="idle",frames=80)])],
                          shadows=[dict(id="CatapultDestroy",pose="idle",frames=80)],hud=[])
            (pack/"fidelity.json").write_text(json.dumps(evidence),encoding="utf-8")
            with self.assertRaisesRegex(ValueError,"Invalid catapult destruction timeline"):
                verify.verify(pack)

    def test_source_timeline_distinguishes_declared_and_stored_rows(self):
        import importlib
        audit=importlib.import_module("inspect-ck-combat-effects")
        import xml.etree.ElementTree as ET
        anim=ET.fromstring('<anim duration="385" action_time="0"><frame duration="55"/></anim>')
        image=ET.fromstring('<image rows="7" columns="1" drawmode="index"/>')
        sprite=type("Sprite",(),dict(rows=10,columns=8))()
        record=audit.source_timeline(anim,image,sprite)
        self.assertFalse(record["gridMatches"])
        self.assertFalse(record["durationMatches"])
        self.assertEqual((record["declaredRows"],record["storedRows"],record["storedDirections"]),(7,10,8))

    def test_missing_pillow_reports_install_command_without_traceback(self):
        result = subprocess.run([sys.executable, "-S", str(Path(__file__).with_name("verify-ck-fidelity-art.py")), "--help"],
                                capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("pip install -r requirements.txt", result.stderr)
        self.assertNotIn("Traceback", result.stderr)

    def test_verifier_accepts_32_direction_projectile_only_with_matching_shadow(self):
        with tempfile.TemporaryDirectory() as temp:
            pack = Path(temp)
            crops = [(0, 0, 1, 1, bytes([0, 0, 0, 255]))] * 512
            d = fidelity.extra.write_clip(pack / "Arrow1", "idle", crops, 16, 32, [33]*16, list(range(16)))
            shadow = pack / "shadows" / "Arrow1"
            shadow.mkdir(parents=True)
            import shutil
            shutil.copyfile(pack / "Arrow1" / "idle.png", shadow / "idle.png")
            (shadow / "idle.json").write_text(json.dumps(d), encoding="utf-8")
            (pack / "hud").mkdir()
            (pack / "hud" / "hud.json").write_text(json.dumps(dict(schema=1, entries=[])), encoding="utf-8")
            evidence = dict(schema=1, bodies=[dict(id="Arrow1", clips=[dict(pose="idle",frames=512)])],
                            shadows=[dict(id="Arrow1",pose="idle",frames=512)], hud=[])
            manifest = pack / "fidelity.json"
            manifest.write_text(json.dumps(evidence), encoding="utf-8")
            self.assertEqual(verify.verify(pack)["bodyFrames"], 512)
            evidence["shadows"] = []
            manifest.write_text(json.dumps(evidence), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Incomplete projectile"):
                verify.verify(pack)


if __name__ == "__main__":
    unittest.main()
