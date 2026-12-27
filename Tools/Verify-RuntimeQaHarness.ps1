param([string]$Root = (Join-Path $PSScriptRoot ".."))
$ErrorActionPreference = "Stop"
$qaRoot = Join-Path $Root "KhimTools\Tools\KhimGen\RuntimeQa"
$passed = 0
$failed = 0

function Pass([string]$name) { $script:passed++; Write-Host "[PASS] $name" -ForegroundColor Green }
function Fail([string]$name, [string]$detail) { $script:failed++; Write-Host "[FAIL] $name - $detail" -ForegroundColor Red }
function Require-File([string]$relative, [string]$label) {
    $path = Join-Path $Root $relative
    if (Test-Path $path) { Pass $label; return $true }
    Fail $label "Missing $relative"; return $false
}
function Require-Token([string]$file, [string]$token, [string]$label) {
    $path = Join-Path $Root $file
    if ((Get-Content $path -Raw) -match [regex]::Escape($token)) { Pass $label; return $true }
    Fail $label "Token '$token' missing"; return $false
}

Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Commands\CmdRuntimeQa.cs" "CmdRuntimeQa exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Core\IRuntimeQaFixture.cs" "Fixture interface exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" "Registry exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaReportWriter.cs" "Report writer exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "Safety guard exists" | Out-Null
Require-File "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs" "Existing Rebar fixture still exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SettingsRecoveryRuntimeFixture.cs" "Settings recovery host fixture exists" | Out-Null
Require-File "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SlabMultiPanelAtomicityRuntimeFixture.cs" "Slab multi-panel atomicity host fixture exists" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" "new SettingsRecoveryRuntimeFixture()" "Settings recovery fixture is registered" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" "new SlabMultiPanelAtomicityRuntimeFixture()" "Slab multi-panel atomicity fixture is registered" | Out-Null
Require-Token "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs" "I confirm KHIM (JAYK) is not working in any Revit session for the full duration of this QA run." "Legacy Rebar fixture requires the full-run safe-window attestation" | Out-Null
Require-Token "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs" "I confirm the active project is a detached disposable QA copy" "Legacy Rebar fixture requires detached disposable-model consent" | Out-Null
Require-Token "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs" "qaContext.TryPrepareForRun(out string safetyReason)" "Legacy Rebar fixture runs common document preflight and captures a baseline" | Out-Null
Require-Token "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs" "RuntimeQaSafetyGuard.VerifyRollback(doc, qaContext.InitialFingerprint" "Legacy Rebar fixture verifies complete post-rollback model state" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" "new RectangularSlabPreviewRuntimeFixture()" "Existing rectangular slab preview fixture remains registered" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" "new SlabOpeningPreviewRuntimeFixture()" "Existing slab opening preview fixture remains registered" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SlabMultiPanelAtomicityRuntimeFixture.cs" "RebarPreviewService.Capture" "Atomicity fixture captures production-generator previews before create" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SlabMultiPanelAtomicityRuntimeFixture.cs" "TransactionBoundary.Execute" "Atomicity fixture exercises one production transaction boundary" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SlabMultiPanelAtomicityRuntimeFixture.cs" "SlabBatchFailureInjectionException" "Panel B failure injection is isolated to fixture code" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SlabMultiPanelAtomicityRuntimeFixture.cs" "RuntimeQaSafetyGuard.VerifyRollback" "Atomicity fixture verifies exact rollback fingerprints and temporary IDs" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRegistry.cs" 'Id = "SETTINGS"' "Settings recovery suite is selectable" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SettingsRecoveryRuntimeFixture.cs" "TryReplacePayload" "Settings fixture injects corruption only inside rollback group" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Fixtures\SettingsRecoveryRuntimeFixture.cs" "VerifyAdditionalRollbackState" "Settings fixture verifies exact payload restoration" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaFixtureBase.cs" "groupRollbackSucceeded && RuntimeQaSafetyGuard.VerifyRollback" "Fixture result requires transaction-group rollback" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaFixtureBase.cs" "Transaction group did not start; fixture execution was blocked" "Fixture does not run without a started rollback group" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "!before.ElementIds.SetEquals(after.ElementIds)" "Rollback verification compares exact element-ID sets" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "fingerprint.ElementStates.Add(element.Id, CaptureElementState(element))" "Every collected element receives a content fingerprint" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "parameter.AsDouble()" "Content fingerprints capture parameter values and storage types" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "locationCurve.Curve.Tessellate()" "Content fingerprints include element location geometry" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" 'FormatPoint(bounds.Min)' "Content fingerprints include element bounds" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "!StatesMatch(before.ElementStates, after.ElementStates)" "Rollback comparison detects in-session content changes" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "added: {6}; deleted: {7}; modified/version-changed: {8}" "Integrity diagnostics distinguish added, deleted and modified IDs" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "(+{0} more)" "Integrity diagnostics cap long ID lists and retain totals" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "Could not capture exact element IDs and content fingerprints" "Incomplete model snapshots fail closed" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaFixtureBase.cs" "Transaction group disposal failed" "Transaction-group disposal uncertainty fails rollback verification" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRunner.cs" "Certification(run.Fixtures, wholeRunRollbackVerified)" "Whole-run model rollback gates certification" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRunner.cs" 'if (modelRollbackVerified == false) return "FAIL";' "Failed final rollback can never certify PASS" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaReportWriter.cs" "MODEL ROLLBACK DETAILS:" "Whole-run integrity diagnostics are written to the report" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaContext.cs" "IsDisposableQaCopyConfirmed" "Runtime context records disposable QA-copy confirmation" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaContext.cs" "IsSafeRevitWindowConfirmed" "Runtime context records the operator's Revit-use safety attestation" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "confirm that this is a disposable detached QA copy" "Safety guard blocks unconfirmed models" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaSafetyGuard.cs" "confirm KHIM (JAYK) is not working in any Revit session during this QA run" "Safety guard blocks QA during the user's Revit work" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaFixtureBase.cs" "RuntimeQaSafetyGuard.CanRun(context, out reason)" "Every fixture checks model consent before transaction start" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Forms\RuntimeQaForm.cs" "I confirm this is a detached disposable QA copy" "Dashboard presents explicit disposable-model consent" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Forms\RuntimeQaForm.cs" "I confirm KHIM (JAYK) is not working in any Revit session during this QA run." "Dashboard presents explicit Revit-use safety attestation" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Forms\RuntimeQaForm.cs" "bool allowed = _context != null && _context.IsSafeRevitWindowConfirmed && _context.IsDisposableQaCopyConfirmed" "Dashboard enables fixture actions only after both confirmations" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Forms\RuntimeQaForm.cs" "BLOCKED: confirm KHIM is not working in Revit and this is a detached disposable QA copy" "Dashboard blocks fixture launch without both confirmations" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaRunner.cs" "CreateBlocked(fixture, preflightMessage)" "Runner records blocked fixture results when safety preflight fails" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Models\QaRunResult.cs" "public bool? ModelRollbackVerified" "Run result distinguishes unverified rollback from failure" | Out-Null
Require-Token "KhimTools\Tools\KhimGen\RuntimeQa\Core\RuntimeQaReportWriter.cs" 'run.ModelRollbackVerified == null ? "NOT RUN"' "Report labels unexecuted rollback verification as NOT RUN" | Out-Null

