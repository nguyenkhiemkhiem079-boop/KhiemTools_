# K-TOOLS 2.7.2 QA • isolated branch

Source baseline fdceaba1f6d43335757ca8c0a65939702aeb50f8. Verified files against 7ebdb9babcb6547298f5fad9bd1d54ed3d79fdd9. No release tag assumed. R02 remains unchanged.

## Results and limits

* Python source checks: `python -B -m unittest discover -s Docs/QA -p 'test_*.py' -v` in the selected source subset. 5/6 before f2632e93 (broken master/LICENSE URL), 6/6 after. The bootstrapper uses the MSI's existing UI/Resources/EULA.rtf via LicenseFile and rtfLicense. No license terms edited. [WiX schema](https://docs.firegiant.com/wix/schema/bal/wixstandardbootstrapperapplication/). Check the compiled installer on Windows. No separate third-party notice clearance inferred from the EULA.
* Linux, .NET SDK 8.0.428, MSBuild 17.11.71. Downloaded the 13 DoorWindowScheduleStandalone project files individually from GitHub and verified contents against the tested commit. [Provenance](../Research/BL-018-DoorSchedule-Source-Integration.md). NuGet restore and Release x64 compile succeeded. No dependency vulnerability audit in this build. Unsigned QA DLL SHA-256 8c64dffc7f1807344263d7072046c27c92eae4482cc999fb34b5bcff184ccd89. Check both MSB3277 conflicts in the actual host before acceptance.
* Inspected project and selected sources only. No full authenticated checkout via CLI, no workflow runs returned for ef38a45f. No full solution build, MSI build, signature verification, native Revit launch, host fixture run or output acceptance. No runtime item is marked complete.
* The Modern MSI component always names KhimTools.DoorSchedule.Revit2025.dll. A standalone 2026 build omits this project. Stage the 2025 payload before packaging and verify output from clean directories. Do not infer the 2026-only output is sufficient.
* update_info.json references an unverified v2.7.2 asset. Validate the exact release tag, hash and publisher against signed artifacts before testing upgrades. Do not repoint metadata to a QA build.

## Year selection on a machine without installed Revit APIs

| Year | Target | Manifest | Project refs | Package refs | KTOOL_REVIT2025 | ValidateRevitApiReference |
|---|---|---|---:|---:|---|---|
| 2022 | net48 | Legacy | 1 | 4 | no | exit 1 missing API (expected) |
| 2023 | net48 | Legacy | 1 | 4 | no | exit 1 missing API (expected) |
| 2024 | net48 | Legacy | 1 | 4 | no | exit 1 missing API (expected) |
| 2025 | net8.0-windows | Modern | 2 | 6 | yes | exit 0 via fallback |
| 2026 | net8.0-windows | Modern | 1 | 4 | no | exit 1 missing API (expected) |

Each evaluation used the main csproj with the row's TargetFramework and RevitVersionForReference. The references above count MSBuild items, not installed DLLs.

```sh
dotnet build KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/KhimTools.DoorSchedule.Revit2025.csproj -c Release -p:Platform=x64 -p:NuGetAudit=false
dotnet msbuild KhimTools/KhimTools.csproj -p:TargetFramework=$tf -p:RevitVersionForReference=$y -p:EnableWindowsTargeting=true -getProperty:RevitRequestedVersion,DefineConstants -getItem:ProjectReference,PackageReference
dotnet msbuild KhimTools/KhimTools.csproj -t:ValidateRevitApiReference -p:TargetFramework=$tf -p:RevitVersionForReference=$y -p:EnableWindowsTargeting=true
```

### Log excerpts (workspace prefix removed, repeated lines omitted)

```text
  Restored KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/KhimTools.DoorSchedule.Revit2025.csproj (in 26.09 sec).
sdk/sdk/8.0.428/Microsoft.Common.CurrentVersion.targets(2412,5): warning MSB3277: There was a conflict between "Microsoft.VisualBasic, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" and "Microsoft.VisualBasic, Version=10.1.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a". [KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/KhimTools.DoorSchedule.Revit2025.csproj]
sdk/sdk/8.0.428/Microsoft.Common.CurrentVersion.targets(2412,5): warning MSB3277: There was a conflict between "System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" and "System.Drawing, Version=8.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a". [KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/KhimTools.DoorSchedule.Revit2025.csproj]
  KhimTools.DoorSchedule.Revit2025 -> KhimTools/Tools/KhimArchitectural/DoorWindowScheduleStandalone/bin/x64/Release/net8.0-windows/KhimTools.DoorSchedule.Revit2025.dll
Build succeeded.
    2 Warning(s)
    0 Error(s)
Time Elapsed 00:00:44.53
KhimTools/KhimTools.csproj(67,5): error : Revit API references for requested year 2022 are unavailable; no matching package fallback exists. [TargetFramework=net48]
KhimTools/KhimTools.csproj(67,5): error : Revit API references for requested year 2023 are unavailable; no matching package fallback exists. [TargetFramework=net48]
KhimTools/KhimTools.csproj(67,5): error : Revit API references for requested year 2024 are unavailable; no matching package fallback exists. [TargetFramework=net48]
KhimTools/KhimTools.csproj(67,5): error : Revit API references for requested year 2026 are unavailable; no matching package fallback exists. [TargetFramework=net8.0-windows]
```

