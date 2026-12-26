"""Run with Python 3 from any directory. Static XML checks only."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET


class RevitReferences(unittest.TestCase):
    def test_restore_fallback(self):
        project = ET.parse(Path(__file__).resolve().parents[2] / "KhimTools/KhimTools.csproj")
        packages = [(g.get("Condition"), p.get("Include"), p.get("Version"))
                    for g in project.findall("ItemGroup") for p in g.findall("PackageReference")
                    if p.get("Include", "").startswith("Nice3point.Revit.Api.")]
        self.assertCountEqual([p[1:] for p in packages],
                              [("Nice3point.Revit.Api." + api, "2025.0.2")
                               for api in ("RevitAPI", "RevitAPIUI")])
        for condition, name, _ in packages:
            with self.subTest(package=name):
                self.assertEqual(condition, r"""'$(TargetFramework)'=='net8.0-windows' and '$(RevitVersionForReference)'=='2025' and !Exists('C:\Program Files\Autodesk\Revit $(RevitVersionForReference)\RevitAPI.dll')""")


if __name__ == "__main__":
    unittest.main()
