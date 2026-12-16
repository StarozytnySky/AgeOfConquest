"""Offline checks for project-authored custom map resources."""
import collections
import json
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
MAPS = ROOT / "Assets/Game/Frontend/Resources/AocCustomMaps"

class AuthoredMapTests(unittest.TestCase):
    def setUp(self):
        self.maps = [json.loads(p.read_text(encoding="utf-8")) for p in sorted(MAPS.glob("*.json"))]

    def test_catalog_variety(self):
        self.assertEqual(len(self.maps), 9)
        self.assertEqual(len({m["id"] for m in self.maps}), len(self.maps))
        self.assertEqual(len({tuple(m["layout"]) for m in self.maps}), len(self.maps))
        self.assertEqual({m["season"] for m in self.maps}, {"spring", "summer", "autumn", "winter"})
        self.assertEqual({len(m["nations"]) for m in self.maps}, {2, 3, 4, 6, 8})

    def test_all_layouts_have_a_connected_economy(self):
        for m in self.maps:
            with self.subTest(map=m["id"]):
                rows=m["layout"]
                self.assertEqual(m["schema"], 1)
                self.assertIn(m["size"], (8192, 12288, 16384))
                self.assertEqual(len(rows), 16)
                self.assertTrue(all(len(r)==16 for r in rows))
                text="".join(rows)
                self.assertFalse(set(text)-set(".:#~=ABCDEFGHvodwt"))
                starts=[ch for ch in text if ch in "ABCDEFGH"]
                self.assertEqual(sorted(starts), list("ABCDEFGH"[:len(m["nations"])]))
                self.assertTrue(all(n in ("Roman","Gaul") for n in m["nations"]))
                self.assertTrue("v" in text or "o" in text)
                required={i for i,t in enumerate(text) if t in "ABCDEFGHvo"}
                reached={min(required)}
                pending=collections.deque(reached)
                while pending:
                    i=pending.popleft()
                    x,y=i%16,i//16
                    for a,b in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                        j=b*16+a
                        if 0<=a<16 and 0<=b<16 and j not in reached and text[j] not in "#~":
                            reached.add(j)
                            pending.append(j)
                self.assertTrue(required<=reached)

    def test_town_blueprint_positions_and_access_stay_in_tile(self):
        # Match the checked fixed blueprint in AuthoredMapRecipe.cs.
        buildings=[(0,0,60,True),(-145,-115,36,True),(145,-115,36,False),
                   (-145,115,36,True),(145,115,36,True),(0,-180,32,True)]
        units=[(0,155),(-96,208),(-32,208),(32,208),(96,208),(-75,145),(75,145)]
        for m in self.maps:
            span=m["size"]//16
            origin=span//2
            blocked=set()
            for x,y,r,_ in buildings:
                self.assertTrue(abs(x)+r<origin and abs(y)+r<origin)
                for a in range((origin+x-r)//16,(origin+x+r)//16+1):
                    for b in range((origin+y-r)//16,(origin+y+r)//16+1):
                        blocked.add((a,b))
            access=[]
            for x,y,r,enabled in buildings:
                if enabled:
                    offset=r+32
                    access.extend((x+dx,y+dy) for dx,dy in ((offset,0),(-offset,0),(0,offset),(0,-offset)))
            for x,y in units+access:
                self.assertTrue(abs(x)<origin and abs(y)<origin)
                self.assertNotIn(((origin+x)//16,(origin+y)//16),blocked)

if __name__ == "__main__":
    unittest.main()
