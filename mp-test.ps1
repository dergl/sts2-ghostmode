# Opens two or three game windows (a host and its clients) on this PC to test multiplayer alone.
#
# It builds GhostMode from this folder first and removes that copy from the game's mods folder afterwards,
# so it doesn't stay next to the Steam Workshop version.
#
# All run without Steam, so they use throwaway save folders (%APPDATA%\SlayTheSpire2\default\1, \1000, \1001)
# and your real saves aren't touched. Without Steam the game can't load Workshop mods, so the others are
# copied into the game's mods folder for the test and removed afterwards.
#
#   .\mp-test.ps1            GhostMode only
#   .\mp-test.ps1 -Players 3 Three windows instead of two
#   .\mp-test.ps1 -AllMods   GhostMode + every Workshop mod you have enabled
#   .\mp-test.ps1 -CoopTrade GhostMode + CoopTrade, built from the folder next to this one
#   .\mp-test.ps1 -SelfTest  Three windows play by themselves. Don't touch them.
#                            Screenshots and logs end up in .godot\selftest.
#
# Uses the game's undocumented developer switches, so a game update may break it.
param([switch]$AllMods, [switch]$SelfTest, [switch]$CoopTrade, [ValidateSet(2, 3)][int]$Players = 2)
if ($SelfTest) { $Players = 3 }

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) { throw "Close the game first." }
# Terminals opened before .NET was installed don't have it on the PATH yet
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { $env:PATH += ";$env:ProgramFiles\dotnet" }

