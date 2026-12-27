# K-TOOL 2.7.2 • compatibility checkpoint b4d922b6

Release withheld. Cross-compilation is independent of native host acceptance. No Revit installation, update, signing, release or deployment performed. Supersedes the compile counts at ce27b4dc. The previous ten portable suites belong to that earlier checkpoint.

## Source and build

QA branch codex/rea-272-qa-fdceaba1, REA base fdceaba1. Confirmed all twelve files in b4d922b6 by GitHub readback. Linux SDK 8.0.428, isolated year directories, Release x64, single-node, EnableWindowsTargeting=true, DeployKhimToolsBundle=false, NuGetAudit enabled all/low. Source was recompiled after fixing ID import, tag selection, Load handler naming and runtime report fields. No changes to design rules. Numeric import preserves Int64 on hosts with that constructor. Earlier APIs check Int32 bounds before conversion. ElementTags previously cast long to int on all NET48 hosts, including 2024. Test fixtures used both constructor shapes.

|Year|Target|Nice3point API + APIUI|Errors|Warnings|
|---|---|---|---:|---:|
|2022|net48|2022.1.1|0|0|
|2023|net48|2023.0.1|0|0|
|2024|net48|2024.0.0|0|0|
|2025|net8.0-windows|2025.0.2|0|2|
|2026|net8.0-windows|2026.0.4|0|152|

2025 built KhimTools.sln including DoorSchedule and RevitSmoke using its repository fallback. Other years built KhimTools/KhimTools.csproj with **only the fixed C drive API lookup path replaced in disposable copies** by the directory containing the corresponding NuGet reference pair. Year guards retained. No API path substitution committed. No host API DLL redistributed. The separate report test project was built independently. The baseline and modified main compilation do not include that test project.

2025 has MSB3277 for Microsoft.VisualBasic and System.Drawing in DoorSchedule. 2026 has 146 CS0618 warning instances including WPF temporary compilation (RebarHookOrientation, Rebar.SetHookOrientation, Rebar.CreateFromCurves and Curve.Intersect) and six MSB3277 Microsoft.Extensions conflicts (DI, Logging, both Abstractions, Options and Primitives). Do not replace termination semantics or force assembly redirects before native checks. Counts include repeated source locations. In particular, 2026 compilation does not validate loading the shared 2025 payload.

### QA output SHA-256 for KhimTools.dll

```text
2022 99206351c010a37fba948c61c492c34ac5fc10b7f56d9a4a70daf9faa712de91
2023 39b155a06c6484f83f46ed90b0c1eec745a992a044b3930ebacaf97b4385c1f3
2024 e6033be8ac367efb8eae241b7f92e4b120c93f3c0fca220d44c86880f8aac0a4
2025 ef194af1e99cafbcf1700a6882f89fd466096c9c03a05c4060f86357e897d4f1
2026 3826157e3bfff70247ce7c1e522f76d17ad3ef986a5de46fa578c9f663603564
```

## Installer and test evidence

* 2024 Legacy + 2025 Modern combined as the installer build script intends. 135 MSI file inputs resolved, 19 Modern file inputs verified, two project DLLs byte-identical to x64 Release. Verify-MsiImplementation.ps1 stopped at a hard-coded path separator. After Join-Path, 13/14 passed. Audit 12 calls Windows PowerShell and Framework csc.exe. Verify-RevitRuntimeQA.ps1 previously reached 7/9, blocked on Windows PowerShell for checks 7 and 8. No signed MSI, WiX build, repair or upgrade acceptance.
* Verify-RuntimeQaHarness.ps1 moved from 64/65 to 65/65 after normalizing file separators and distinguishing CmdRebarFixtureQa, an actual QA command, from production code. Namespace check covers usages, not just declarations. Old API 10 and new API 14 contract assertions passed via Tests/KhimTools.Revit.Compatibility.Tests. Windows Verify-RevitCompatibility.ps1 still needs installed APIs.
* Tests/KhimTools.RuntimeEvidence.Contract exercised JSON and summary serialization from actual report code on a portable assembly. This validates evidence formatting only. Four host matrix tests covered static routing, build thresholds, unknown builds, missing rollback, payload drift and incomplete fixtures. No live QA report exists.
* Previous release gate requires publisher pin, matching published release tag, exact URL and signature-verified MSI digest. No proof has arrived for v2.7.2. The live browser download and older AppUpdaterWindow path still need runtime review. Do not publish the QA hashes above to update_info.json.

## Host release matrix

|Lane|Required runtime observation|Routing|Status|
|---|---|---|---|
|2025 before .5|CLR 8.x, capture exact build|Modern, Door expected|NOT VERIFIED|
|2025.5 starting 25.5.0.57|CLR 10.x, capture exact build|same Modern|NOT VERIFIED|
|2026 before .5|CLR 8.x, capture exact build|same Modern, Door hidden|NOT VERIFIED|
|2026.5 starting 26.5.0.55|CLR 10.x, capture exact build|same Modern|NOT VERIFIED|
|2027|CLR 10.x|No package, registry or build route|OUT OF SCOPE FOR ROLLOUT|

Sources: [Autodesk 2025.5](https://help.autodesk.com/cloudhelp/2025/ENU/RevitReleaseNotes/files/2025updates/RevitReleaseNotes_2025updates_2025_5_html.html), [Autodesk 2026.5](https://help.autodesk.com/cloudhelp/2026/ENU/RevitReleaseNotes/files/2026updates/RevitReleaseNotes_2026updates_2026_5_html.html), [Autodesk 2027](https://help.autodesk.com/cloudhelp/2027/ENU/Revit-WhatsNew/files/GUID-8D7A4715-EAF8-4BD1-BE78-061F900D0BCE.htm). Do not update a workstation for testing. Neither .5 update supports uninstall. Use independent disposable Windows images. An unverified runtime is not proof of failure.

PackageContents.xml routes 2025 and 2026 to Contents/Modern/KhimTools.addin. Both use the same KhimTools.dll. WiX detection uses registry years only. The MSI feature defaults to level 1, so the level-1 condition alone does not exclude systems without a detected year. MSI and Burn detect a specific 8.0.0 value, which cannot certify the running CLR. No patch split. Test side by side in both directions (2025 pre-.5 + 2026.5, then 2025.5 + 2026 pre-.5). Verify identical payload after install and repair, launch each separately, then test concurrent startup, no duplicate commands or DLL resolution drift, upgrade and rollback preserving configuration and family libraries.

In Runtime QA on an attested detached disposable model, collect runtime-qa.json and summary after preflight. Record exact executable file version, Revit VersionBuild, CLR, loaded module MVID and payload file SHA-256. File hash is of assembly.Location, not a memory signature. Compare with staged DLL and preserve logs before any replacement.

```sh
python Docs/QA/check_host_matrix.py --dll /path/to/staged/KhimTools.dll /path/to/reports/*/runtime-qa.json
```

Tool reports evidence presence only. Reject drift and independently review negative and skipped cases. Verify Sheet Exporter PDF/DWG cancel, locked files, combined and single output, Door schedule repeat, rebar hooks and Undo, MEP wall/floor cuts and rollback, existing MCP and API operations via actual ribbon. CLI cannot certify model correctness, MCP, publisher or installation. Preserve Native logs by lane. Restore previous signed package or disposable machine snapshot as appropriate. To undo source changes revert this documentation/test commit and b4d922b6 on the isolated branch. No master changes.
