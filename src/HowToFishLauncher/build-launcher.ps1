$ErrorActionPreference = "Stop"

$compilerPath = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sourcePath = Join-Path $PSScriptRoot "Launcher.cs"
$payloadPath = Join-Path $PSScriptRoot "payload.zip"
$outputDirectory = Join-Path $PSScriptRoot "bin"
$outputPath = Join-Path $outputDirectory "HowToFishModLauncher_2.2.3.exe"

foreach ($requiredPath in @($compilerPath, $sourcePath, $payloadPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath)) {
        throw "Required file not found: $requiredPath"
    }
}

New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$arguments = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/debug:pdbonly",
    "/out:$outputPath",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.IO.Compression.dll",
    "/reference:System.IO.Compression.FileSystem.dll",
    "/resource:$payloadPath,HowToFishPayload",
    $sourcePath
)

& $compilerPath @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outputPath" -ForegroundColor Green
