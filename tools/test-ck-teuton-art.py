"""Regression tests for Teuton body/shadow export wiring."""
import importlib.util
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("teuton_fidelity", Path(__file__).with_name("prepare-ck-fidelity-art.py"))
module = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = module
spec.loader.exec_module(module)


class TeutonArtTests(unittest.TestCase):
    def test_all_classes_and_poses_exported_with_matching_paths(self):
        evidence = dict(bodies=[], shadows=[], unsupported=[])
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            with patch.object(module.extra, "entity_for", side_effect=lambda a, d, id: (id, object(), {})), \
                 patch.object(module.extra, "body_clip", side_effect=lambda a, s, k, e, p, al, folder: dict(pose=p, frames=12)) as body, \
                 patch.object(module.shadows, "unit_clip", return_value={"entries": [{}] * 12}) as shadow:
                module.export_teutons(None, None, None, root, evidence)
                self.assertEqual(body.call_count, 8)
                self.assertEqual(shadow.call_count, 8)
                for b, sh in zip(body.call_args_list, shadow.call_args_list):
                    self.assertEqual(b.args[4], sh.args[6])
                    self.assertEqual(sh.args[5], root / "shadows" / b.args[6].name)
        self.assertEqual([x["id"] for x in evidence["bodies"]], ["TeutonArcher", "TeutonMetal"])
        self.assertEqual([x["pose"] for x in evidence["bodies"][0]["clips"]], ["idle", "walk", "attack", "death"])
        self.assertEqual(len(evidence["shadows"]), 8)
        self.assertEqual(evidence["unsupported"], [])

    def test_missing_shadow_does_not_discard_body(self):
        evidence = dict(bodies=[], shadows=[], unsupported=[])
        with tempfile.TemporaryDirectory() as temp:
            with patch.object(module.extra, "entity_for", return_value=("key", object(), {})), \
                 patch.object(module.extra, "body_clip", return_value={"frames": 12}), \
                 patch.object(module.shadows, "unit_clip", side_effect=ValueError("Shadow/body mismatch")):
                module.export_teutons(None, None, None, Path(temp), evidence)
        self.assertEqual(len(evidence["bodies"]), 2)
        self.assertEqual(len(evidence["unsupported"]), 8)
        self.assertEqual(evidence["shadows"], [])


class TraderArtTests(unittest.TestCase):
    def test_trader_matches_all_three_source_poses(self):
        evidence = dict(bodies=[], shadows=[])
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            with patch.object(module.extra, "entity_for", return_value=("key", object(), {})), \
                 patch.object(module.extra, "body_clip", side_effect=lambda a,s,k,e,p,al,folder: dict(pose=p,frames=12)) as body, \
                 patch.object(module.shadows, "unit_clip", return_value={"entries": [{}]*12}) as shadow:
                module.export_trader(None,None,None,path,evidence)
            self.assertEqual([x["pose"] for x in evidence["bodies"][0]["clips"]], ["idle","walk","death"])
            self.assertEqual([x["pose"] for x in evidence["shadows"]], ["idle","walk","death"])
            self.assertEqual(body.call_count,3)
            self.assertEqual(shadow.call_count,3)

    def test_trader_shadow_mismatch_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            with patch.object(module.extra, "entity_for", return_value=("key", object(), {})), \
                 patch.object(module.extra, "body_clip", return_value={"frames": 12}), \
                 patch.object(module.shadows, "unit_clip", return_value={"entries": [{}]*11}):
                with self.assertRaisesRegex(ValueError,"Trader shadow/body mismatch"):
                    module.export_trader(None,None,None,Path(temp),dict(bodies=[],shadows=[]))


if __name__ == "__main__":
    unittest.main()
