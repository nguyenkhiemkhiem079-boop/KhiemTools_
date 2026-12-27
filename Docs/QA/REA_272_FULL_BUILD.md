# 2.7.2 full solution checkpoint at b03d678e

Supersedes earlier checkout limits. 991 blobs at ecf65f47 matched public GitHub tree after line-ending normalization. SDK 8.0.428 on Linux. Two extractions compared. Unmodified solution silently picked Debug for Domain and Door. Clean build after fdd996b8 preserved Release x64. All 19 Modern MSI component inputs present, referenced DLLs byte-identical to Release builds, no Revit API binaries in output. QA KhimTools.dll SHA-256 b8436473cb290f70f1296f373cd9bb36f8b5a48b0b77a368c1c73ff40efdbdc5.

Single-node restore and build succeeded after parallel restore failure. Set Configuration=Release, Platform=x64, RevitRequestedVersion=RevitVersionForReference=2025, EnableWindowsTargeting=true, DeployKhimToolsBundle=false. Use dotnet restore KhimTools.sln -m:1 then dotnet build KhimTools.sln -m:1 -f net8.0-windows --no-restore with those properties. Ten portable suites ran sequentially against original source. Six static tests passed. RevitSmoke compiled only.

```text
  KhimTools.Domain -> src/KhimTools.Domain/bin/x64/Release/net8.0/KhimTools.Domain.dll
  KhimTools.DoorSchedule.Revit2025 -> KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/bin/x64/Release/net8.0-windows/KhimTools.DoorSchedule.Revit2025.dll
  KhimTools -> KhimTools/bin/Release/net8.0-windows/KhimTools.dll
  KhimTools.RevitSmoke -> Diagnostics/KhimTools.RevitSmoke/bin/Release/net8.0-windows/KhimTools.RevitSmoke.dll
    12 Warning(s)
    0 Error(s)
K-Architectural domain QA: PASS (14 assertions)
BEAM_BATCH_CONTRACT=PASS (11 assertions); synthetic transaction doubles, LIVE_REVIT=NOT_EXECUTED.
DUAL_WALL_BATCH_CONTRACT=PASS (13 assertions); synthetic doubles only; LIVE_REVIT=NOT_EXECUTED
GOLDEN_REGRESSION_ACCEPTANCE=PASS (238 assertions)
K-MEP domain QA: PASS (12 assertions)
PASS: MCP protocol, canonical service and local stdio contract (34 checks)
K-QS domain QA: PASS (16 assertions)
REBAR_WORLD_POSITION_CONTRACT=PASS (8 assertions); synthetic API only; LIVE_REVIT=NOT_EXECUTED
REVIT_COMPAT_UNIT=PASS (12 checks); synthetic API only, no live Revit execution.
UPDATER_CONTRACT=PASS (6 checks); deterministic fake HTTP, no live network or installation.
```

NuGetAudit enabled for all dependencies at low threshold on four projects. List-vulnerable failed to reconcile conditional references in main and smoke. Checked 25 restored pairs independently against NuGet.org base and update snapshot of 2026-12-24 using NuGet.Versioning VersionRange.Satisfies. Zero matches. Nice3point packages are community references only. MSB3277 VisualBasic and Drawing conflicts, CS0108 form Load and CS0618 ElementId calls remain at this checkpoint.

The previous installer step 5 wrote unsigned fixture metadata. New release validator requires signer, published stable tag, official URL and matching SHA-256. 11 offline PowerShell tests passed, including backup. Signatures and release responses were simulated. Both v2.7.2 release and tag API checks returned 404. Original manifest unchanged. The separate AppUpdaterWindow deployment path still requires review of its optional digest. No live installation, upgrade, repair, rollback, MCP host, native PDF/DWG or model acceptance. See REA_272_BRANCH_EVIDENCE.md for task matrix.

For rollback review reverts in reverse order b03d678e, 0acba4e3, 9ce22faf, 8cd8b215, fdd996b8. Do not advertise unsigned artifacts.
