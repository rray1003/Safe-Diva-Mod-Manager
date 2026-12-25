param([string]$ISCC="ISCC.exe",[string]$dotnet="dotnet.exe",[switch]$PackageOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$model=Join-Path $PSScriptRoot '..\Qwen3-1.7B-Q8_0.gguf'
if((Get-FileHash -LiteralPath $model).Hash -ne '061B54DAADE076B5D3362DAC252678D17DA8C68F07560BE70818CACE6590CB1A'){throw 'Model integrity failure'}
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
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = $PSScriptRoot.TrimEnd('\') + '\'
$zip = Join-Path $root 'SafeDivaModManager-source.zip'
if(Test-Path -LiteralPath $zip){Remove-Item -LiteralPath $zip}
$archive = [IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
try {
    $inputs = 'dmm','notices','SafeDivaModManager.iss','ChineseTraditional.isl','Build.ps1','Sign.ps1','BUILD.md','Readme-TW.txt','Readme-EN.txt','Readme-JP.txt','README.md','LICENSE','THIRD_PARTY.md','make_assets.py','.gitignore'
    foreach($inputPath in $inputs){
        foreach($file in Get-ChildItem -LiteralPath $inputPath -File -Recurse -Force){
            $entry = $file.FullName.Substring($root.Length).Replace('\','/')
            if($entry -match '(^|/)(\.git|\.vs|obj|bin)/|\.(pfx|pem|key|cer|p12|user)$'){continue}
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$entry)
        }
    }
} finally { $archive.Dispose() }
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


if($env:SDMM_SIGNING_CERT){
    $setup=(Resolve-Path ..\..\outputs\v1.7.0\Safe-Diva-Mod-Manager-Setup.exe).Path
    $hash=(Get-FileHash $setup).Hash
    $cert=Get-Item -LiteralPath "Cert:\CurrentUser\My\$env:SDMM_SIGNING_CERT"
    $rsa=[System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
    try{
        $payload=[Text.Encoding]::ASCII.GetBytes("SDMM|1.7.0|$hash")
        $sig=$rsa.SignData($payload,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
        [IO.File]::WriteAllBytes("$setup.sig",$sig)
    } finally {$rsa.Dispose()}
}
