"""Source economy audit parsing tests without proprietary assets."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location("economy_test", Path(__file__).with_name("inspect-ck-native-economy.py"))
audit = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audit
spec.loader.exec_module(audit)


class NativeEconomyAuditTests(unittest.TestCase):
    def test_roman_alias_and_time(self):
        rows = audit.command_rows(b'<commands><cmd name="trainRSwordsman" method="train" param="RSwordsman" costgold="100" costpop="1" execdelay="6000"><src obj="RBarracks"/></cmd></commands>')
        self.assertEqual(rows[0]["managed_class"], "RHastatus")
        self.assertEqual(rows[0]["duration_ms"], 6000)
        self.assertEqual(rows[0]["service"], "Barracks")

    def test_batch_and_special_limits(self):
        rows = audit.command_rows(b'<commands><cmd name="Hire Liberati" method="trainex" param="10, 20, RLiberatus, Liberati, Gladiator Shows" costgold="2000" costpop="0" execdelay="20000"/><cmd name="trainpeasantg" method="trainpeasant" costgold="0" costpop="5" execdelay="25000"/></commands>')
        self.assertEqual((rows[0]["count"], rows[0]["limit"]), (10, 20))
        self.assertEqual((rows[1]["managed_class"], rows[1]["count"]), ("Peasant", 5))

    def test_managed_table_matches_batch_fields(self):
        rows = audit.managed_rows('case ClassicUnitClass.Peasant: return new ClassicRecruitmentSpec(SettlementService.Tavern, 0, 5, 25, count: 5);\ncase ClassicUnitClass.RLiberatus: return new ClassicRecruitmentSpec(SettlementService.Arena, 2000, 0, 20, "Gladiator Shows", "RLiberatus", 10, 20);')
        self.assertEqual(rows["Peasant"]["count"], 5)
        self.assertEqual(rows["RLiberatus"]["limit"], 20)
        self.assertEqual(rows["RLiberatus"]["duration_ms"], 20000)

    def test_constant_validation(self):
        self.assertEqual(audit.read_constant("TrainMultipleCount = 5 ; Shift\r\nOther=10", "TrainMultipleCount"), 5)
        with self.assertRaises(ValueError):
            audit.read_constant("TrainMultipleCount=5\nTrainMultipleCount=6", "TrainMultipleCount")
        with self.assertRaises(ValueError):
            audit.read_constant("Other=5", "TrainMultipleCount")


if __name__ == "__main__":
    unittest.main()
