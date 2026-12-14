"""Asset-free regressions for the source consolidation reader."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location("core_test", Path(__file__).with_name("inspect-ck-core-consolidation.py"))
audit = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audit
spec.loader.exec_module(audit)


class CoreConsolidationAuditTests(unittest.TestCase):
    def test_exact_color_order(self):
        raw = ("[PlayerColors]\n" + "\n".join(f"id{i} = {i}, 0, 255" for i in reversed(range(1,14))) +
               "\n[Other]\nid1=0,0,0\n").encode()
        self.assertEqual(audit.player_colors(raw), [[i,0,255] for i in range(1,14)])

    def test_reject_duplicate_and_missing_slots(self):
        raw = b"[PlayerColors]\nid1=1,2,3\nid1=4,5,6\n"
        with self.assertRaises(ValueError):
            audit.player_colors(raw)
        with self.assertRaises(ValueError):
            audit.player_colors(b"[PlayerColors]\nid1=256,0,0\n")

    def test_multirow_not_animation(self):
        row = audit.entity_record(b'<entity><images><image rows="4" drawmode="normal"/></images><anims/></entity>')
        self.assertEqual(len(row["multirow_images"]), 1)
        self.assertEqual(row["animations"], [])
        self.assertEqual(row["body_layers"], 1)

    def test_inherited_selection_override(self):
        class Pack:
            def read(self, key):
                return {
                    "CLASSES\\BASE.SC.XML": b'<class><properties radius="15" selection_radius="15"/></class>',
                    "CLASSES\\DERIVED.SC.XML": b'<class parent="Base"><properties selection_radius="32"/></class>',
                }[key]
        properties, chain = audit.inherited_properties(Pack(), "Derived")
        self.assertEqual(properties, {"radius":"15", "selection_radius":"32"})
        self.assertEqual(len(chain), 2)

    def test_class_inheritance_cycle_rejected(self):
        class Pack:
            def read(self, key):
                return b'<class parent="Loop"/>'
        with self.assertRaises(ValueError):
            audit.inherited_properties(Pack(), "Loop")

    def test_cursor_declaration_not_asset_binding(self):
        rows = audit.cursor_roles(b'<cursors><cursor name="attack" id="IDC_ATTACK"/></cursors>')
        self.assertEqual(rows, [{"name":"attack","id":"IDC_ATTACK"}])


if __name__ == "__main__":
    unittest.main()
