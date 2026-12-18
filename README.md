# Mod Tune-Up: Small Tweaks for Other Mods

Small fixes and tweaks for other mods, made for my own games and collected in one mod.
Parts are added when I need them; it does not aim to cover any particular mod.
The full description of every part is shown in game under *Options > Mod settings > Mod Tune-Up*.

## How it works

- Each part only works while its mod is loaded; without it, the part does nothing.
- Turn each part on or off in the mod settings (restart to apply).
- If one part fails to load (for example after the other mod updates), only that part is turned off.

## Parts

### Free-ish Will

- **Hide the Free will tab** (off by default): removes the Free will tab from the colonist inspect panel.
  Free will can still be turned on or off for each colonist in the Work tab.

## Adding a part

1. Add a `TuneUpModule` to `Modules.All` in `Source/ModTuneUpMod.cs` (target mod packageId + display name),
   grouped with other parts for the same mod.
2. Put the Harmony patches in `Source/Modules/<Id>.cs` with `[HarmonyPatchCategory("<Id>")]`.
   Find the other mod's types by name (`AccessTools.TypeByName`); never reference its DLL.
3. Add `MTU_<Id>` and `MTU_<Id>_Desc` to both Keyed files, and a line to About.xml,
   SteamDescription.txt and this README.

## Build

`dotnet build -c Release` in `Source/` (krafs 1.6 refs, output `1.6/Assemblies`).
