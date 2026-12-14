"""Source-independent regression coverage for native combat evidence."""
import importlib
import unittest

audit=importlib.import_module("verify-ck-native-combat")


class NativeCombatTests(unittest.TestCase):
    def test_explicit_rotate_before_scatter(self):
        self.assertEqual(audit.rotation_order("bRotated=false; .RotateTo(pt); bRotated=true; pt=GetCatapultAttackPoint(pt); .Attack(pt);",False),"rotate_then_scatter")

    def test_autofire_scatter_before_rotate(self):
        self.assertEqual(audit.rotation_order("bRotated=false; pt=GetCatapultAttackPoint(pt); .RotateTo(pt); bRotated=true; .Attack(pt);",True),"scatter_then_rotate")

    def test_reject_comment_only_or_wrong_order(self):
        for text in ("bRotated=false; // .RotateTo(pt);\n bRotated=true; pt=GetCatapultAttackPoint(pt); .Attack(pt);",
                     "bRotated=false; pt=GetCatapultAttackPoint(pt); .RotateTo(pt); bRotated=true; .Attack(pt);"):
            with self.subTest(text=text), self.assertRaises(ValueError):
                audit.rotation_order(text,False)

    def test_endpoint_rank_requires_correct_unique_column(self):
        self.assertEqual(audit.best_column([9,8,7,1,6,5,4,3],3),dict(column=3,difference=1,runner_up=3))
        for scores,expected in (([0,0,9,9,9,9,9,9],0),([9,0,9,9,9,9,9,9],0),([0,1],0)):
            with self.subTest(scores=scores),self.assertRaises(ValueError):
                audit.best_column(scores,expected)


if __name__=="__main__":
    unittest.main()
