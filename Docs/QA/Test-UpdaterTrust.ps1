# Offline PowerShell trust contract. Never runs an installer or queries the certificate store.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$source = Get-Content (Join-Path $root 'KhimTools/App/Deployment/SafeDeploymentEngine.cs') -Raw
$match = [regex]::Match($source,'(?s)const string check = @"(?<code>.*?)";')
if (!$match.Success) { throw 'Trust program not found' }
$code = $match.Groups['code'].Value
$tokens = $null
$errors = $null
[void][System.Management.Automation.Language.Parser]::ParseInput($code,[ref]$tokens,[ref]$errors)
if ($errors) { throw $errors }
$program = [scriptblock]::Create(($code -replace '\bexit (\d+)', 'return $1'))
function Get-AuthenticodeSignature {
    param($LiteralPath)
    if ($LiteralPath -eq 'launcher') { return $launcher }
    if ($LiteralPath -eq 'package') { return $package }
    throw 'Unexpected signature path'
}
function New-Object {
    param($ComObject)
    if ($ComObject -ne 'WindowsInstaller.Installer') { throw 'Unexpected COM object' }
    $mock = [pscustomobject]@{}
    $mock | Add-Member ScriptMethod OpenDatabase { param($file,$mode) if ($file -ne 'package' -or $mode -ne 0) {throw 'Unexpected database mode'}; $this }
    $mock | Add-Member ScriptMethod OpenView { param($query) if ($query -notmatch 'ProductVersion') { throw 'Missing product check' }; $this }
    $mock | Add-Member ScriptMethod Execute {}
    $mock | Add-Member ScriptMethod Fetch { $this }
    $mock | Add-Member ScriptMethod StringData { param($field) if ($field -ne 1) {throw 'Unexpected column'}; $product }
    return $mock
}
$old = @($env:KTOOLS_SELF,$env:KTOOLS_MSI,$env:KTOOLS_VERSION)
try {
    $env:KTOOLS_SELF = 'launcher'
    $env:KTOOLS_MSI = 'package'
    $env:KTOOLS_VERSION = '2.7.2'
    foreach ($case in 0,1,2,3,4) {
        $product = '2.7.2'
        $launcher = @{Status='Valid';SignerCertificate=@{Thumbprint='approved'}}
        $package = @{Status='Valid';SignerCertificate=@{Thumbprint='approved'}}
        $expect = $case
        switch ($case) {
            1 { $launcher.Status='NotSigned' }
            2 { $package.SignerCertificate.Thumbprint='different' }
            3 { $product='2.7.1' }
            4 { $package.Status='NotTrusted'; $expect=2 }
        }
        $actual = & $program
        if ($null -eq $actual -or $actual -ne $expect) { throw "Unexpected result for $case ($actual)" }
    }
    'PASS: five offline signature/version decisions. Native Authenticode and MSI COM not exercised.'
} finally {
    $env:KTOOLS_SELF=$old[0]
    $env:KTOOLS_MSI=$old[1]
    $env:KTOOLS_VERSION=$old[2]
}
