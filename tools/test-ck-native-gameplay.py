"""Regression tests for the source gameplay audit."""
import importlib.util
from pathlib import Path
import sys
import unittest
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("gameplay_audit_test", Path(__file__).with_name("inspect-ck-native-gameplay.py"))
audit = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audit
spec.loader.exec_module(audit)


class NativeGameplayTests(unittest.TestCase):
    def test_inventory_preserves_distinct_capacities(self):
        site = ET.fromstring("<settlement population='40' maxpopulation='75' gold='300' maxgold='500' food='12' maxfood='100'/>")
        self.assertEqual(audit.inventory(site), {"population":[40,75], "gold":[300,500], "food":[12,100]})

    def test_inventory_rejects_bad_capacities(self):
        for text in ("maxpopulation='39' population='40'", "maxgold='-1'", "maxfood='100001'"):
            with self.subTest(text=text), self.assertRaises(ValueError):
                audit.inventory(ET.fromstring("<settlement " + text + "/>"))

    def test_missing_values_are_not_invented(self):
        self.assertEqual(audit.inventory(ET.fromstring("<settlement/>"))["population"], [None,None])

    def test_sample_low_bit_first_and_row_order(self):
        raw = bytes(20) + bytes([0x21,0x43])
        header = dict(columns=2,rows=2,step=64,bits=4)
        self.assertEqual([audit.sample(raw,header,x,y) for y in (0,64) for x in (0,64)], [1,2,3,4])
        with self.assertRaises(ValueError):
            audit.sample(raw,header,128,0)

    def test_sample_pass_bits(self):
        raw = bytes(20) + bytes([0x82])
        header = dict(columns=4,rows=2,step=16,bits=1)
        self.assertEqual([audit.sample(raw,header,x,y) for y in (0,16) for x in (0,16,32,48)], [0,1,0,0,0,0,0,1])


if __name__ == "__main__":
    unittest.main()
