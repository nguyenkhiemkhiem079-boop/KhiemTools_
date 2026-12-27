"""Emulate only the authored OR/property conditions, not a Windows MSI session."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

INSTALLER = Path(__file__).resolve().parents[2] / "Installer"
MSI = INSTALLER / "K-TOOLS.MSI"


def matches(condition, props):
    values = []
    for term in condition.split(" OR "):
        key, eq, value = term.strip().partition(" = ")
        if not key.replace("_", "").isalnum() or (eq and value != "1"):
            raise ValueError("Unexpected condition: " + term)
        values.append(props.get(key) == value if eq else bool(props.get(key)))
    return any(values)


def selection(years, force=False, installed=False):
    detection = ET.parse(MSI / "Conditions/RevitDetection.wxs")
    props = {"ALL_REVIT": "1" if force else "0", "Installed": installed}
    for node in detection.findall(".//{*}Property"):
        search = node.find("{*}RegistrySearch")
        if search is not None and int(search.get("Key").split("\\")[-1]) in years:
            props[node.get("Id")] = "fixture-path"
    launch = detection.find(".//{*}Launch")
    if launch is not None and not matches(launch.attrib["Condition"], props):
        return None
    for action in detection.findall(".//{*}SetProperty"):
        if action.get("After") != "AppSearch":
            raise ValueError("Unexpected detection sequence")
        if matches(action.attrib["Condition"], props):
            props[action.get("Id")] = action.get("Value")
    selected = set()
    for node in ET.parse(MSI / "Features.wxs").findall(".//{*}Feature"):
        if node.get("Id") not in ("RevitLegacy", "RevitModern"):
            continue
        level = int(node.attrib["Level"])
        for override in node.findall("{*}Level"):
            if matches(override.attrib["Condition"], props):
                level = int(override.attrib["Value"])
        if level == 1:
            selected.add(node.get("Id"))
    return selected


class Routing(unittest.TestCase):
    def test_default_selection(self):
        for year in range(2022, 2027):
            with self.subTest(year=year):
                self.assertEqual(selection({year}), {"RevitLegacy" if year < 2025 else "RevitModern"})

    def test_mixed(self):
        self.assertEqual(selection({2024, 2025}), {"RevitLegacy", "RevitModern"})
        self.assertEqual(selection({2025, 2026}), {"RevitModern"})

    def test_no_supported_host(self):
        for years in (set(), {2027}):
            self.assertIsNone(selection(years))
        self.assertIsNotNone(selection(set(), installed=True))
        self.assertEqual(selection(set(), force=True), {"RevitLegacy", "RevitModern"})

    def test_maintenance(self):
        doc = ET.parse(MSI / "Package.wxs")
        for key in ("ARPNOREPAIR", "ARPNOMODIFY", "INSTALLLEVEL"):
            self.assertIsNone(doc.find(".//{*}Property[@Id='%s']" % key))

    def test_burn(self):
        doc = ET.parse(INSTALLER / "K-TOOLS.Bootstrapper/Bundle.wxs")
        msi, = doc.findall(".//{*}Chain/{*}MsiPackage")
        self.assertEqual(msi.get("SourceFile"), r"..\Output\K-TOOLS.msi")
        self.assertEqual(msi.get("Vital"), "yes")
        self.assertIsNone(msi.get("InstallCondition"))
        self.assertEqual(msi.findall("{*}MsiProperty"), [])
