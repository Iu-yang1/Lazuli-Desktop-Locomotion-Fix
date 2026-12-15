import pathlib
import re
import unittest

SOURCE = (pathlib.Path(__file__).resolve().parents[1] /
          "Assets/LazuliDesktopLocomotionFix/Editor/FixWindow.cs").read_text(encoding="utf-8")

class LowPostureTests(unittest.TestCase):
    def test_sdk_guids(self):
        for name, expected in {
            "CrouchProxies": ["3457094102e371c42a1dc43cd659accf", "8466eec7b1f616648a737ed487def1f0",
                             "1aa8b70341eb1a548819ab2de0a3dd15", "5ea269fcea5866f46a7acd87566ae0a1"],
            "ProneProxies": ["6c9ee9cc637173d49b2993bca08c631a", "116d68f15e1f2f1498404645567c69d6"],
        }.items():
            body = re.search(name + r"\s*=\s*\{([^}]+)\}", SOURCE).group(1)
            self.assertEqual(re.findall(r'"([a-f0-9]{32})"', body), expected)

    def test_preserves_original_and_idle(self):
        self.assertIn('IsGenerated(current) ? ResolveOriginal(current) : current', SOURCE)
        self.assertIn('child.position.sqrMagnitude < 0.00000001f', SOURCE)
        self.assertNotIn('restore.motion =', SOURCE)
        self.assertIn('if (item.children.Count == 0) continue;', SOURCE)
        self.assertIn('Already applied; no changes made.', SOURCE)
        self.assertIn('child.motion = entry.Value;', SOURCE)
        for field in ('timeScale', 'mirror', 'cycleOffset', 'threshold', 'position'):
            self.assertNotRegex(SOURCE, r'child\.' + field + r'\s*=(?!=)')

if __name__ == "__main__":
    unittest.main()
