param(
    [string]$GameDir = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot

try {
    Write-Host "==> Running unit tests..."
    dotnet test "tests/EasyRecipe.Tests/EasyRecipe.Tests.csproj" -v normal
    if ($LASTEXITCODE -ne 0) {
        throw "Unit tests failed with exit code $LASTEXITCODE."
    }

    Write-Host "==> Building EasyRecipe ($Configuration)..."
    $buildArgs = @("build", "EasyRecipe.csproj", "-c", $Configuration)
    if (-not [string]::IsNullOrWhiteSpace($GameDir)) {
        $buildArgs += "-p:GameDir=$GameDir"
    }

    & dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE."
    }

    $manifestPath = Join-Path $repoRoot "manifest.json"
    $manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
    $modId = $manifest.id
    $version = $manifest.version

    $dllPath = Join-Path $repoRoot "bin\$Configuration\net6.0\$modId.dll"
    if (-not (Test-Path -LiteralPath $dllPath)) {
        throw "Expected mod assembly not found at $dllPath"
    }

    $distDir = Join-Path $repoRoot "dist"
    $stageDir = Join-Path $distDir "_stage"
    $modsDir = Join-Path $stageDir "Mods"
    $modMetaDir = Join-Path $modsDir $modId

    if (Test-Path -LiteralPath $stageDir) {
        Remove-Item -LiteralPath $stageDir -Recurse -Force
    }

    New-Item -ItemType Directory -Path $modMetaDir -Force | Out-Null
    Copy-Item -LiteralPath $dllPath -Destination (Join-Path $modsDir "$modId.dll") -Force
    Copy-Item -LiteralPath $manifestPath -Destination (Join-Path $modMetaDir "manifest.json") -Force

    $zipPath = Join-Path $distDir "$modId-v$version.zip"
    if (Test-Path -LiteralPath $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    $archive = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = Get-ChildItem -LiteralPath $stageDir -Recurse -File
        foreach ($file in $files) {
            $rel = $file.FullName.Substring($stageDir.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $rel, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }

    Remove-Item -LiteralPath $stageDir -Recurse -Force

    Write-Host "==> Created release archive: $zipPath"
    $verifyArchive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        Write-Host "==> Archive entries:"
        foreach ($entry in $verifyArchive.Entries) {
            Write-Host "    $($entry.FullName) ($($entry.Length) bytes)"
        }
    }
    finally {
        $verifyArchive.Dispose()
    }
}
finally {
    Pop-Location
}
