# AGENTS.md — RWoM: Xenotype & Race Support (`RWOM-Race-Support`)

Contributor and AI-agent guide for developing **RWoM: Xenotype & Race Support** on **RimWorld 1.7 (.NET 10)**.

## 1. Architecture

Add-on applying automatic or preset-driven RWoM stat/magic/might affinities to Biotech xenotypes and modded races (HAR, etc.), including shareable custom presets:

- **Detection & engine:** `RaceDetector.cs`, `RaceSupportEngine.cs`, `Hediff_RacialBonus.cs`, `WorldComponent_RaceSupport.cs`, `RaceSupportPatches.cs`, `FantasyCeBridge.cs`.
- **Presets & sharing:** `ArchetypePresets.cs`, `RaceSupportModels.cs`, `RaceSupportSettings.cs`, `CustomPresetShare.cs` (`RWOM-RS1:` GZip+Base64 share codes & XML file export/import), `CustomPresetDialogs.cs`.
- **UI & startup:** `RaceSupportMod.cs`, `RaceSupportTheme.cs`, `RaceSupportStartup.cs`.

## 2. Performance rules

- **Never re-detect or re-score races per tick.** Compute affinities when a pawn spawns, changes xenotype/settings/presets, or loads, and cache the resulting bonuses on `Hediff_RacialBonus` / `WorldComponent_RaceSupport`.
- **Keep Harmony patches minimal:** `RaceSupportPatches` must early-exit on pawns without active racial profiles.
- **Avoid reflection on hot paths:** isolate optional CE/HAR lookups (`FantasyCeBridge.cs`) behind cached delegates or startup probes.
- **UI performance:** cache filtered race/preset lists inside settings windows instead of re-sorting or rebuilding lists on every `DoWindowContents` frame.

## 3. Data safety, presets & balance invariants

- **Weighted randomization:** randomized profiles must stay balanced via explicit positive/negative point budgets (only applied during randomization, never silently altering hand-authored presets).
- **Treat share codes & XML imports as untrusted input:** `CustomPresetShare` must validate the `RWOM-RS1:` prefix, handle truncated/corrupt Base64 or GZip payloads gracefully, cap decompressed size, and reject malformed XML without throwing unhandled exceptions or corrupting user settings.
- **Preserve Scribe compatibility:** keep existing setting/world-component keys intact so updates never wipe saved custom presets or active pawn bonuses.
- **Keep EN/RU localization in sync** (`Languages/English`, `Languages/Russian`).

## 4. Building & headless testing

Override `-p:OutputPath` and `-p:BaseIntermediateOutputPath` to avoid dirtying tracked `v1.7/Assemblies/`:

```powershell
dotnet build Source/TorannMagic.RaceSupport/TorannMagic.RaceSupport.csproj -c Release `
  "-p:GameDir=<RimWorldDir>" `
  "-p:HarmonyPath=<Harmony17AssembliesDir>/0Harmony.dll" `
  "-p:AbilityUserPath=<AbilityUser17AssembliesDir>/AbilityUser.dll" `
  "-p:ModAssemblyPath=<TorannMagicDll>" `
  "-p:OutputPath=<OutDir>/racesupport/out/" `
  "-p:BaseIntermediateOutputPath=<OutDir>/racesupport/obj/" `
  -p:NuGetAudit=false
```

**Headless verification:**
- Build against `TorannMagic.dll`, `AbilityUser.dll`, and `0Harmony.dll` (`Assembly-CSharp.dll` + `UnityStubs.dll`).
- Run a focused `net10.0` headless self-test against the built DLL covering:
  - `CustomPresetShare` encode/decode round-trip (`RWOM-RS1:`) and XML export/import;
  - rejection of corrupted/truncated/wrong-prefix share codes;
  - deterministic weighted randomization budget checks (positive/negative balance);
  - settings persistence & `RaceSupportEngine` profile application without null crashes.
- If using temporary Harmony patches inside a headless test runner, set `COMPlus_JitNoInline=1` and `COMPlus_TieredCompilation=0` in the child process only.
- **In-game check:** verify settings UI opens cleanly, create/export/import/share a custom preset, apply to a pawn, save/reload, and check `Player.log`.

## 5. Hygiene

- Never delete or overwrite `About/PublishedFileId.txt` (ASCII, no BOM) in local installs.
- Keep `obj/` and `bin/` untracked.
- Only bump `modVersion` in `About/About.xml` when preparing a release.
