param([string]$ISCC="ISCC.exe",[string]$dotnet="dotnet.exe",[switch]$PackageOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
if(!$PackageOnly){
    & $dotnet publish dmm/DivaModManager -c Release -r win-x64 --self-contained true -o dist
    if($LASTEXITCODE){throw 'publish failed'}
}
$b=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes((Resolve-Path dist/DivaModManager.dll)))
if($b.Contains('GuardTests') -or !$b.Contains('GuardDialog')){throw 'Unexpected application build'}
$packages=if(Test-Path .nuget/packages){'.nuget/packages'}elseif($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{Join-Path $env:USERPROFILE '.nuget\packages'}
$version=(Get-Content dist/DivaModManager.runtimeconfig.json -Raw|ConvertFrom-Json).runtimeOptions.includedFrameworks[0].version
Copy-Item "$packages/microsoft.netcore.app.runtime.win-x64/$version/LICENSE.TXT" dist/Licenses/dotnet.txt
Copy-Item "$packages/microsoft.netcore.app.runtime.win-x64/$version/THIRD-PARTY-NOTICES.TXT" dist/Licenses/dotnet-notices.txt
Copy-Item "$packages/microsoft.windowsdesktop.app.runtime.win-x64/$version/LICENSE" dist/Licenses/windowsdesktop.txt
Copy-Item notices dist/Licenses -Recurse -Force
Copy-Item THIRD_PARTY.md dist/Licenses -Force
tar.exe -acf SafeDivaModManager-source.zip --exclude="dmm/.git" --exclude="dmm/DivaModManager/obj" --exclude="dmm/DivaModManager/bin" --exclude="dmm/DivaModManager/Assets/MoDefenser.ico" dmm SafeDivaModManager.iss ChineseTraditional.isl Build.ps1 Sign.ps1 BUILD.md Readme-TW.txt README.md LICENSE THIRD_PARTY.md notices make_assets.py
if($LASTEXITCODE){throw 'source archive failed'}
if($env:SDMM_SIGNING_CERT){
    & .\Sign.ps1 -File (Resolve-Path dist\DivaModManager.dll)
    & .\Sign.ps1 -File (Resolve-Path dist\DivaModManager.exe)
    $shell=(Get-Process -Id $PID).Path
    $tool='/Slocalsign=$q'+$shell+'$q -NoProfile -NonInteractive -File $q'+(Join-Path $PSScriptRoot 'Sign.ps1')+'$q -File $f'
    & $ISCC /Q /DLocalSign $tool SafeDivaModManager.iss
} else {
    & $ISCC /Q SafeDivaModManager.iss
}
if($LASTEXITCODE){throw 'package failed'}