$contextText = Get-Content (Join-Path $qaRoot "Core\RuntimeQaContext.cs") -Raw
$constructorStart = $contextText.IndexOf("public RuntimeQaContext(", [StringComparison]::Ordinal)
$prepareStart = $contextText.IndexOf("internal bool TryPrepareForRun(", [StringComparison]::Ordinal)
if ($constructorStart -ge 0 -and $prepareStart -gt $constructorStart -and $contextText.Substring($constructorStart, $prepareStart - $constructorStart) -notmatch "CaptureFingerprint") {
    Pass "Opening the dashboard does not scan or fingerprint the active model"
} else { Fail "Deferred model fingerprint" "The constructor must not scan the model; snapshot only after safety preflight" }

$runnerText = Get-Content (Join-Path $qaRoot "Core\RuntimeQaRunner.cs") -Raw
$preflightPosition = $runnerText.IndexOf("prepared = context.TryPrepareForRun(out preflightMessage);", [StringComparison]::Ordinal)
$blockedPosition = $runnerText.IndexOf("if (!prepared && selectedFixtures.Count > 0)", [StringComparison]::Ordinal)
$fixturePosition = $runnerText.IndexOf("QaFixtureResult result = fixture.Run(context);", [StringComparison]::Ordinal)
$metadataPosition = $runnerText.IndexOf("RevitVersion = !prepared", [StringComparison]::Ordinal)
if ($preflightPosition -ge 0 -and $blockedPosition -gt $preflightPosition -and $fixturePosition -gt $blockedPosition -and $metadataPosition -gt $preflightPosition) {
    Pass "Runner preflight precedes metadata reads and fixture execution is behind the blocked gate"
} else { Fail "Runner safety-preflight order" "Expected preflight before metadata and fixture execution only in the prepared branch" }

