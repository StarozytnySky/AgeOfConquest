#!/usr/bin/env python3
"""Test the source-constant checker, not the C# simulation."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location("progression_reference_test", Path(__file__).with_name("verify-ck-progression.py"))
reference = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = reference
spec.loader.exec_module(reference)


def sample():
    return "\n".join(f"{key} = {value} ; comment" for key, value in reference.EXPECTED.items()).encode("ascii")


class ReferenceTests(unittest.TestCase):
    def test_constants_and_comments(self):
        self.assertEqual(reference.parse_constants(sample() + b"\n; ExpA=5\nOther=7\n"), reference.EXPECTED)

    def test_missing_value(self):
        with self.assertRaises(ValueError):
            reference.parse_constants(sample().replace(b"ExpA = 100", b"Ignored = 100"))

    def test_wrong_value(self):
        with self.assertRaises(ValueError):
            reference.parse_constants(sample().replace(b"SpikePerc = 100", b"SpikePerc = 50"))

    def test_duplicate_value(self):
        with self.assertRaises(ValueError):
            reference.parse_constants(sample() + b"\nExpA=100")

    def test_malformed_value(self):
        with self.assertRaises(ValueError):
            reference.parse_constants(sample().replace(b"ExpA = 100", b"ExpA = bad"))


if __name__ == "__main__":
    unittest.main()
