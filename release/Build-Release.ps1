#requires -Version 5.1
param([string]$ToolsZip)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$run = Join-Path $root ('build\distribution-' + [guid]::NewGuid().ToString('N'))
$source = Join-Path $run 'AAD-1.5.0-source.zip'
$clean = Join-Path $run 'source'
New-Item -ItemType Directory -Path $run | Out-Null
Write-Output "Staging $run"
$manifest = @(
    'LICENSE','build.ps1','README.md','README.en.md'
    'data/app.manifest','data/google.hash','data/help.en.txt','data/navod.txt'
    'data/rules.txt','data/sdk-license.txt','data/uad_lists.json'
    'data/adl/aosp.json','data/adl/carrier.json','data/adl/COPYING'
    'data/adl/google.json','data/adl/misc.json','data/adl/oem.json'
    'lang/cs/names.txt','lang/cs/Ui.cs','lang/en/names.txt','lang/en/Ui.cs'
)
foreach ($dir in 'src','tests') {
    foreach ($file in (Get-ChildItem -LiteralPath (Join-Path $root $dir) -Filter '*.cs' -File | Sort-Object Name)) {
        $manifest += "$dir/$($file.Name)"
    }
}
$zip = [IO.Compression.ZipFile]::Open($source,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in $manifest) {
        $e = $zip.CreateEntry($name)
        $e.LastWriteTime = [DateTimeOffset]::new(2026,12,22,0,0,0,[TimeSpan]::Zero)
        $out = $e.Open()
        try { $bytes=[IO.File]::ReadAllBytes((Join-Path $root $name)); $out.Write($bytes,0,$bytes.Length) } finally { $out.Dispose() }
    }
} finally { $zip.Dispose() }
[IO.Compression.ZipFile]::ExtractToDirectory($source,$clean)
foreach ($name in $manifest) {
    if ((Get-FileHash -LiteralPath (Join-Path $root $name)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $clean $name)).Hash) { throw "Source mismatch $name" }
}
$log = Join-Path $run 'tests.log'
$expected = if ($ToolsZip) { 365 } else { 362 }
Push-Location -LiteralPath $root
try {
    & (Join-Path $clean 'build.ps1') -Test -ToolsZip $ToolsZip *> $log
} finally { Pop-Location }
$results = Get-Content -LiteralPath $log
$results | Where-Object { $_ -match '^TOTAL|^Union |^OK product|restored the other edition' }
if (@($results | Where-Object { $_ -eq "TOTAL $expected PASS" }).Count -ne 2) { throw 'Incomplete release tests' }
foreach ($lang in 'cs','en') {
    $bin = Join-Path $clean "dist\$lang\AAD.exe"
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($bin)
    $info | Select-Object FileVersion,CompanyName,ProductName
    if ($info.FileVersion -ne '1.5.0.0' -or $info.CompanyName -cne (@{cs='Matěj Plch a Codex';en='Matej Plch and Codex'}[$lang])) { throw "Invalid release $lang" }
}
Set-Content -LiteralPath (Join-Path $run 'verified.txt') -Value $expected
Write-Output "Verified $run"
