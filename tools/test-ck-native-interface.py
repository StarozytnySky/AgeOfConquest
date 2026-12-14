"""Regression tests for the original infobar and seasonal minimap audit."""
import importlib
import unittest

audit = importlib.import_module("inspect-ck-native-interface")


class NativeInterfaceTests(unittest.TestCase):
    def test_rounding_uses_all_texels(self):
        self.assertEqual(audit.mean_rgb(bytes((0,10,20,255,255,11,21,255))), [128,11,21])

    def test_invalid_pixel_data(self):
        for bad in (b"", b"abc"):
            with self.assertRaises(ValueError):
                audit.mean_rgb(bad)

    def test_original_ini_flags_and_macros(self):
        source = b"[Holder]\nRect=504, 2, 1010, 78\nImage=%RaceArt%/FramewNmb.bmp\nholder\n"
        holder = audit.ini(source)["Holder"]
        self.assertEqual(audit.rect(holder["Rect"]), [504,2,1010,78])
        self.assertEqual(holder["Image"], "%RaceArt%/FramewNmb.bmp")
        self.assertIsNone(holder["holder"])

    def test_native_rect_rejects_invalid_size(self):
        for bad in ("1,2,0,4", "1,2,3", "1,2,a,4"):
            with self.assertRaises(ValueError):
                audit.rect(bad)

    def test_class_values_preserve_indices_and_flags(self):
        raw = b'<class id="Wagon" parent="Peaceful"><value2 flags="-1" icon="gold"/><value3 icon="food"/><properties interface="holder"/></class>'
        result = audit.class_values(raw)
        self.assertEqual(list(result["values"]), ["value2","value3"])
        self.assertEqual(result["values"]["value2"]["flags"], "-1")
        self.assertEqual(result["interfaces"], ["holder"])

    def test_duplicate_value_rejected(self):
        with self.assertRaises(ValueError):
            audit.class_values(b'<class id="Test"><value0/><value0/></class>')


if __name__ == "__main__":
    unittest.main()
