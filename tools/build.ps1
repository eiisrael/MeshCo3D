#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$OutputDirectory = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-PeMachine {
    param([Parameter(Mandatory = $true)][string]$Path)

    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 64 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A) {
        throw "Arquivo PE invalido: $Path"
    }

    $peOffset = [BitConverter]::ToInt32($bytes, 0x3C)
    if ($peOffset -lt 0 -or ($peOffset + 6) -gt $bytes.Length) {
        throw "Cabecalho PE invalido: $Path"
    }

    return [BitConverter]::ToUInt16($bytes, $peOffset + 4)
}

$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $projectRoot 'src\desktop'
$webRoot = Join-Path $projectRoot 'src\web'
$dependencyRoot = Join-Path $projectRoot 'dependencies'
$distribution = if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    Join-Path $projectRoot 'dist'
}
else {
    [System.IO.Path]::GetFullPath($OutputDirectory)
}

$compiler = Join-Path $env:USERPROFILE 'Documents\REA-3DBrowser-analysis\tools\Roslyn\package\tasks\net472\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Roslyn 5.12.0 csc.exe nao encontrado. Consulte docs\BUILD-STATUS.md para instalar o pacote oficial Microsoft.Net.Compilers.Toolset.'
}

$frameworkReferenceDirectory = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (-not (Test-Path -LiteralPath (Join-Path $frameworkReferenceDirectory 'mscorlib.dll'))) {
    throw '.NET Framework 4.8 Reference Assemblies nao encontrados.'
}

foreach ($required in @(
    (Join-Path $dependencyRoot 'Microsoft.Web.WebView2.Core.dll'),
    (Join-Path $dependencyRoot 'Microsoft.Web.WebView2.WinForms.dll'),
    (Join-Path $dependencyRoot 'WebView2Loader.dll'),
    (Join-Path $sourceRoot 'app.ico'),
    (Join-Path $webRoot 'home.html'),
    (Join-Path $projectRoot 'docs\LEIA-ME-VALIDACAO.txt')
)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "Dependencia obrigatoria ausente: $required"
    }
}

$loaderPath = Join-Path $dependencyRoot 'WebView2Loader.dll'
if ((Get-PeMachine -Path $loaderPath) -ne 0x014C) {
    throw 'WebView2Loader.dll incompatível: esta compilação x86 exige a DLL nativa win-x86.'
}

New-Item -ItemType Directory -Path $distribution -Force | Out-Null
$executable = Join-Path $distribution 'MeshCo3D.exe'
$icon = Join-Path $sourceRoot 'app.ico'
$responseFile = Join-Path $env:TEMP 'meshco3d-roslyn-build.rsp'

$lines = @(
    '/nostdlib+',
    '/unsafe',
    '/target:winexe',
    '/platform:x86',
    '/langversion:latest',
    '/optimize+',
    '/debug-',
    '/deterministic+',
    ('/out:"' + $executable + '"'),
    ('/win32icon:"' + $icon + '"')
)

$references = @(
    (Join-Path $dependencyRoot 'Microsoft.Web.WebView2.Core.dll'),
    (Join-Path $dependencyRoot 'Microsoft.Web.WebView2.WinForms.dll')
)
foreach ($assembly in Get-ChildItem -LiteralPath $frameworkReferenceDirectory -Filter '*.dll') {
    if ($assembly.Name -notin @('System.EnterpriseServices.Wrapper.dll', 'System.EnterpriseServices.Thunk.dll')) {
        $references += $assembly.FullName
    }
}
foreach ($reference in $references) {
    $lines += ('/reference:"' + $reference + '"')
}

$sources = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })
if ($sources.Count -ne 33) {
    throw "Contagem inesperada de fontes C#: $($sources.Count). Revise o projeto antes de compilar."
}
foreach ($source in $sources) {
    $lines += ('"' + $source + '"')
}

[System.IO.File]::WriteAllLines($responseFile, $lines, [System.Text.UTF8Encoding]::new($false))
Write-Host "Compilando $($sources.Count) fontes C# com Roslyn..."
& $compiler ('@' + $responseFile)
if ($LASTEXITCODE -ne 0) {
    throw "Roslyn encerrou com codigo $LASTEXITCODE."
}
if (-not (Test-Path -LiteralPath $executable)) {
    throw 'A compilacao terminou sem gerar o executavel esperado.'
}
if ((Get-PeMachine -Path $executable) -ne 0x014C) {
    throw 'O executavel gerado nao e x86, apesar da configuracao esperada.'
}

foreach ($folder in @('assets', 'native', 'src')) {
    $from = Join-Path $webRoot $folder
    $to = Join-Path $distribution $folder
    if (Test-Path -LiteralPath $to) {
        Remove-Item -LiteralPath $to -Recurse -Force
    }
    Copy-Item -LiteralPath $from -Destination $to -Recurse -Force
}
Copy-Item -LiteralPath (Join-Path $webRoot 'home.html') -Destination $distribution -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'docs\LEIA-ME-VALIDACAO.txt') -Destination $distribution -Force
foreach ($name in @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll')) {
    Copy-Item -LiteralPath (Join-Path $dependencyRoot $name) -Destination $distribution -Force
}

$manifest = Get-ChildItem -LiteralPath $distribution -Recurse -File |
    Where-Object { $_.Name -ne 'manifest-sha256.csv' } |
    ForEach-Object {
        [pscustomobject]@{
            RelativePath = $_.FullName.Substring($distribution.Length + 1)
            Bytes = $_.Length
            SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        }
    }
$manifest | Export-Csv -LiteralPath (Join-Path $distribution 'manifest-sha256.csv') -NoTypeInformation -Encoding UTF8

Write-Host 'Build concluido. O aplicativo NAO foi iniciado.'
Get-Item -LiteralPath $executable | Select-Object FullName, Length
Get-FileHash -LiteralPath $executable -Algorithm SHA256
