"""Run after a clean KhimTools.sln 2025 Release x64 build. No MSI launch."""
from pathlib import Path
import xml.etree.ElementTree as ET
import filecmp

ROOT = Path(__file__).resolve().parents[2]
MSI = ROOT / 'Installer/K-TOOLS.MSI'
OUT = ROOT / 'KhimTools/bin/Release/net8.0-windows'


def check():
    files = ET.parse(MSI / 'Components/Components.Modern.wxs').findall('.//{*}File')
    if not files:
        raise ValueError('No Modern MSI files')
    for entry in files:
        path = (MSI / entry.attrib['Source'].replace('\\', '/')).resolve()
        if not path.is_relative_to(ROOT) or not path.is_file() or not path.stat().st_size:
            raise ValueError(f'Missing, empty or external Modern file: {path}')
    for api in ('RevitAPI.dll', 'RevitAPIUI.dll'):
        if (OUT / api).exists():
            raise ValueError('Host API copied to runtime output: ' + api)
    for ref in ('src/KhimTools.Domain/bin/x64/Release/net8.0/KhimTools.Domain.dll',
                'KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/bin/x64/Release/net8.0-windows/KhimTools.DoorSchedule.Revit2025.dll'):
        path = ROOT / ref
        if not path.is_file() or not filecmp.cmp(path, OUT / path.name, shallow=False):
            raise ValueError(f'Missing or different x64 Release reference: {path.name}')
    print(f'{len(files)} Modern component inputs present, two x64 Release references identical, no host API DLLs')


if __name__ == '__main__':
    check()