## R02 • 68 rows

Source: KTOOL_REA_ROADMAP_OPEN_SOURCE_OPTIMIZED_R02.xlsx, R01 Execution. Ribbon means a related command string exists in KhimTools/Core/RibbonBuilder.cs. Open means insufficient evidence here, not an assertion the feature is absent. See [16-wave plan](REA_IMPLEMENTATION_EXECUTION_PLAN.md) for acceptance criteria. BL-028 and BL-042 remain outside that schedule. Prioritize P0 host checks and installer lifecycle before P1 expansion.

| Task | Wave | Priority | Scope | Evidence or blocker |
|---|---|---|---|---|
| BL-001 | RB-01 | P0 | Beam Manual physical geometry + support | Ribbon • CmdBeamRebar (related entry only) |
| BL-002 | RB-02 | P0 | Beam auto detailing vs Manual parity | Open • task-specific evidence still required |
| BL-003 | RB-01 | P0 | Multi-Beam assignment | Ribbon • CmdBeamRebar (related entry only) |
| BL-004 | RB-01 | P0 | Rectangular Column generation | Ribbon • CmdColumnRebar (related entry only) |
| BL-005 | RB-02 | P0 | Circular Column generation | Ribbon • CmdMultiRoundColumnRebar (related entry only) |
| BL-006 | RB-02 | P0 | Slab top/bottom/support/rebar chairs | Ribbon • CmdSlabRebar (related entry only) |
| BL-007 | RB-02 | P0 | Foundation rebar | Ribbon • CmdFoundationRebar (related entry only) |
| BL-008 | RB-01 | P0 | Wall A actual Wall host | Ribbon • CmdWallRebar (related entry only) |
| BL-009 | RB-01 | P0 | Wall B actual Column host | Ribbon • CmdColumnWallRelatedRebarV1 (related entry only) |
| BL-010 | RB-03 | P1 | Wall opening/Tie/complex wall reinforcement | Open • task-specific evidence still required |
| BL-011 | RB-02 | P0 | Wall Dowel & Pullout | Open • task-specific evidence still required |
| BL-012 | RB-01 | P0 | Rebar Shape management | Ribbon • CmdLoadRebarShapes (related entry only) |
| BL-013 | RB-03 | P1 | Automatic rebar numbering/partition | Open • task-specific evidence still required |
| BL-014 | RB-03 | P1 | Rebar fabrication BBS/export | Open • task-specific evidence still required |
| BL-015 | RB-01 | P0 | Beam/Column/Wall/Slab detailing 2D/3D | Ribbon • CmdColumnDrawing (related entry only) |
| BL-016 | RB-03 | P2 | Bar edit: split/extend/crank/lap | Open • task-specific evidence still required |
| BL-017 | RB-04 | P2 | Stair/Ramp Rebar | Open • task-specific evidence still required |
| BL-018 | ARCH-01 | P0 | Door Schedule standalone integration | Built • 2025 only. Test schedule creation and repeat execution. |
| BL-019 | ARCH-01 | P1 | Door/Window Legend and Assembly | Ribbon • CmdCreateDoorAssemblies (related entry only) |
| BL-020 | ARCH-01 | P0 | Envelope wall area / internal-external | Open • task-specific evidence still required |
| BL-021 | ARCH-01 | P0 | Curtain Panel & Mullion quantities | Open • task-specific evidence still required |
| BL-022 | ARCH-02 | P1 | Room Finish Floor | Ribbon • CmdWallFloorFinishes (related entry only) |
| BL-023 | ARCH-02 | P1 | Room Wall Finish | Ribbon • CmdWallFloorFinishes (related entry only) |
| BL-024 | ARCH-02 | P1 | Ceiling Finishes by Rooms | Open • task-specific evidence still required |
| BL-025 | ARCH-03 | P2 | Tile layout & quantities | Open • task-specific evidence still required |
| BL-026 | ARCH-02 | P1 | Lintel + Wall beam/columns | Ribbon • CmdCreateLintels (related entry only) |
| BL-027 | ARCH-03 | P1 | Wall plaster/finish material paint | Open • task-specific evidence still required |
| BL-028 | ARCH-04 | P2 | Roof tiles/adaptive roof | Unassigned • outside 16 waves |
| BL-029 | ARCH-02 | P1 | Quick Archi CAD→Wall/Room | Ribbon • CmdQuickArchi (related entry only) |
| BL-030 | ARCH-02 | P1 | Room 3D + View setup | Ribbon • CmdRoom3DView (related entry only) |
| BL-031 | MEP-01 | P0 | MEP Wall/Floor clash opening create | Ribbon • CmdMepOpenings (related entry only) |
| BL-032 | MEP-02 | P1 | Beam/Column native opening | Open • task-specific evidence still required |
| BL-033 | MEP-02 | P1 | Linked model opening coordination | Open • task-specific evidence still required |
| BL-034 | MEP-02 | P1 | Penetration family library | Open • task-specific evidence still required |
| BL-035 | MEP-01 | P1 | MEP Elevation/Size annotations | Ribbon • CmdMepElevationTags (related entry only) |
| BL-036 | MEP-03 | P2 | Connector QC/System validation | Open • task-specific evidence still required |
| BL-037 | MEP-03 | P2 | Routing/Duct Pipe batch | Open • task-specific evidence still required |
| BL-038 | MEP-02 | P1 | MEP schedule & quantities | Open • task-specific evidence still required |
| BL-039 | QS-01 | P1 | Current QTO workbench audit | Ribbon • CmdQuantityTakeoff (related entry only) |
| BL-040 | QS-01 | P0 | Architectural envelope integrated schedule | Open • task-specific evidence still required |
| BL-041 | QS-02 | P1 | Cross-discipline BOQ | Open • task-specific evidence still required |
| BL-042 | QS-03 | P2 | Cost/progress/project store | Unassigned • outside 16 waves |
| BL-043 | QS-02 | P1 | Linked-model QTO | Open • task-specific evidence still required |
| BL-044 | QS-01 | P1 | Cubicost/XLSX reconciliation | Open • task-specific evidence still required |
| BL-045 | QS-02 | P1 | Rebar takeoff / BBS sync | Open • task-specific evidence still required |
| BL-046 | DOC-01 | P1 | Filter Manager | Ribbon • CmdFilterManager (related entry only) |
| BL-047 | DOC-01 | P1 | Parameter Manager | Ribbon • CmdParameterManager (related entry only) |
| BL-048 | DOC-01 | P1 | Modify Objects | Ribbon • CmdModifyObjects (related entry only) |
| BL-049 | DOC-01 | P1 | Dimension Tools | Ribbon • CmdDimensionTools (related entry only) |
| BL-050 | DOC-01 | P1 | Sheet Copy / Titleblock Sync | Ribbon • CmdSheetCopy (related entry only) |
| BL-051 | DOC-01 | P1 | Split Schedule | Ribbon • CmdSplitSchedule (related entry only) |
| BL-052 | DOC-02 | P1 | Callout + Sheet Auto Layout | Ribbon • CmdCalloutPro (related entry only) |
| BL-053 | DOC-02 | P2 | Export DWG/PDF + Excel batches | Source • SheetExportForm → ExportRetryQueue → SheetExportWorkflowService. PDF combined/single and DWG branches found. Excel and output files unverified. |
| BL-054 | DOC-02 | P2 | View/template management | Open • task-specific evidence still required |
| BL-055 | CORE-00 | P0 | Branch integration & freeze | Partial • isolated QA branch, no merge or production freeze. |
| BL-056 | CORE-01 | P1 | Mini standalone actual DLL | Open • task-specific evidence still required |
| BL-057 | CORE-01 | P1 | Workspace UX / unified design system | Ribbon • CmdToggleWorkspace (related entry only) |
| BL-058 | CORE-00 | P0 | Revit2025 runtime acceptance | Ribbon • CmdRuntimeQa (related entry only) |
| BL-059 | CORE-00 | P0 | Installer lifecycle / signing | Partial • EULA fixed. Verify signed installer, repair, upgrade, rollback and user-file preservation. |
| BL-060 | CORE-01 | P1 | SDK/API compatibility adapter | Partial • evaluated API selection, no host certification. |
| RA-01 | CORE-00 | P0 | Đối chiếu PHM hash | Open • task-specific evidence still required |
| RA-02 | CORE-00 | P0 | Khôi phục REA engine | Open • task-specific evidence still required |
| RA-03 | RB-01 | P0 | BIMSpeed rebar feature trace | Open • task-specific evidence still required |
| RA-04 | ARCH-02 | P1 | ATool contract cho API2025 | Open • task-specific evidence still required |
| RA-05 | DOC-01 | P1 | PHM re-inventory manifest/DLL | Open • task-specific evidence still required |
| RA-06 | ARCH-01 | P0 | Audit EnergyExtractor | Open • task-specific evidence still required |
| RA-07 | CORE-00 | P0 | Khóa branch và commit hiện tại | Recorded • REA fdceaba1 fixed as QA base only. |
| RA-08 | CORE-00 | P0 | Chuẩn hóa 10 checkpoint QA | Source • REA_ROADMAP_10_CHECKPOINTS.md exists. No runtime signoff. |
