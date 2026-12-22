#requires -Version 5.1
param([Parameter(Mandatory)][string]$Packages,[switch]$Online)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$folder=(Resolve-Path -LiteralPath $Packages).Path
$sums=Get-Content -LiteralPath (Join-Path $folder 'SHA256SUMS.txt') -Encoding ASCII
if (@($sums).Count -ne 2) {throw 'Expected exactly two language packages'}
$base='https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/'
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($lang in 'CS','EN'){
    $name="AAD-$lang.zip"
    $zipPath=Join-Path $folder $name
    if ((Get-Item -LiteralPath $zipPath).Name -cne $name) {throw "Incorrect case for $name"}
    $hash=(Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
    if (@($sums | Where-Object {$_ -ceq "$hash  $name"}).Count -ne 1) {throw "Hash mismatch $name"}
    $zip=[IO.Compression.ZipFile]::OpenRead($zipPath)
    try{
        $guide=if($lang -eq 'CS'){'1 - Začínáme.txt'}else{'1 - Getting started.txt'}
        if(!$zip.GetEntry('AAD.exe') -or !$zip.GetEntry($guide)) {throw "Missing or wrong language $name"}
    }finally{$zip.Dispose()}
    $url=$base+$name
    if($Online){
        $request=[Net.HttpWebRequest]::Create($url)
        $request.UserAgent='AAD-release-link-check'
        $request.Timeout=30000
        $request.ReadWriteTimeout=30000
        $request.MaximumAutomaticRedirections=5
        $response=$request.GetResponse()
        try {
            if ($response.ResponseUri.Scheme -ne 'https' -or [int]$response.StatusCode -ne 200) {throw "Unexpected response for $url"}
            $stream=$response.GetResponseStream()
            try { $actual=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash } finally { $stream.Dispose() }
            if ($actual -cne $hash) {throw "Published bytes differ from $name"}
        } finally { $response.Dispose() }
    }
    [pscustomobject]@{Language=$lang;Download=$url;SHA256=$hash;OnlineVerified=[bool]$Online}
}
