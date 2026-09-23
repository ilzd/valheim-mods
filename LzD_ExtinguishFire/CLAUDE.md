# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

BepInEx/Harmony mod for Valheim that lets players press a configurable key while hovering over a fireplace to collect its remaining fuel as items (or fully extinguish the fire once no whole fuel units remain). All logic lives in a single file: `LzD_ExtinguishFire/LzD_ExtinguishFire.cs`.

## Build

Classic .NET Framework (v4.7.2) class library, built via MSBuild/Visual Studio — no dotnet CLI, no test project, no package manager.

```
msbuild LzD_ExtinguishFire.sln /p:Configuration=Release
```

Or open `LzD_ExtinguishFire.sln` in Visual Studio and build.

Game/framework assemblies (`assembly_valheim.dll`, `UnityEngine*.dll`, `BepInEx.dll`, `0Harmony.dll`) are vendored as DLLs under `LzD_ExtinguishFire/Libs/` and referenced directly via `HintPath` — there's no NuGet restore step. The build output is not auto-copied to a Valheim `BepInEx/plugins` folder; deployment is manual.

There is no automated test suite; validate changes by deploying the built DLL to a Valheim install's `BepInEx/plugins` directory and testing in-game (enable `b. Enable logs` in the config to see debug output).

## Architecture

- **Single plugin class** (`LzD_ExtinguishFire`, in `LzD_ExtinguishFire.cs`) extends `BaseUnityPlugin`. `Awake()` registers BepInEx `ConfigEntry` settings (grouped into numbered sections: `1 - Global`, `2 - Controls` — section names control ordering in the BepInEx config UI) and then calls `harmony.PatchAll()`.
- **Two Harmony patches**, both nested static classes inside the plugin class:
  - `Fireplace_GetHoverText_Patch` postfixes `Fireplace.GetHoverText` to append the key hint (`[<key>] Collect fuel / Extinguish fire`) to the hover tooltip.
  - `Player_Update_Patch` postfixes `Player.Update`, checks for the configured key press, resolves the hovered `Fireplace` via `player.GetHoverObject()`, and reads/writes fuel directly on the fireplace's `ZDO` (`GetZDO().GetFloat("fuel")` / `.Set("fuel", ...)`) rather than through any `Fireplace` API — this is what keeps the change networked/persisted correctly.
    - If fuel is between 0 and 1 (less than one whole unit), it's zeroed out and treated as "extinguished" (plays `m_fuelAddedEffects`), since fractional fuel can't be converted into an item.
    - Otherwise, the floored whole units are removed from the ZDO and spawned as `Fireplace.m_fuelItem` prefab instances (via `ZNetScene.instance.GetPrefab`), packed into stacks up to each item's `m_maxStackSize`.
- **Master toggle**: `modEnabled` short-circuits both patches and skips `harmony.PatchAll()` entirely in `Awake()` when disabled.
- Logging goes through the local `Log()` helper, gated by the `logEnabled` config flag — always use it instead of calling `Debug.Log` directly, so users can silence output.
- `modVersion` (top of the class) is bumped independently per release; recent commit history shows this is done as its own commit when publishing a new version.

## Repository context

This project lives inside the `valheim-mods` monorepo alongside sibling mods (`LzD_PingsCustomDurations`, `LzD_StationsCustomRanges`), each an independent BepInEx plugin with its own `.sln`/`.csproj` following the same single-file pattern described above.
