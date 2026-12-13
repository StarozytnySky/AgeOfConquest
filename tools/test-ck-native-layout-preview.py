#!/usr/bin/env python3
"""Exercise strict and opt-in metadata review without requiring source archives."""
import importlib.util
from pathlib import Path
import sys
import unittest
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location('layout_tests', Path(__file__).with_name('inspect-ck-native-layout-preview.py'))
mod = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = mod
spec.loader.exec_module(mod)


def fixture():
    props = dict(victory_condition='1 Elimination', victory_threshold='0', season='spring', start_map='1', start_player='0', single_only='0', user_interface='0')
    players = [ET.Element('playerdata', dict(id=str(i), control='Both' if i < 2 else 'Computer', race='Roman' if i == 0 else 'Gaul', AI='', allied='0', bonus='-1', difficulty='3', startx='3000', starty='3000', relations='0'*(i*8+6)+'35'+'0'*(120-i*8))) for i in range(16)]
    objects = ET.fromstring("<mapobject><settlement id='1' player='1' classoffirstbuilding='RTownhall'><scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement><settlement id='2' player='2' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='21' x='6000' y='6000'/></settlement></mapobject>")
    return props, players, objects, 8192, 8192


def add_landmark(args):
    site = ET.fromstring("<settlement id='3' player='14' classoffirstbuilding='Stonehenge1' population='0' gold='0' food='0' maxpopulation='0' maxgold='0' maxfood='0'><scriptobj class='Stonehenge1' num='22' player='14' x='4000' y='4000' healthperc='100' inventorysize='0'/></settlement>")
    args[2].append(site)
    return site


class LayoutPreviewTests(unittest.TestCase):
    def test_strict_unchanged(self):
        self.assertTrue(mod.review_layout(*fixture())['compatible'])

    def test_mixed_home_requires_opt_in(self):
        args = fixture()
        args[1][0].set('race','Gaul')
        self.assertFalse(mod.review_layout(*args)['compatible'])
        result = mod.review_layout(*args, layout=True)
        self.assertTrue(result['compatible'])
        self.assertEqual(result['mixed_homes'], [dict(slot=0, declared='Gaul', hall='RTownhall')])

    def test_missing_home_never_admitted(self):
        args = fixture()
        args[2].remove(args[2][0])
        self.assertFalse(mod.review_layout(*args, layout=True)['compatible'])

    def test_lone_landmark_is_scoped(self):
        args = fixture()
        add_landmark(args)
        self.assertFalse(mod.review_layout(*args)['compatible'])
        result = mod.review_layout(*args, layout=True)
        self.assertTrue(result['compatible'])
        self.assertEqual(result['owner_independent_landmarks'], ['22'])
        args[2].append(ET.Element('scriptobj', dict(num='23', player='14', **{'class':'RArcher'})))
        self.assertFalse(mod.review_layout(*args, layout=True)['compatible'])

    def test_landmark_ineligible_owner_stocks_and_members(self):
        for variant in ('disabled','stock','missing','member','inventory','health'):
            with self.subTest(variant=variant):
                args = fixture()
                site = add_landmark(args)
                if variant == 'disabled': args[1][13].set('control','Disabled')
                if variant == 'stock': site.set('gold','1')
                if variant == 'missing': del site.attrib['maxgold']
                if variant == 'member': site.append(ET.Element('scriptobj',dict(num='23',player='14',**{'class':'RArcher'})))
                if variant == 'inventory': site[0].set('inventorysize','1')
                if variant == 'health': site[0].set('healthperc','0')
                self.assertFalse(mod.review_layout(*args, layout=True)['compatible'])

    def test_victory_rule_and_threshold_require_opt_in(self):
        args = fixture()
        for name in ('2 Score limit','3 Time limit (military rating)','4 Time limit (score)'):
            args[0].update(victory_condition=name,victory_threshold='3600')
            self.assertFalse(mod.review_layout(*args)['compatible'])
            self.assertTrue(mod.review_layout(*args, victory=True)['compatible'])
            for invalid in ('','0','-1',' 10','1000001','１２３'):
                args[0]['victory_threshold'] = invalid
                self.assertFalse(mod.review_layout(*args, victory=True)['compatible'])

    def test_empty_elimination_parameter_only_opt_in(self):
        args = fixture()
        args[0]['victory_threshold'] = ''
        self.assertFalse(mod.review_layout(*args)['compatible'])
        self.assertTrue(mod.review_layout(*args, victory=True)['compatible'])

    def test_other_blockers_survive_all_experiments(self):
        args = fixture()
        add_landmark(args)
        args[0].update(start_map='0',victory_condition='4 Time limit (score)',victory_threshold='3600')
        args[1][0].set('AI','DEFENSIVE')
        result = mod.review_layout(*args, teams=True, layout=True, victory=True)
        self.assertEqual(result['blockers'], ['game:start_map','player:AI'])


if __name__ == '__main__':
    unittest.main()
