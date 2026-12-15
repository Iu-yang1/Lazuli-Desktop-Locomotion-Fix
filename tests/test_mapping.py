import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/LazuliDesktopLocomotionFix/Editor/FixWindow.cs"

def mapping():
    return re.findall(r'\{"([a-f0-9]{32})", "([a-f0-9]{32})"\}', SOURCE.read_text(encoding="utf-8"))

class MappingTests(unittest.TestCase):
    def test_mapping_unique(self):
        pairs = mapping()
        self.assertEqual(len(pairs), 11)
        self.assertEqual(len(dict(pairs)), 11)
        self.assertEqual(len(set(b for _, b in pairs)), 11)
        self.assertTrue(all(a != b for a, b in pairs))

    def test_forward_and_preserved_idle(self):
        pairs = dict(mapping())
        self.assertEqual(pairs["6409d194e71bf6446abf06300bf1ffc6"], "37dab4a2c63deb643bc9de4da0d212ed")
        self.assertNotIn("32ea2e8db13d01e46bbf0c8a5d8b3866", pairs)
        self.assertNotIn("f8b11175c3e229f49bbd6a7d6d62200b", pairs.values())
        self.assertIn("RestoreTracking replacement: 0 (preserved)", SOURCE.read_text(encoding="utf-8"))

if __name__ == "__main__":
    unittest.main()