$legacyText = Get-Content (Join-Path $Root "KhimTools\Tools\KhimStructural\RebarTool\Commands\CmdRebarFixtureQa.cs") -Raw
$legacyConsentPosition = $legacyText.IndexOf("if (!ConfirmSafetyAttestations())", [StringComparison]::Ordinal)
$legacyPreflightPosition = $legacyText.IndexOf("qaContext.TryPrepareForRun(out string safetyReason)", [StringComparison]::Ordinal)
$legacyTransactionPosition = $legacyText.IndexOf("new TransactionGroup(doc,", [StringComparison]::Ordinal)
$legacyRollbackPosition = $legacyText.IndexOf("RuntimeQaSafetyGuard.VerifyRollback(doc, qaContext.InitialFingerprint", [StringComparison]::Ordinal)
$legacyReportPosition = $legacyText.IndexOf("reportPath = WriteReport(doc, checks)", [StringComparison]::Ordinal)
if ($legacyConsentPosition -ge 0 -and $legacyPreflightPosition -gt $legacyConsentPosition -and
    $legacyTransactionPosition -gt $legacyPreflightPosition -and $legacyRollbackPosition -gt $legacyTransactionPosition -and
    $legacyReportPosition -gt $legacyRollbackPosition) {
    Pass "Legacy Rebar fixture confirms safety, captures baseline, mutates only inside rollback group, verifies restoration and reports afterward"
} else { Fail "Legacy Rebar fixture safety order" "Expected consent, common preflight, transaction group, exact rollback verification, then final report" }

$reportText = Get-Content (Join-Path $qaRoot "Core\RuntimeQaReportWriter.cs") -Raw
if ($reportText -match 'run\.ModelRollbackVerified\s*==\s*null\s*\?\s*"NOT RUN"') { Pass "Report keeps unexecuted rollback verification distinct from failed verification" } else { Fail "Rollback NOT RUN reporting" "A missing baseline must not be reported as rollback failure" }

$status = Get-Content (Join-Path $Root "KhimTools\Tools\KhimGen\RuntimeQa\Models\QaStatus.cs") -Raw
if ($status -match "PASS" -and $status -match "FAIL" -and $status -match "BLOCKED" -and $status -match "SKIPPED" -and $status -match "NOT_RUN") { Pass "Status enum contains PASS/FAIL/BLOCKED/SKIPPED/NOT_RUN" } else { Fail "Status enum" "Required statuses are incomplete" }
$safety = Get-Content (Join-Path $qaRoot "Core\RuntimeQaSafetyGuard.cs") -Raw
if ($safety -notmatch "catch\s*\{\s*\}") { Pass "Model snapshot and temporary-ID read failures are not swallowed" } else { Fail "Safety guard exception handling" "A model-integrity read failure could be mistaken for a clean rollback" }
if ($safety -notmatch "VersionGuid") { Pass "In-session integrity does not rely on save-scoped VersionGuid" } else { Fail "In-session fingerprint design" "VersionGuid alone cannot detect all unsaved in-session changes" }

