"""Regression tests for the explicit computer-only preview audit."""
import importlib.util
from pathlib import Path
import sys
import unittest
import xml.etree.ElementTree as ET

spec=importlib.util.spec_from_file_location("computer_preview_tests",Path(__file__).with_name("inspect-ck-native-computer-preview.py"))
audit=importlib.util.module_from_spec(spec)
sys.modules[spec.name]=audit
spec.loader.exec_module(audit)


def player(slot,control="Both",race="Roman",allies=()):
    row=["00000000"]*16
    row[slot]="00000035"
    for ally in allies:
        row[ally]="00000015"
    return ET.Element("playerdata",id=str(slot),control=control,race=race,relations="".join(row),
                      allied="1" if allies else "0",bonus="-1",AI="",difficulty="3",startx="100",starty="100")


class ComputerPreviewTests(unittest.TestCase):
    def setUp(self):
        self.props=dict(victory_condition="1 Elimination",victory_threshold="0",season="spring",
                        start_map="1",single_only="0",user_interface="0",start_player="0")
        self.players=[player(i,"Computer") for i in range(16)]
        self.players[0]=player(0,allies=(1,))
        self.players[1]=player(1,allies=(0,))
        self.objects=ET.Element("mapobject")
        for slot in (0,1,7):
            site=ET.SubElement(self.objects,"settlement",id=str(slot),player=str(slot+1),classoffirstbuilding="RTownhall")
            ET.SubElement(site,"scriptobj",**{"class":"RTownhall","num":str(slot+10),"player":str(slot+1)})

    def review(self):
        return audit.review(self.props,self.players,self.objects,8192,8192)

    def test_computer_fortress_with_sparse_slot_is_candidate(self):
        result=self.review()
        self.assertTrue(result["compatible"])
        self.assertFalse(result["previous_candidate"])
        self.assertEqual(result["computer_slots"],[7])
        self.assertEqual(result["local_slots"],[0,1])
        self.assertEqual(result["teams"],[0,0,7])

    def test_disabled_owner_and_homeless_computer_remain_blocked(self):
        self.players[7].set("control","Disabled")
        self.assertFalse(self.review()["compatible"])
        self.players[7].set("control","Computer")
        self.objects.remove(self.objects.findall("settlement")[-1])
        ET.SubElement(self.objects,"scriptobj",player="8",num="99")
        self.assertIn("owner:unmapped_object",self.review()["blockers"])

    def test_unknown_relation_asymmetry_and_duplicate_slot_fail(self):
        self.assertIsNone(audit.sparse_teams([player(0,allies=(2,)),player(7)]))
        self.assertIsNone(audit.sparse_teams([player(0,allies=(7,)),player(7)]))
        self.assertIsNone(audit.sparse_teams([player(0),player(0)]))
        self.assertIsNone(audit.sparse_teams([player(0),player(8)]))

    def test_human_only_and_named_ai_are_not_relaxed(self):
        self.players[0].set("control","Human")
        self.players[7].set("AI","DEFENSIVE")
        self.assertIn("player:human_only",self.review()["blockers"])
        self.assertIn("player:AI",self.review()["blockers"])

    def test_ambiguous_home_and_invalid_capacity_remain_blocked(self):
        site=ET.SubElement(self.objects,"settlement",id="98",player="8",classoffirstbuilding="RTownhall",gold="20",maxgold="10")
        ET.SubElement(site,"scriptobj",**{"class":"RTownhall","num":"99","player":"8"})
        blockers=self.review()["blockers"]
        self.assertIn("home:missing_or_ambiguous",blockers)
        self.assertIn("settlement:inventory",blockers)


if __name__=="__main__":
    unittest.main()
