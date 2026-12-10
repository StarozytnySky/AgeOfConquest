"""Regression tests for local unit clip timing, layout and safety."""
import importlib.util
from pathlib import Path
import sys
import types
import unittest
import xml.etree.ElementTree as ET

SPEC=importlib.util.spec_from_file_location("unit_export_test",Path(__file__).with_name("prepare-ck-units.py"))
units=importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name]=units
SPEC.loader.exec_module(units)


def animation(durations, total=None):
    """Construct an original-style timeline with optional deliberately invalid total."""
    root=ET.Element("anim",frames=str(len(durations)),duration=str(sum(durations) if total is None else total))
    for i, duration in enumerate(durations):
        ET.SubElement(root,"frame",idx=str(i+1),duration=str(duration))
    return root


class UnitExportTests(unittest.TestCase):
    def test_sentinel_timing(self):
        self.assertEqual(units.timeline(animation([0,55,80,0]),2),([55,80],[0,1],True))

    def test_trailing_unused_rows(self):
        self.assertEqual(units.timeline(animation([0,50,50,0,0]),4),([50,50],[0,1],True))

    def test_pingpong(self):
        self.assertEqual(units.timeline(animation([0,20,20,20,20,20,0]),3,"pingpong"),
                         ([20]*5,[0,1,2,1,0],True))

    def test_ambiguous_timing(self):
        self.assertEqual(units.timeline(animation([0,50,50,50,0]),2),([50]*3,[0,0,1],False))

    def test_invalid_duration(self):
        with self.assertRaises(ValueError):
            units.timeline(animation([0,50,0],90),1)

    def test_invalid_frame(self):
        with self.assertRaises(ValueError):
            units.timeline(animation([0,-10,50,0]),2)

    def test_layout(self):
        frames=[types.SimpleNamespace(width=31+i%3,height=40+i%5) for i in range(120)]
        w,h,positions=units.layout(frames)
        self.assertEqual(len(positions),len(frames))
        self.assertEqual(w&(w-1),0)
        self.assertEqual(h&(h-1),0)
        for i, ((x,y),frame) in enumerate(zip(positions,frames)):
            self.assertGreaterEqual(x,2)
            self.assertGreaterEqual(y,2)
            self.assertLessEqual(x+frame.width+2,w)
            self.assertLessEqual(y+frame.height+2,h)
            for (ox,oy),other in zip(positions[:i],frames[:i]):
                self.assertFalse(x<ox+other.width+2 and x+frame.width+2>ox and
                                 y<oy+other.height+2 and y+frame.height+2>oy)

    def test_layout_rejects_excess(self):
        frames=[types.SimpleNamespace(width=4096,height=4096)]
        with self.assertRaises(ValueError):
            units.layout(frames)

    def test_class_mapping(self):
        ids=[id for id,_ in units.CLASSES]
        self.assertEqual(len(ids),18)
        self.assertEqual(len(set(ids)),18)
        self.assertEqual(dict(units.CLASSES)["RHastatus"],"RSWORDSMAN")
        self.assertEqual(dict(units.CLASSES)["RPraetorian"],"RPRETORIAN")


if __name__=="__main__":
    unittest.main()
