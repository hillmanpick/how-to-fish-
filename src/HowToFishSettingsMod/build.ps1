param(
    [string]$GameDirectory
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($GameDirectory)) {
    $candidateDirectories = @()
    if (-not [string]::IsNullOrWhiteSpace($env:HOW_TO_FISH_DIR)) {
        $candidateDirectories += $env:HOW_TO_FISH_DIR
    }
    $candidateDirectories += (Join-Path ${env:ProgramFiles(x86)} "Steam\steamapps\common\How to Fish\How to Fish")
    $candidateDirectories += (Join-Path $env:ProgramFiles "Steam\steamapps\common\How to Fish\How to Fish")
    $GameDirectory = $candidateDirectories | Where-Object {
        Test-Path -LiteralPath (Join-Path $_ "How to Fish.exe")
    } | Select-Object -First 1
}

if ([string]::IsNullOrWhiteSpace($GameDirectory)) {
    throw "Game directory was not found. Pass -GameDirectory with the folder containing How to Fish.exe."
}

$compilerPath = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$managedDirectory = Join-Path $GameDirectory "How to Fish_Data\Managed"
$bepInExCoreDirectory = Join-Path $GameDirectory "BepInEx\core"
$sourcePaths = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter "*.cs" -File | ForEach-Object { $_.FullName })
$outputDirectory = Join-Path $PSScriptRoot "bin"
$outputPath = Join-Path $outputDirectory "HowToFishSettingsMod.dll"

$requiredPaths = @(
    $compilerPath,
    (Join-Path $bepInExCoreDirectory "BepInEx.Core.dll"),
    (Join-Path $bepInExCoreDirectory "BepInEx.Unity.Mono.dll"),
    (Join-Path $bepInExCoreDirectory "0Harmony.dll"),
    (Join-Path $managedDirectory "Assembly-CSharp.dll"),
    (Join-Path $managedDirectory "FishNet.Runtime.dll"),
    (Join-Path $managedDirectory "UnityEngine.CoreModule.dll"),
    (Join-Path $managedDirectory "UnityEngine.PhysicsModule.dll"),
    (Join-Path $managedDirectory "UnityEngine.InputLegacyModule.dll"),
    (Join-Path $managedDirectory "Unity.InputSystem.dll"),
    (Join-Path $managedDirectory "UnityEngine.IMGUIModule.dll"),
    (Join-Path $managedDirectory "UnityEngine.TextRenderingModule.dll"),
    (Join-Path $managedDirectory "netstandard.dll")
)

foreach ($requiredPath in $requiredPaths) {
    if (-not (Test-Path -LiteralPath $requiredPath)) {
        throw "Required file not found: $requiredPath"
    }
}

New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null

$compilerArguments = @(
    "/nologo",
    "/target:library",
    "/optimize+",
    "/debug:pdbonly",
    "/out:$outputPath",
    "/reference:$(Join-Path $bepInExCoreDirectory 'BepInEx.Core.dll')",
    "/reference:$(Join-Path $bepInExCoreDirectory 'BepInEx.Unity.Mono.dll')",
    "/reference:$(Join-Path $bepInExCoreDirectory '0Harmony.dll')",
    "/reference:$(Join-Path $managedDirectory 'Assembly-CSharp.dll')",
    "/reference:$(Join-Path $managedDirectory 'FishNet.Runtime.dll')",
    "/reference:$(Join-Path $managedDirectory 'UnityEngine.CoreModule.dll')",
    "/reference:$(Join-Path $managedDirectory 'UnityEngine.PhysicsModule.dll')",
    "/reference:$(Join-Path $managedDirectory 'UnityEngine.InputLegacyModule.dll')",
    "/reference:$(Join-Path $managedDirectory 'Unity.InputSystem.dll')",
    "/reference:$(Join-Path $managedDirectory 'UnityEngine.IMGUIModule.dll')",
    "/reference:$(Join-Path $managedDirectory 'UnityEngine.TextRenderingModule.dll')",
    "/reference:$(Join-Path $managedDirectory 'netstandard.dll')",
    $sourcePaths
)

& $compilerPath @compilerArguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outputPath" -ForegroundColor Green