$modsDir = [IO.Path]::GetFullPath((dotnet msbuild GhostMode.csproj -getProperty:ModsPath))
$gameDir = Split-Path $modsDir.TrimEnd('\')
$workshop = [IO.Path]::GetFullPath("$gameDir\..\..\workshop\content\2868840")
$userDir = "$env:APPDATA\SlayTheSpire2"
$tempMods = Join-Path $modsDir "_mptest"
$localMod = Join-Path $modsDir "GhostMode"
$localTrade = Join-Path $modsDir "CoopTrade"
$testOut = Join-Path $PSScriptRoot ".godot\selftest"

$steamAccount = Get-ChildItem "$userDir\steam" -Directory |
    Sort-Object { (Get-Item "$($_.FullName)\settings.save").LastWriteTime } -Descending |
    Select-Object -First 1
$settings = Get-Content "$($steamAccount.FullName)\settings.save" -Raw -Encoding UTF8 | ConvertFrom-Json

# Which Workshop mods to copy
$wanted = @()
if ($AllMods) {
    $wanted = @($settings.mod_settings.mod_list |
        Where-Object { $_.is_enabled -and $_.source -eq "steam_workshop" } | ForEach-Object { $_.id })
}
# The mods built here come from their folders, a second copy would be a duplicate
$local = @("GhostMode")
if ($CoopTrade) { $local += "CoopTrade"; $wanted += "BaseLib" }

# Prepare the test accounts once: windowed, mods accepted, your unlocks copied over.
$windows = @{ 1 = @(0, 60); 1000 = @(960, 60); 1001 = @(480, 520) }
foreach ($id in $windows.Keys) {
    $account = "$userDir\default\$id"
    if (Test-Path "$account\settings.save") { continue }
    New-Item -ItemType Directory -Force "$account\modded\profile1\saves" | Out-Null

    $copy = $settings | ConvertTo-Json -Depth 20 | ConvertFrom-Json
    $copy.fullscreen = $false
    $copy.window_size = @{ X = 960; Y = 540 }
    $copy.window_position = @{ X = $windows[$id][0]; Y = $windows[$id][1] }
    [IO.File]::WriteAllText("$account\settings.save", ($copy | ConvertTo-Json -Depth 20))

    foreach ($file in "progress.save", "prefs.save") {
        $source = "$($steamAccount.FullName)\modded\profile1\saves\$file"
        if (Test-Path $source) { Copy-Item $source "$account\modded\profile1\saves\$file" }
    }
}

function Remove-TestMods {
    $dirs = @($tempMods, $localMod)
    if ($CoopTrade) { $dirs += $localTrade }
    foreach ($dir in $dirs) { if (Test-Path $dir) { Remove-Item $dir -Recurse -Force } }
}

function Start-Game($name, $arguments) {
    $log = "$userDir\logs\mp-$name.log"
    Remove-Item $log -ErrorAction SilentlyContinue
    if ($SelfTest) { $arguments += @("--ghosttest", "`"$testOut`"") }
    Start-Process "$gameDir\SlayTheSpire2.exe" -WorkingDirectory $gameDir -PassThru `
        -ArgumentList (@("--force-steam", "off", "--log-file", "`"$log`"") + $arguments)
}

# Starting without old files also shows a failed asset export, which only warns
Remove-TestMods
if ($SelfTest) {
    New-Item -ItemType Directory -Force $testOut | Out-Null
    Remove-Item "$testOut\*" -Recurse -Force
}
try {
    dotnet publish GhostMode.csproj "-p:SelfTest=$($SelfTest.ToString().ToLower())"
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    if (-not (Test-Path "$localMod\GhostMode.pck")) { throw "Asset export failed: no GhostMode.pck." }
    if ($CoopTrade) {
        dotnet publish ..\CoopTrade\CoopTrade.csproj
        if ($LASTEXITCODE -ne 0) { throw "CoopTrade build failed." }
    }

    $copied = @()
    foreach ($manifest in Get-ChildItem $workshop -Recurse -Filter *.json) {
        try { $id = (Get-Content $manifest.FullName -Raw -Encoding UTF8 | ConvertFrom-Json).id } catch { continue }
        if ($local -notcontains $id -and $wanted -contains $id -and $copied -notcontains $id) {
            New-Item -ItemType Directory -Force "$tempMods\$id" | Out-Null
            Copy-Item "$($manifest.DirectoryName)\*" "$tempMods\$id" -Recurse
            $copied += $id
        }
    }
    Write-Host "Test mods: $(($local + $copied) -join ', ')"

    $hostGame = Start-Game "host" @("--fastmp", "host_standard")
    if ($SelfTest) {
        $deadline = (Get-Date).AddMinutes(3)
        $hostLog = "$userDir\logs\mp-host.log"
        while (-not ((Test-Path $hostLog) -and (Select-String $hostLog -Pattern "ghosttest\] host: in the lobby" -Quiet))) {
            if ($hostGame.HasExited -or (Get-Date) -gt $deadline) {
                if (-not $hostGame.HasExited) { $hostGame.Kill() }
                throw "The host never reached the lobby."
            }
            Start-Sleep 1
        }
    }
    else {
        Read-Host "Wait until the HOST window shows the character select, then press Enter here" | Out-Null
    }

    $games = @($hostGame)
    foreach ($number in 1..($Players - 1)) {
        $name = if ($number -eq 1) { "client" } else { "client$number" }
        $games += Start-Game $name @("--fastmp", "join", "--clientId", "$(999 + $number)")
        Start-Sleep 3
    }

    if ($SelfTest) {
        # Only the windows started here are closed if the test hangs. Once the host is gone the others
        # can't finish (they sit there with a connection error), so they only get a moment.
        $deadline = (Get-Date).AddMinutes(15)
        while (-not $hostGame.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep 1 }
        $deadline = (Get-Date).AddSeconds(20)
        foreach ($game in $games) {
            $left = [Math]::Max(0, ($deadline - (Get-Date)).TotalMilliseconds)
            if (-not $game.WaitForExit([int]$left)) { $game.Kill(); Write-Host "A game window hung and was closed." }
        }
        Copy-Item "$userDir\logs\mp-host.log", "$userDir\logs\mp-client*.log" $testOut
        Select-String "$testOut\mp-*.log" -Pattern "ghosttest\]|\[ERROR\]|diverg|is a ghost with|pays for|\[GhostMode\] .* loses" | ForEach-Object { "$($_.Filename): $($_.Line)" }
    }
    else {
        Write-Host "Close all game windows when you're done."
        $games | ForEach-Object { $_.WaitForExit() }
    }
}
finally {
    Remove-TestMods
    Write-Host "Test copies removed from the mods folder."
}
