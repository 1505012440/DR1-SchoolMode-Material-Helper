param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "dist")
)

$ErrorActionPreference = "Stop"
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $compiler)) {
    throw "Could not find the .NET Framework 4.x C# compiler at: $compiler"
}

$source = Join-Path $PSScriptRoot "src\DR1MaterialHelper.cs"
$output = Join-Path $OutputDirectory "DR1_Material_Helper.exe"
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    "/out:$output" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    $source

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built: $output"
