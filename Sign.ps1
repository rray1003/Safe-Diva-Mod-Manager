param([Parameter(Mandatory=$true)][string]$File)
$ErrorActionPreference='Stop'
$id=$env:SDMM_SIGNING_CERT
if ($id -notmatch '^[0-9a-fA-F]{40}$'){throw 'Set SDMM_SIGNING_CERT to your own code signing certificate thumbprint.'}
$cert=Get-Item -LiteralPath "Cert:\CurrentUser\My\$id"
if(!$cert.HasPrivateKey -or $cert.NotAfter -lt (Get-Date)){throw 'No usable signing key'}
$signature=Set-AuthenticodeSignature -LiteralPath $File -Certificate $cert -HashAlgorithm SHA256 -IncludeChain Signer
$check=Get-AuthenticodeSignature -LiteralPath $File
if($check.SignerCertificate.Thumbprint -ne $id -or $check.Status -in 'NotSigned','HashMismatch'){throw "Signing failed for $File"}
Write-Output ("Signed "+[IO.Path]::GetFileName($File)+" "+$check.Status)

