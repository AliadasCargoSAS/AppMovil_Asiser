# Genera el APK de producción firmado con la llave de Aliadas Cargo.
# Uso:  .\scripts\publicar-apk.ps1 -Version 14
# La llave y su contraseña NUNCA van en el repositorio. Por defecto se buscan en C:\Users\<usuario>\AliadasCargo-firma.
# La contraseña se toma de la variable de entorno ASISER_FIRMA_CLAVE; si no está, se pide sin mostrarla.
param(
    [Parameter(Mandatory)] [int] $Version,
    [string] $Llave = "$env:USERPROFILE\AliadasCargo-firma\aliadascargo.keystore",
    [string] $SdkAndroid = "C:\Program Files (x86)\Android\android-sdk"
)

$ErrorActionPreference = "Stop"
$raiz = Split-Path $PSScriptRoot -Parent

if (-not (Test-Path $Llave)) { throw "No se encontró la llave de firma en $Llave" }

if (-not $env:ASISER_FIRMA_CLAVE) {
    $segura = Read-Host "Contraseña de la llave de firma" -AsSecureString
    $env:ASISER_FIRMA_CLAVE = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
        [Runtime.InteropServices.Marshal]::SecureStringToBSTR($segura))
}

try {
    dotnet publish "$raiz\AsiserApp\AsiserApp.csproj" -f net9.0-android -c Release `
        -p:ApplicationVersion=$Version `
        -p:AndroidSdkDirectory="$SdkAndroid" `
        -p:AndroidKeyStore=true `
        -p:AndroidSigningKeyStore="$Llave" `
        -p:AndroidSigningKeyAlias=asiserapp `
        -p:AndroidSigningStorePass=env:ASISER_FIRMA_CLAVE `
        -p:AndroidSigningKeyPass=env:ASISER_FIRMA_CLAVE
    if ($LASTEXITCODE -ne 0) { throw "La compilación falló." }

    New-Item -ItemType Directory -Force "$raiz\instaladores" | Out-Null
    Copy-Item "$raiz\AsiserApp\bin\Release\net9.0-android\publish\com.aliadascargo.asiserapp-Signed.apk" `
        "$raiz\instaladores\AliadasCargo.apk" -Force
    Write-Host "Listo: instaladores\AliadasCargo.apk (versión $Version)"
}
finally {
    Remove-Item Env:ASISER_FIRMA_CLAVE -ErrorAction SilentlyContinue
}
