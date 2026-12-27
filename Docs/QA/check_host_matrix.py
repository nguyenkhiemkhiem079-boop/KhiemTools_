"""Inspect package routes or classify local runtime-qa.json evidence. Never certifies a release."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import uuid
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
THRESHOLDS = {2025: (25, 5, 0, 57), 2026: (26, 5, 0, 55)}
MODERN = "./Contents/Modern/KhimTools.addin"


def routes():
    manifest = ET.parse(ROOT / "KhimTools/Deploy/PackageContents.xml")
    result = {}
    for item in manifest.findall("Components"):
        req = item.find("RuntimeRequirements")
        start, end = [int(req.get(k).removeprefix("R")) for k in ("SeriesMin", "SeriesMax")]
        for year in range(start, end + 1):
            if year in result:
                raise ValueError("Overlapping package routes")
            result[year] = item.find("ComponentEntry").get("ModuleName")
    if set(result) != set(range(2022, 2027)) or any(result[y] != MODERN for y in THRESHOLDS):
        raise ValueError("Package routing changed. Review supported lanes.")
    installer = ROOT / "Installer/K-TOOLS.MSI"
    detection = ET.parse(installer / "Conditions/RevitDetection.wxs")
    condition = detection.find(".//{*}SetProperty[@Id='HAS_MODERN_REVIT']").get("Condition")
    if set(re.findall(r"REVIT_(\d+)_DETECTED", condition)) != {"2025", "2026"}:
        raise ValueError("MSI Modern detection changed")
    features = ET.parse(installer / "Features.wxs")
    modern = features.find(".//{*}Feature[@Id='RevitModern']")
    if not {"C_ModernAddin", "C_ModernDlls"} <= {i.get("Id") for i in modern.findall("{*}ComponentRef")}:
        raise ValueError("Unexpected Modern feature mapping")
    return result


def classify(year, file_version, clr):
    if year not in THRESHOLDS:
        raise ValueError("No supported Modern evidence route for this year")
    if not re.fullmatch(r"\d+\.\d+\.\d+\.\d+", file_version):
        raise ValueError("Missing exact host executable version")
    v = tuple(map(int, file_version.split(".")))
    if v[0] != year - 2000 or (v[1] == 5 and v < THRESHOLDS[year]):
        raise ValueError("Unknown or mismatched host build")
    modern = v >= THRESHOLDS[year]
    if not re.fullmatch(r"\d+\.\d+\.\d+(?:\.\d+)?", clr) or int(clr.split(".")[0]) != (10 if modern else 8):
        raise ValueError("Unexpected CLR. Review this host independently.")
    return str(year) + (".5+" if modern else " pre-.5")


def inspect(report, expected):
    data = json.loads(report.read_text(encoding="utf-8-sig"))
    lane = classify(int(data["RevitVersion"]), data["HostFileVersion"], data["ClrVersion"])
    if not str(data.get("HostBuild") or "").strip() or not uuid.UUID(data["PayloadMvid"]).int:
        raise ValueError("Missing host build or module identity")
    if data["PayloadFileSha256"].lower() != expected:
        raise ValueError("Payload hash differs from the supplied staged DLL")
    for flag in ("DisposableQaCopyAttested", "KhimNotWorkingInRevitAttested",
                 "RuntimeQaPreflightPassed", "ModelRollbackVerified"):
        if data.get(flag) is not True:
            raise ValueError(f"{flag} not verified")
    if data.get("CertificationStatus") != "PASS":
        raise ValueError("Runtime certification incomplete")
    if not data["Fixtures"] or any(f.get("Status") not in (0, "PASS") or
                                   isinstance(f.get("Status"), bool) for f in data["Fixtures"]):
        raise ValueError("Missing or incomplete fixture results")
    return lane


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--dll", type=Path)
    parser.add_argument("reports", nargs="*", type=Path)
    args = parser.parse_args()
    print("Static routes:", routes())
    if args.reports and not args.dll:
        parser.error("Use --dll with the exact staged KhimTools.dll")
    observed = set()
    if args.reports:
        digest = hashlib.sha256(args.dll.read_bytes()).hexdigest()
        observed = {inspect(path, digest) for path in args.reports}
    for year in THRESHOLDS:
        for suffix in (" pre-.5", ".5+"):
            name = str(year) + suffix
            print(name, "evidence supplied" if name in observed else "NOT VERIFIED")
    print("2027: no route. Manual host, MCP, mixed-install and installer review still required.")
    if args.reports and len(observed) < 4:
        raise SystemExit(1)
