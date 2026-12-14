"""Asset-free regression tests for the logistics source reader."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location("logistics_test", Path(__file__).with_name("inspect-ck-native-logistics.py"))
audit = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audit
spec.loader.exec_module(audit)


class NativeLogisticsAuditTests(unittest.TestCase):
    def test_direct_properties_and_inheritance(self):
        root, props = audit.properties(b'<class id="Trader" parent="Wagon"><properties maxhealth="400"/><properties speed="80" radius="40"/></class>')
        self.assertEqual(root.get("parent"), "Wagon")
        self.assertEqual(props, {"maxhealth": "400", "speed": "80", "radius": "40"})

    def test_ordered_building_defaults(self):
        root, _ = audit.properties(b'<class><defaultcmd target="Building"><cmd name="capture"/><cmd name="attack"/><cmd name="enter"/></defaultcmd><defaultcmd target="Unit"><cmd name="follow"/></defaultcmd></class>')
        self.assertEqual(audit.defaults(root, "Building"), ["capture", "attack", "enter"])
        self.assertEqual(audit.defaults(root, "ShipL"), [])


if __name__ == "__main__":
    unittest.main()
