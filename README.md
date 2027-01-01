# Ghost Mode

A Slay the Spire 2 co-op mod: a player who goes down stays in the fight as a ghost and helps the team with ghost cards.

A ghost gets a few random cards that help the team once each, and risks a relic for using them. The rules are in [DESIGN.md](DESIGN.md).

**Status: new and still in development.** All eleven cards are done, the numbers need balancing.

## Install

Subscribe on the Steam Workshop. Everyone in the lobby needs the mod. It needs game version 0.115.0 or newer and no other mods.

## Testing

Run in PowerShell inside this folder, with the game closed.

```powershell
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1            # two windows, you play
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -Players 3 # three windows
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -SelfTest  # three windows play by themselves
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -AllMods   # plus your Workshop mods
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -CoopTrade # plus CoopTrade from ..\CoopTrade
```

To try it by hand, open the console (`^` or `~`) in one window: `fight CULTISTS_NORMAL`, then `die`. Drag a card onto a teammate or an enemy.

The self-test writes screenshots and logs to `.godot\selftest`. With `-CoopTrade` it also checks that trading with a ghost is blocked.

`dotnet build` copies the mod into the game's `mods` folder. Delete `mods\GhostMode` before playing with others.