$fixtureBase = Get-Content (Join-Path $qaRoot "Core\RuntimeQaFixtureBase.cs") -Raw
$lifecycleTokens = @("group.Start()", "ExecuteFixture(context, result)", "group.RollBack()", "RuntimeQaSafetyGuard.VerifyRollback", "RuntimeQaSafetyGuard.AddRollbackCheck")
$lifecyclePositions = @($lifecycleTokens | ForEach-Object { $fixtureBase.IndexOf($_, [StringComparison]::Ordinal) })
if (($lifecyclePositions | Where-Object { $_ -lt 0 }).Count -eq 0 -and ($lifecyclePositions | Sort-Object -Unique).Count -eq $lifecyclePositions.Count -and (($lifecyclePositions | Sort-Object) -join ",") -eq ($lifecyclePositions -join ",")) {
    Pass "Fixture transaction, rollback, comparison and reporting lifecycle is ordered"
} else { Fail "Fixture rollback lifecycle order" "Expected start, execute, confirmed rollback, fingerprint comparison, then result reporting" }

$allQa = Get-ChildItem $qaRoot -Recurse -Filter "*.cs" | Get-Content -Raw
if ($allQa -match "TransactionGroup" -and $allQa -match "\.RollBack\(\)") { Pass "TransactionGroup rollback pattern exists" } else { Fail "TransactionGroup rollback" "Fixture rollback boundary missing" }
if ($allQa -match "Path\.GetTempPath\(\)" -and $allQa -match "RuntimeQA") { Pass "Filesystem QA uses temp paths" } else { Fail "Temp filesystem policy" "Runtime QA output is not isolated under temp" }
if ($allQa -notmatch "Task\.Run|Parallel\.ForEach|\.AsParallel\(") { Pass "No background/parallel Revit API work" } else { Fail "Revit API threading" "Unsafe background API pattern found" }
if ($allQa -notmatch "\.Assimilate\(\)") { Pass "QA fixture groups do not assimilate" } else { Fail "QA rollback policy" "A QA fixture calls Assimilate" }

$prodFiles = Get-ChildItem (Join-Path $Root "KhimTools") -Recurse -Filter "*.cs" | Where-Object {
    $source = $_.FullName.Replace([char]92, [char]47)
    $source -notlike "*/Tools/KhimGen/RuntimeQa/*" -and $source -notlike "*/Core/RibbonBuilder.cs" -and
        $source -notlike "*/Tools/KhimStructural/RebarTool/Commands/CmdRebarFixtureQa.cs"
}
$prodText = ($prodFiles | Get-Content -Raw) -join "`n"
if ($prodText -notmatch "\bKhimTools\.RuntimeQa\b") { Pass "Production code does not depend on QA namespace" } else { Fail "Dependency direction" "A production source file references the QA namespace" }

$cmd = Get-Content (Join-Path $qaRoot "Commands\CmdRuntimeQa.cs") -Raw
if ($cmd -match "ShowDialog" -and $cmd -notmatch "RunAll\(context\)") { Pass "No automatic QA run at startup" } else { Fail "Startup boundary" "CmdRuntimeQa should wait for explicit user action" }
$report = Get-Content (Join-Path $qaRoot "Core\RuntimeQaReportWriter.cs") -Raw
if ($report -match "runtime-qa\.json" -and $report -match "runtime-qa\.txt") { Pass "JSON and human-readable reports" } else { Fail "Report outputs" "Expected report names missing" }

Write-Host "RUNTIME QA HARNESS AUDIT: $passed / $($passed + $failed) PASSED" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
Write-Host "STATIC CONTRACT AUDIT ONLY; live Autodesk Revit fixtures were not executed."
if ($failed -gt 0) { exit 1 } else { exit 0 }
