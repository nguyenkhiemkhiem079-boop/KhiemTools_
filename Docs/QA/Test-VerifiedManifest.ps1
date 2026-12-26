# Offline contract tests. All writes use temporary files. No real installer or signing.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$dir = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
try {
    $null = New-Item -ItemType Directory -Path (Join-Path $dir 'Installer/Output') -Force
    $script = Join-Path $dir 'Installer/Update-VerifiedManifest.ps1'
    Copy-Item (Join-Path $root 'Installer/Update-VerifiedManifest.ps1') $script
    $manifest = Join-Path $dir 'update_info.json'
    $msi = Join-Path $dir 'Installer/Output/K-TOOLS.msi'
    [IO.File]::WriteAllText($msi, 'fixture')
    $expected = (Get-FileHash $msi -Algorithm SHA256).Hash
    $pin = 'A' * 40
    function Get-AuthenticodeSignature {
        param($LiteralPath)
        if ($LiteralPath -ne $msi) { throw 'unexpected file' }
        @{Status=$status; SignerCertificate=@{Thumbprint=$signer}}
    }
    function Invoke-RestMethod {
        param($Uri,$TimeoutSec,$MaximumRedirection)
        if ($Uri -cne 'https://api.github.com/repos/nguyenkhiemkhiem079-boop/KhiemTools_/releases/tags/v2.7.2') { throw 'unexpected URL' }
        return $evidence
    }
    $cases = 'unsigned','wrong signer','draft','preview','tag','url','digest','missing','duplicate','version','valid'
    foreach ($case in $cases) {
        $signer = $pin
        $status = 'Valid'
        $asset = @{ name='K-TOOLS.msi'; state='uploaded'; digest="sha256:$expected"
            browser_download_url='https://github.com/nguyenkhiemkhiem079-boop/KhiemTools_/releases/download/v2.7.2/K-TOOLS.msi' }
        $evidence = @{tag_name='v2.7.2'; draft=$false; prerelease=$false; assets=@($asset)}
        $v = 'v2.7.2'
        switch ($case) {
            'unsigned' { $status='NotSigned' }
            'wrong signer' { $signer='B'*40 }
            'draft' { $evidence.draft=$true }
            'preview' { $evidence.prerelease=$true }
            'tag' { $evidence.tag_name='v2.7.1' }
            'url' { $asset.browser_download_url='https://example.invalid/K-TOOLS.msi' }
            'digest' { $asset.digest='sha256:' + ('0'*64) }
            'missing' { $asset.Remove('digest') }
            'duplicate' { $evidence.assets+=@($asset) }
            'version' { $v='v2.7.1' }
        }
        $before = @{latest_version=$v; name='fixture'} | ConvertTo-Json
        [IO.File]::WriteAllText($manifest,$before)
        $rejected = $false
        try { & $script -Version 2.7.2 -CertThumbprint $pin }
        catch { if ($case -eq 'valid') { throw }; $rejected=$true }
        $after = [IO.File]::ReadAllText($manifest)
        if ($case -ne 'valid') {
            if (!$rejected -or $after -cne $before) { throw "unexpected write or acceptance: $case" }
        } else {
            $result = $after | ConvertFrom-Json
            if ($result.sha256_msi -ne $expected -or $result.download_url_msi -cne $asset.browser_download_url -or $result.name -ne 'fixture') { throw 'invalid result' }
            $backup = Get-ChildItem $dir -Filter '*.bak'
            if ([IO.File]::ReadAllText($backup.FullName) -cne $before) { throw 'invalid backup' }
        }
    }
    "PASS $($cases.Count) offline manifest cases"
} finally {
    if (Test-Path $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
}
