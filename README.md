# darkest-dungeon-mods

Darkest Dungeon mods built on [DDX (Darkest Dungeon Extender)](https://github.com/coderdifference/ddx).

## Mods

| Folder | Mod | Status |
|---|---|---|
| `mods/qol_megamod` | QoL Megamod: quality-of-life tweaks you switch per campaign in the pause menu's Mod Options | Scaffold, no tweaks yet |

## Layout

- `mods/<name>/` is the mod package that gets deployed to the game's `mods` folder.
- `src/<Name>/` is the C# DDX client for that mod. It builds to a NativeAOT dll in `mods/<name>/engine/`.
- `vendor/ddx/` is DDX itself, as a git submodule. The client compiles DDX's managed API from it.
- `tools/` holds the PowerShell build, deploy, launch and log scripts.

## Building (Windows)

Needs the .NET 10 SDK, Visual Studio 2022 with the C++ desktop tools (for NativeAOT), and Python 3.

```powershell
git submodule update --init
pwsh tools/build.ps1     # builds the dll and compiles strings
pwsh tools/deploy.ps1    # copies mods/qol_megamod into <game>\mods
pwsh tools/launch.ps1    # starts the game through ddxlaunch.exe
pwsh tools/logs.ps1      # shows the end of ddx.log and qol_megamod.log
```

The scripts default to `F:\SteamLibrary\steamapps\common\DarkestDungeon`. Pass `-Game <path>` to use another install.

In game, enable DDX and QoL Megamod in the campaign's mod list.

## License

MIT. See `LICENSE`.
