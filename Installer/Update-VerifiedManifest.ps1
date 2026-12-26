# Run separately after signing and publishing a release. This script never publishes.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [Parameter(Mandatory)][ValidatePattern('^[A-Fa-f0-9]{40}$')][string]$CertThumbprint
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$manifest = Join-Path $root 'update_info.json'
$msi = Join-Path $PSScriptRoot 'Output/K-TOOLS.msi'
$metadata = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json
$tag = "v$Version"
if ($metadata.latest_version -cne $tag) { throw 'Manifest version differs from the requested release.' }

# Keep the bytes stable across the signature and digest checks.
$handle = [IO.File]::Open($msi, 'Open', 'Read', 'Read')
try {
    $sig = Get-AuthenticodeSignature -LiteralPath $msi
    if ($sig.Status -ne 'Valid' -or !$sig.SignerCertificate -or
        $sig.SignerCertificate.Thumbprint -ne $CertThumbprint) {
        throw 'A valid MSI signature from the approved certificate is required.'
    }
    $hash = (Get-FileHash -LiteralPath $msi -Algorithm SHA256).Hash
    if ($hash -notmatch '^[a-fA-F0-9]{64}$') { throw 'Invalid local MSI hash.' }
} finally {
    $handle.Dispose()
}

$repo = 'nguyenkhiemkhiem079-boop/KhiemTools_'
$url = "https://github.com/$repo/releases/download/$tag/K-TOOLS.msi"
$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/tags/$tag" -TimeoutSec 30 -MaximumRedirection 0
if ($release.tag_name -cne $tag -or !($release.draft -is [bool]) -or $release.draft -or
    !($release.prerelease -is [bool]) -or $release.prerelease) {
    throw 'Expected a published stable release for the exact version.'
}
$assets = @($release.assets | Where-Object { $_.name -ceq 'K-TOOLS.msi' })
if ($assets.Count -ne 1 -or $assets[0].state -cne 'uploaded' -or
    $assets[0].browser_download_url -cne $url -or $assets[0].digest -ne "sha256:$hash") {
    throw 'Release MSI URL or digest is absent, ambiguous or different from the signed local file.'
}
$metadata | Add-Member NoteProperty download_url_msi $url -Force
$metadata | Add-Member NoteProperty sha256_msi $hash -Force
$temp = "$manifest.$([guid]::NewGuid()).tmp"
try {
    [IO.File]::WriteAllText($temp, ($metadata | ConvertTo-Json -Depth 10), [Text.Encoding]::UTF8)
    [IO.File]::Replace($temp, $manifest, "$manifest.$([guid]::NewGuid()).bak")
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
