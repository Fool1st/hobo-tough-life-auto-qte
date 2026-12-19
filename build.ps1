[CmdletBinding()]
param(
    [string]$GameDir = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

function Find-GameDirectory {
    $libraries = [System.Collections.Generic.List[string]]::new()

    $steamPath = $null
    try {
        $steamPath = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction Stop).SteamPath
    } catch {
        # Steam may not be installed in HKCU; try the common locations below.
    }

    $candidates = @($steamPath, "E:\steam", "${env:ProgramFiles(x86)}\Steam", "$env:ProgramFiles\Steam") |
        Where-Object { $_ -and (Test-Path $_) } |
        Select-Object -Unique

    foreach ($candidate in $candidates) {
        if (Test-Path (Join-Path $candidate "steamapps\common\Hobo Tough Life")) {
            $libraries.Add($candidate)
        }
        $vdf = Join-Path $candidate "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            $text = Get-Content -LiteralPath $vdf -Raw -Encoding UTF8
            foreach ($m in [regex]::Matches($text, '"path"\s+"([^"]+)"')) {
                $p = $m.Groups[1].Value.Replace("\\", "\")
                if ($p -and (Test-Path $p)) { $libraries.Add($p) }
            }
        }
    }

    foreach ($library in $libraries | Select-Object -Unique) {
        $p = Join-Path $library "steamapps\common\Hobo Tough Life"
        if (Test-Path (Join-Path $p "HoboRPG.exe")) { return $p }
    }
    return $null
}

if (-not $GameDir) {
    $GameDir = Find-GameDirectory
    if (-not $GameDir) {
        throw "Could not locate 'Hobo Tough Life'. Pass -GameDir 'C:\path\to\Hobo Tough Life'."
    }
}

if (-not (Test-Path (Join-Path $GameDir "HoboRPG.exe"))) {
    throw "HoboRPG.exe was not found in '$GameDir'."
}

$bepInExDir = Join-Path $GameDir "BepInEx"
if (-not (Test-Path (Join-Path $bepInExDir "interop\Assembly-CSharp.dll"))) {
    throw @"
BepInEx interop assemblies were not found under '$bepInExDir'.
Install BepInEx 6 for Unity IL2CPP, start the game once so BepInEx generates
the interop assemblies, then run this script again.
"@
}

$project = Join-Path $PSScriptRoot "src\HoboAutoQTE\HoboAutoQTE.csproj"
Write-Host "Game:    $GameDir"
Write-Host "BepInEx: $bepInExDir"
Write-Host "Building $Configuration..."

& dotnet build $project -c $Configuration "-p:BepInExDir=$bepInExDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dll = Join-Path $PSScriptRoot "src\HoboAutoQTE\bin\$Configuration\HoboAutoQTE.dll"
if (Test-Path $dll) {
    Write-Host ""
    Write-Host "Built: $dll"
    Write-Host "Copy it to: $(Join-Path $bepInExDir 'plugins')"
}
