param([switch]$Test,[string]$ToolsZip)
$ErrorActionPreference='Stop'
if($ToolsZip){
    $ToolsZip=(Resolve-Path -LiteralPath $ToolsZip).Path
    $Test=$true
}
Set-Location -LiteralPath $PSScriptRoot
$cs=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $cs)){$cs=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
foreach($dir in 'build','dist'){if(!(Test-Path -LiteralPath $dir)){New-Item -ItemType Directory -Path $dir | Out-Null}}
$common=@('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Management.dll','/r:Microsoft.CSharp.dll','/r:System.Security.dll','/resource:data\uad_lists.json,uad','/resource:data\rules.txt,rules','/resource:data\google.hash,google.hash','/resource:data\sdk-license.txt,terms','/resource:LICENSE,license','/win32manifest:data\app.manifest')
foreach($entry in 'aosp','carrier','google','misc','oem'){$common+="/resource:data\adl\$entry.json,adl.$entry"}
$common+='/resource:data\adl\COPYING,agpl'
$editions = @{cs='data\navod.txt'; en='data\help.en.txt'}
foreach($lang in 'cs','en'){
    $out="build\$lang"
    if(!(Test-Path -LiteralPath $out)){New-Item -ItemType Directory -Path $out | Out-Null}
    $opts=$common+@("/resource:$($editions[$lang]),help","/resource:lang\$lang\names.txt,names",'/warnaserror+')
    if($Test){
        & $cs @opts /target:exe /main:Aad.Tests "/out:$out\Test.exe" "lang\$lang\Ui.cs" src\*.cs tests\*.cs
        if($LASTEXITCODE){throw "Test compilation failed ($lang)"}
        & $cs @opts /target:winexe /main:Aad.UiSample "/out:$out\Demo.exe" "lang\$lang\Ui.cs" src\*.cs tests\*.cs
        if($LASTEXITCODE){throw "Demo compilation failed ($lang)"}
        $testExe=Join-Path $out 'Test.exe'
        $log=if($ToolsZip){& $testExe $ToolsZip}else{& $testExe}
        $result=$LASTEXITCODE
        $log | Set-Content -LiteralPath "$out\tests.txt" -Encoding UTF8
        Write-Output "AAD $lang"
        $log
        if($result -or $log[-1] -notmatch '^TOTAL [0-9]+ PASS$'){throw "Tests failed ($lang)"}
    }
    & $cs @opts /target:winexe "/out:$out\AAD.exe" "lang\$lang\Ui.cs" src\*.cs
    if($LASTEXITCODE){throw "Compilation failed ($lang)"}
}
if($Test){
    if(Compare-Object (Get-Content build\cs\catalogue.txt) (Get-Content build\en\catalogue.txt)){
        throw 'Package eligibility differs between editions'
    }
    if(Compare-Object (Get-Content build\cs\update-catalogue.txt) (Get-Content build\en\update-catalogue.txt)){
        throw 'Updated recommendations differ between editions'
    }
    foreach($writer in 'cs','en'){
        $reader=if($writer -eq 'cs'){'en'}else{'cs'}
        $id=[Guid]::NewGuid().ToString('N')
        & ".\build\$writer\Test.exe" --write-demo $id
        if($LASTEXITCODE){throw "Cross-language write failed ($writer)"}
        & ".\build\$reader\Test.exe" --restore-demo $id
        if($LASTEXITCODE){throw "Cross-language recovery failed ($reader)"}
    }
}
foreach($lang in 'cs','en'){
    if(!(Test-Path -LiteralPath "dist\$lang")){New-Item -ItemType Directory -Path "dist\$lang" | Out-Null}
    Copy-Item -LiteralPath "build\$lang\AAD.exe" -Destination "dist\$lang\AAD.exe" -Force
    Get-FileHash -LiteralPath "dist\$lang\AAD.exe" | Format-List
}
