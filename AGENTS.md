# Instructions for coding agents: Body Burning Pit

A RimWorld 1.7 mod. Author `diabeeto076`, package ID `hieronymuski.BodyBurningPit`.

## About this mod
- Burning pit, viking pyre, burning ceremony and bone cellar.
- Settings live in `Source/BodyBurningPit/PitSettings.cs`, ceremony timing in `LordJob_BurningCeremony.cs`.
- `README.md` is written by hand: update it when behaviour changes.

## Layout
- `About/` name, description, version, preview and (once published) the Workshop ID
- `Defs/` and, where present, `Patches/`, `Languages/`, `Textures/`, `Sounds/`
- `Source/` C# code; the compiled DLL in `1.7/Assemblies/` is committed
- `scripts/` build and publish
- `.github/workflows/build.yml` builds on every push and pull request

## Build
    powershell -ExecutionPolicy Bypass -File scripts/build.ps1

Rebuild and commit the DLL whenever the C# changes.

## Test
RimWorld has no automated tests. Restart the game, use a throwaway save with Development mode on,
and check `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`
for errors. Say plainly what was not tested in game.

## Release
Only when the user asks to release or publish:
1. Raise `modVersion` in `About/About.xml`.
2. Update the description in `About/About.xml` and `README.md` if features changed.
3. Build, then preview the upload: `scripts/publish.ps1 -DryRun`.
4. Commit and push (see below).
5. The user runs `scripts/publish.ps1` themself, because SteamCMD asks for their Steam sign-in.
   Give them the command and a short change note. Never ask for, store or type a Steam password or Guard code.

The first upload of a mod is done from the game (Mods menu). Steam takes the description from that upload only;
later changes are made on the Workshop page.

## Rules
- Commit or push only when asked. `main` is protected: prefer a branch and a pull request, and let the user merge.
- Do not change the package ID. Saves and mod lists depend on it.
- For new features or art, show a mock-up and wait for approval before building.
- Use only original art and sound. Never commit game files or decompiled game code.
- No personal details or local user names in committed files.
