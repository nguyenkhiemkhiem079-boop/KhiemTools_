"""Source contract tests only. No Revit, WiX or MSBuild invocation."""
from pathlib import Path
import json
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
APP = ROOT / "KhimTools"
MSI = ROOT / "Installer/K-TOOLS.MSI"
PROJECT = ET.parse(APP / "KhimTools.csproj")
MANIFEST = ET.parse(APP / "Deploy/PackageContents.xml")
RIBBON = (APP / "Core/RibbonBuilder.cs").read_text(encoding="utf-8-sig")


def payload(folder):
    group = ET.parse(MSI / f"Components/Components.{folder}.wxs")
    return {x.attrib["Source"].split("\\")[-1] for x in group.iterfind(".//{*}File[@Source]")}


class PackageTests(unittest.TestCase):
    def test_eula(self):
        bundle = ROOT / "Installer/K-TOOLS.Bootstrapper"
        ba = ET.parse(bundle / "Bundle.wxs").find(".//{*}WixStandardBootstrapperApplication")
        variable = ET.parse(MSI / "UI/WixUI_KTools.wxs").find(".//{*}WixVariable[@Id='WixUILicenseRtf']")
        eula = MSI / variable.attrib["Value"].replace("\\", "/")
        self.assertTrue(eula.read_bytes().startswith(b"{\\rtf"))
        self.assertNotIn("LicenseUrl", ba.attrib)
        self.assertEqual(ba.get("Theme"), "rtfLicense")
        self.assertTrue(eula.samefile(bundle / ba.attrib["LicenseFile"].replace("\\", "/")))

    def test_version(self):
        info = json.loads((ROOT / "update_info.json").read_text(encoding="utf-8-sig"))
        version = PROJECT.findtext(".//Version")
        self.assertEqual(MANIFEST.getroot().get("AppVersion"), version)
        self.assertEqual(info["latest_version"], "v" + version)

    def test_years(self):
        years = []
        self.assertEqual(set(PROJECT.findtext(".//TargetFrameworks").split(";")), {"net48", "net8.0-windows"})
        for entry in MANIFEST.findall("Components"):
            req = entry.find("RuntimeRequirements")
            self.assertEqual(req.get("SeriesMin"), req.get("SeriesMax"))
            year = int(req.get("SeriesMin")[1:])
            years.append(year)
            with self.subTest(year=year):
                folder = "Legacy" if year < 2025 else "Modern"
                self.assertEqual(entry.find("ComponentEntry").get("ModuleName"), f"./Contents/{folder}/KhimTools.addin")
                addin = ET.parse(APP / "Deploy" / folder / "KhimTools.addin")
                self.assertEqual(addin.findtext("AddIn/FullClassName"), "KhimTools.Core.App")
                self.assertTrue({"KhimTools.addin", addin.findtext("AddIn/Assembly"), "KhimTools.Domain.dll"} <= payload(folder))
        self.assertCountEqual(years, range(2022, 2027))

    def test_door_command(self):
        door = APP / "Tools/KhimArchitectural/DoorWindowScheduleStandalone"
        project = next(door.glob("*.csproj"))
        dll = ET.parse(project).findtext(".//AssemblyName") + ".dll"
        self.assertIn(dll, payload("Modern"))
        self.assertNotIn(dll, payload("Legacy"))
        group, = [g for g in PROJECT.findall("ItemGroup") if any(
            x.get("Include").endswith(project.name) for x in g.findall("ProjectReference"))]
        self.assertIn("'$(RevitVersionForReference)'=='2025'", group.get("Condition"))
        pos = RIBBON.index(dll)
        block = RIBBON[RIBBON.rindex("#if KTOOL_REVIT2025", 0, pos):RIBBON.index("#endif", pos)]
        self.assertIn('VersionNumber, "2025"', block)
        self.assertIn("KhimTools.DoorSchedule.Commands.CmdCreateDoorWindowSchedule", block)
        self.assertIn("class CmdCreateDoorWindowSchedule : IExternalCommand",
                      (door / "Commands/CmdCreateDoorWindowSchedule.cs").read_text(encoding="utf-8-sig"))

    def test_export_command(self):
        base = APP / "Tools/KhimGen/SheetExport"
        self.assertIn("KhimTools.SheetExport.Commands.CmdSheetExport", RIBBON)
        cmd = (base / "Commands/CmdSheetExport.cs").read_text(encoding="utf-8-sig")
        self.assertIn("class CmdSheetExport : IExternalCommand", cmd)
        self.assertIn("new SheetExportForm(doc)", cmd)
        form = (base / "Forms/SheetExportForm.cs").read_text(encoding="utf-8-sig")
        for option in ("Pdf", "Dwg"):
            self.assertIn(f"_options.Export{option} = _rbFormat{option}.Checked || _rbFormatBoth.Checked", form)
        self.assertLess(form.index("RunPreflightChecks("), form.index("queue.ProcessBatch("))


if __name__ == "__main__":
    unittest.main()
