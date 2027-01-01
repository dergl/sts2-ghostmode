# Ghost Mode

A Slay the Spire 2 co-op mod: a player who goes down stays in the fight as a ghost and helps the team with ghost cards.

**Status: prototype.** A ghost gets one card, Pale Veil, which gives an ally Block. The planned rules are in [DESIGN.md](DESIGN.md).

## Testing

Run in PowerShell inside this folder, with the game closed.

```powershell
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1            # two windows, you play
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -Players 3 # three windows
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -SelfTest  # three windows play by themselves
powershell -ExecutionPolicy Bypass -File .\mp-test.ps1 -AllMods   # plus your Workshop mods
```

To try it by hand, open the console (`^` or `~`) in one window: `fight CULTISTS_NORMAL`, then `die`. Click the card, then your teammate.

The self-test writes screenshots and logs to `.godot\selftest`.

`dotnet build` copies the mod into the game's `mods` folder. Delete `mods\GhostMode` before playing with others.
