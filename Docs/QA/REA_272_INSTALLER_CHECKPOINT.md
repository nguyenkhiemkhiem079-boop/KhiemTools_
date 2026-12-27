# K-TOOL 2.7.2 • updater and installer checkpoint

Branch only. Previous matrix: [host evidence](REA_272_HOST_MATRIX.md). Updater source at 08f470be. No release, installation, Windows host or real signing operation took place.

## Client release checks

* Ribbon CmdCheckUpdate retains metadata discovery. Its action now requests only the verified stable tag's canonical release notes page. No direct asset URL or fallback to latest is passed to the shell. Browser navigation after leaving the app is outside this check.
* Standalone AppUpdaterWindow shares UpdateService. Requires exact vMajor.Minor.Patch, one uploaded K-TOOLS.msi at the canonical URL and agreement between manifest SHA-256 and the GitHub release asset digest. Duplicate JSON properties, draft/prerelease, missing proof and conflicting metadata fail closed. No fallback tag or legacy ZIP update.
* Local trust assumption: the installed KhimTools_Installer.exe itself must be trusted and Authenticode-signed. The MSI must validate with the **same certificate thumbprint** as that launcher. Certificate rotation needs an independently trusted launcher update. QA executables are unsigned and cannot install. The release-side approved CertThumbprint check is unchanged. Recheck the MSI digest, signer and Windows Installer ProductVersion while holding a read lock. No rollback success is claimed on errors.
* Confirm registry discovery, trust chain and revocation, signed apphost, actual Windows PowerShell and read-only MSI COM, correct package identity, cancellation and msiexec result codes on a disposable Windows machine. Test tampered, differently signed, expired, offline and mismatched-version cases. No production metadata was changed.

## Verification

Linux .NET SDK 8.0.428. Standalone KhimTools/App/KhiemToolsApp.csproj net48 and net8.0-windows Release both succeeded, 0 errors/0 warnings. Main KhimTools.sln 2025 Release x64 0 errors/2 existing warnings. Main 2024 net48 cross-target build 0 errors/0 warnings with previous year-specific reference directory substitution. The other years' counts remain at b4d922b6 and have not been rerun against 08f470be.

* Tools/Verify-UpdaterDiscovery.ps1: 26/26 checks, deterministic HTTP and unsigned local fixture. Test compilation warns CA1416 about Windows registry paths linked into the portable test assembly.
* Docs/QA/Test-UpdaterTrust.ps1: five decisions using PowerShell test doubles and a temporary version of the embedded check replacing exit with return. This is not native Authenticode evidence.
* Docs/QA/test_installer_routes.py: reproduced eight failed assertions/subtests before the change. Five test methods passed after the change. Uses XML and the authored property expressions, not an MSI engine.
* Installer/Verify-MsiImplementation.ps1: 13/14 on previously staged 2024/2025 QA files, including 135 file inputs. Audit 12 requires Windows PowerShell and .NET Framework csc. The standalone DeploymentTests.cs null-hash expectation was updated; native Windows suite remains unrun.

## Installer behavior and recovery

[Microsoft INSTALLLEVEL](https://learn.microsoft.com/en-us/windows/win32/msi/installlevel) defaults to 1. Previously both feature base levels and both conditional levels were 1. Unmatched runtime groups now default to level 2. Matched ones drop to 1. Existing ALL_REVIT=1 stages both by explicit request. Unknown or 2027-only first installs stop before installing an unusable core-only set. Maintenance remains allowed via Installed. Verify HKLM InstallationPath detection on actual machines before rollout. Registry presence is not a patch or CLR test. The unchanged Burn chain delegates to the single vital MSI and has no patch-specific route. The 8.0.0 registry searches are not used to assert compatibility. [ARPNOREPAIR](https://learn.microsoft.com/en-us/windows/win32/msi/arpnorepair) and [ARPNOMODIFY](https://learn.microsoft.com/en-us/windows/win32/msi/arpnomodify) are removed rather than populated with 0. Test actual maintenance controls, side-by-side, explicit selection, upgrade and uninstall on Windows.

2026 warning breakdown stays at 146 CS0618 occurrences (including temporary WPF builds) and 6 MSB3277 conflicts. Compare hooks, terminations, anchorage and intersection output before replacing obsolete APIs. Record loaded versions of Microsoft.Extensions DI, Logging, both Abstractions, Options and Primitives on isolated .NET 8/10 hosts before resolving 6 vs 8 references. No redirects or warning suppression. No 2027 payload.

Revert this routing and test checkpoint first and then 08f470be only through review. Do not ship an older updater that lacks these checks. Preserve family libraries and configuration and use independent snapshots for non-reversible Revit patches.
