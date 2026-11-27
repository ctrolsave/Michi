# Compila y firma Michi con el csc de .NET Framework 4 (viene con Windows).
# La firma usa el certificado de Ctrl + Save Design Studio guardado en esta PC (su clave privada no se puede exportar).
# Copyright (c) 2026 Ctrl + Save Design Studio. Todos los derechos reservados.
$ErrorActionPreference = 'Stop'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$huella = '56BDEEC1FB847B3C2A684D7D0E3F7FB26E620A6C'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null

$cert = Get-Item "Cert:\CurrentUser\My\$huella" -ErrorAction SilentlyContinue
if (-not $cert -or -not $cert.HasPrivateKey) { throw 'No está el certificado de firma de Ctrl + Save Design Studio en esta PC.' }

function Firmar($archivo) {
    # El sello de tiempo hace que la firma siga valiendo después de que venza el certificado.
    # Al servidor solo se le manda el hash del archivo.
    $f = Set-AuthenticodeSignature -FilePath $archivo -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
    if (-not $f.SignerCertificate -or $f.SignerCertificate.Thumbprint -ne $huella) { throw "No se pudo firmar $archivo" }
}

$comun = @('/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+',
           '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')
$fuentes = @('Michi.cs', 'Integridad.cs')

# El ícono lo dibuja el mismo programa, con el mismo gato.
if (-not (Test-Path icono.ico)) {
    $tmp = Join-Path $env:TEMP 'michi-icono.exe'
    & $csc @comun "/out:$tmp" @fuentes
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación' }
    & $tmp --icono (Join-Path $PSScriptRoot 'icono.ico') | Out-Null
    Remove-Item $tmp
    if (-not (Test-Path icono.ico)) { throw 'No se pudo generar el ícono' }
}

& $csc @comun /win32icon:icono.ico /out:dist\Michi.exe @fuentes
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de Michi.exe' }
Firmar dist\Michi.exe

& $csc @comun /win32icon:icono.ico /out:dist\Michi-Setup.exe `
  "/resource:dist\Michi.exe,Michi.exe" "/resource:LICENSE,LICENSE" Instalador.cs Integridad.cs
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del instalador' }
Firmar dist\Michi-Setup.exe

$sumas = Get-ChildItem dist\*.exe | ForEach-Object { '{0}  {1}' -f (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLower(), $_.Name }
Set-Content dist\SHA256SUMS.txt $sumas -Encoding ascii

Get-ChildItem dist\*.exe | ForEach-Object {
    $s = Get-AuthenticodeSignature $_.FullName
    '{0}  {1:N0} KB  firmado por: {2}' -f $_.Name, ($_.Length / 1KB), $s.SignerCertificate.GetNameInfo('SimpleName', $false)
}
