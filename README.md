# Body Burning Pit (RimWorld 1.7)

An early-game crematorium. Built from stone blocks, burns wood, one body at a time, no pawn needed.

## Install
Unzip so you have `RimWorld/Mods/BodyBurningPit/About/About.xml`, then enable it in the mod list.

## Quick test
1. Turn on Development mode and use a throwaway save.
2. Build a pit (Architect > Production) and let someone fill it with wood.
3. Spawn a dead raider. A hauler should carry it in and the fire should light by itself.
4. Select the pit and use "DEV: Burn 25%" to skip ahead.

## Burning ceremony
Right-click a dead colonist (or a pit/pyre already holding one). Colonists gather for up to 3 hours, remember them for 1 hour, then get "Remembered <name>" (+4 mood, 6 days).
Times are constants in `Source/BodyBurningPit/LordJob_BurningCeremony.cs`; the mood values are in `Defs/Ceremony/BurningCeremony.xml`.

## Burn to a crisp and the bone cellar
Off by default: bodies burn down to a skeleton (6 hours, 10 wood) that colonists carry to a bone cellar, where it is destroyed. Turn it on in Mod options for full cremation (12 hours, 20 wood).

## Balance
Build cost, wood use and burn time (human, animal, skeleton) are in game under Options > Mod options > Body Burning Pit. Defaults are in `Source/BodyBurningPit/PitSettings.cs`.

In `Defs/ThingDefs_Buildings/` you can still change:

| Setting | Default | Meaning |
|---|---|---|
| `minBodySize` / `maxBodySize` | 0.25 / 3 | limits on size scaling |
| `defaultStorageSettings` | pit: strangers; pyre: any human | what a new pit accepts |

## Rebuild the code
Needs the .NET 10 SDK:

    cd Source/BodyBurningPit
    dotnet build -c Release

The DLL is written to `1.7/Assemblies`. Delete the `obj` folder before uploading to the Workshop.

## Scripts
    powershell -ExecutionPolicy Bypass -File scripts/build.ps1
    powershell -ExecutionPolicy Bypass -File scripts/publish.ps1 -DryRun

`publish.ps1` updates the Steam Workshop item with [SteamCMD](https://developer.valvesoftware.com/wiki/SteamCMD). A mod must be uploaded from the game once before it can be updated this way.
