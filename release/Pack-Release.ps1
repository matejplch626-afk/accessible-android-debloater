#requires -Version 5.1
param([Parameter(Mandatory)][string]$Run)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Set-StrictMode -Version Latest
$Run = (Resolve-Path -LiteralPath $Run).Path
if ((Get-Content -LiteralPath (Join-Path $Run 'verified.txt')) -notin '362','365') {throw 'Build tests missing'}
$src = Join-Path $Run 'source'
$sourceZip = 'AAD-1.5.0-source.zip'
$target = Join-Path $Run ('packages-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $target | Out-Null
& node (Join-Path $PSScriptRoot 'Guide.cjs') $src
if ($LASTEXITCODE) {throw 'Guide generation failed'}
$hashes = foreach ($lang in 'cs','en') {
    if ($lang -eq 'cs') {
        $by = 'Matěj Plch a Codex'
        $short = '1 - Začínáme.txt'
        $manual = '2 - Uživatelská příručka.html'
        $folder = 'Zdrojový kód a licence'
        $f1 = 'data/navod.txt'
    } else {
        $by = 'Matej Plch and Codex'
        $short = '1 - Getting started.txt'
        $manual = '2 - User guide.html'
        $folder = 'Source and licences'
        $f1 = 'data/help.en.txt'
    }
    $name = "AAD-$($lang.ToUpperInvariant()).zip"
    $archive = Join-Path $target $name
    $first = Join-Path $Run "start.$lang.txt"
    $content = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "start.$lang.txt"))
    [IO.File]::WriteAllText($first,(($content.TrimEnd() -replace '\r?\n',[Environment]::NewLine) + [Environment]::NewLine),[Text.UTF8Encoding]::new($true))
    $files = [ordered]@{
        'AAD.exe' = Join-Path $src "dist/$lang/AAD.exe"
        $short = $first
        $manual = Join-Path $Run "guide.$lang.html"
        "$folder/GPL-3.0.txt" = Join-Path $src 'LICENSE'
        "$folder/AGPL-3.0.txt" = Join-Path $src 'data/adl/COPYING'
        "$folder/$sourceZip" = Join-Path $Run $sourceZip
    }
    $zip = [IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
    try {
        foreach ($item in $files.GetEnumerator()) {
            $entry = $zip.CreateEntry($item.Key)
            $entry.LastWriteTime = [DateTimeOffset]::new(2026,12,22,0,0,0,[TimeSpan]::Zero)
            $output = $entry.Open()
            try { $bytes=[IO.File]::ReadAllBytes($item.Value); $output.Write($bytes,0,$bytes.Length) } finally { $output.Dispose() }
        }
    } finally { $zip.Dispose() }
    $unpack = Join-Path $target "check/$lang"
    Expand-Archive -LiteralPath $archive -DestinationPath $unpack
    $all = @(Get-ChildItem -LiteralPath $unpack -Recurse -File)
    if ($all.Count -ne $files.Count) { throw 'Unexpected files' }
    foreach ($item in $files.GetEnumerator()) {
        $outFile = Join-Path $unpack $item.Key
        if ((Get-FileHash -LiteralPath $outFile).Hash -ne (Get-FileHash -LiteralPath $item.Value).Hash) { throw "File mismatch $outFile" }
    }
    $bin = Join-Path $unpack 'AAD.exe'
    $meta = [Diagnostics.FileVersionInfo]::GetVersionInfo($bin)
    if ($meta.CompanyName -cne $by -or $meta.FileVersion -ne '1.5.0.0') { throw 'Executable metadata mismatch' }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($bin))
    $resources = @{'help'=$f1; 'names'="lang/$lang/names.txt";'uad'='data/uad_lists.json'; 'rules'='data/rules.txt'; 'license'='LICENSE'; 'agpl'='data/adl/COPYING';'google.hash'='data/google.hash';'terms'='data/sdk-license.txt'}
    foreach ($db in 'aosp','carrier','google','misc','oem') { $resources["adl.$db"]="data/adl/$db.json" }
    foreach ($data in $resources.GetEnumerator()) {
        $stream = $assembly.GetManifestResourceStream($data.Key)
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath (Join-Path $src $data.Value)).Hash) {throw "Resource mismatch $lang $($data.Key)"}
        } finally {$stream.Dispose()}
    }
    $html = [IO.File]::ReadAllText((Join-Path $unpack $manual))
    $txt = [IO.File]::ReadAllText((Join-Path $unpack $short))
    foreach ($document in $txt,$html,[IO.File]::ReadAllText((Join-Path $src $f1))) {
        if (!$document.Contains($by) -or $document -match 'C:\\Users\\|\uFFFD|[\w.-]+@[\w.-]+\.[a-z]+') {throw "Author or text issue $lang"}
    }
    if (!$txt.Contains($manual) -or !$txt.Contains($folder)) {throw 'Broken quick start reference'}
    [xml]$dom = $html.Replace('<!DOCTYPE html>','')
    if ($dom.DocumentElement.GetAttribute('lang') -cne $lang -or $dom.SelectNodes('//h1').Count -ne 1 -or $dom.SelectNodes('//main/section/h2').Count -ne 16 -or $dom.SelectNodes('//dt').Count -ne 25) { throw "Guide structure $lang" }
    if ($dom.SelectNodes('//script|//*[@src]|//link').Count) { throw "External dependency $lang" }
    foreach ($link in $dom.SelectNodes('//a')) {
        $href = $link.GetAttribute('href')
        if ($href.StartsWith('https://')) {continue}
        if (!$href.StartsWith('#') -or $dom.SelectNodes("//*[@id='$($href.Substring(1))']").Count -ne 1) {throw "Invalid link $href"}
    }
    Write-Host "Verified $lang - $by - $($all.Count) files - $($resources.Count) resources - $($dom.SelectNodes('//a').Count) links"
    "$((Get-FileHash -LiteralPath $archive).Hash)  $name"
}
$assets = @(Get-ChildItem -LiteralPath $target -File -Filter '*.zip' | Select-Object -ExpandProperty Name)
if ($assets.Count -ne 2 -or 'AAD-CS.zip' -cnotin $assets -or 'AAD-EN.zip' -cnotin $assets) {throw 'Both stable asset names are required'}
$baseUrl = 'https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/'
foreach ($lang in 'CS','EN') {
    $expectedLink = $baseUrl + 'AAD-' + $lang + '.zip'
    foreach ($readme in 'README.md','README.en.md') {
        if (![IO.File]::ReadAllText((Join-Path $src $readme)).Contains($expectedLink)) {throw "Stable link missing in $readme"}
    }
}
$hashes | Set-Content -LiteralPath (Join-Path $target 'SHA256SUMS.txt') -Encoding ascii
$hashes
Write-Output $target
