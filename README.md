**English** | [Русский](./README.ru.md)

# RWoM: Xenotype & Race Support (RimWorld 1.7)

[![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-blue.svg)](https://rimworldgame.com/)
[![License: BSD 3-Clause](https://img.shields.io/badge/License-BSD%203--Clause-green.svg)](./LICENSE)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2.svg)](https://discord.gg/H2KPpBn4w6)
[![Steam Workshop](https://img.shields.io/badge/Steam%20Workshop-3861877811-1b2838.svg)](https://steamcommunity.com/sharedfiles/filedetails/?id=3861877811)

![RWoM: Xenotype & Race Support Preview](About/Preview.png)

Universal runtime **Race & Xenotype integration** for **A RimWorld of Magic: Aetheric** on **RimWorld 1.7**. Automatically detects every loaded humanlike **Race** (HAR & custom frameworks) and **Biotech Xenotype** at startup with **zero hard dependencies**.

---

## Ecosystem & Repositories

| Mod | GitHub | Steam Workshop |
| --- | --- | --- |
| **A RimWorld of Magic: Aetheric** *(Content)* | [kelnmaari/RWoM](https://github.com/kelnmaari/RWoM) | [3823345404](https://steamcommunity.com/sharedfiles/filedetails/?id=3823345404) |
| **RWoM Core: Aetheric** *(Shared API)* | [kelnmaari/RWOM-Core](https://github.com/kelnmaari/RWOM-Core) | [3833946439](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946439) |
| **RWoM Integrations: Aetheric** *(Optional Adapters)* | [kelnmaari/RWOM-Integrations](https://github.com/kelnmaari/RWOM-Integrations) | [3833946677](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946677) |
| **RWoM: Aether Appliances** *(Addon)* | [kelnmaari/RWOM-Aether-Appliance](https://github.com/kelnmaari/RWOM-Aether-Appliance) | [3860258171](https://steamcommunity.com/sharedfiles/filedetails/?id=3860258171) |
| **RWoM: Aether Realms** *(Addon)* | [kelnmaari/RWOM-Aether-Realms](https://github.com/kelnmaari/RWOM-Aether-Realms) | [3860261079](https://steamcommunity.com/sharedfiles/filedetails/?id=3860261079) |
| **RWoM: Aetheric Crystalloid** *(Addon)* | [kelnmaari/RWOM-Aether-Crystalloid](https://github.com/kelnmaari/RWOM-Aether-Crystalloid) | [3861672419](https://steamcommunity.com/sharedfiles/filedetails/?id=3861672419) |
| **RWoM: Xenotype & Race Support** *(This repo)* | [kelnmaari/RWOM-Race-Support](https://github.com/kelnmaari/RWOM-Race-Support) | [3861877811](https://steamcommunity.com/sharedfiles/filedetails/?id=3861877811) |

---

## Key Features

- **Automatic Runtime Detection** — discovers every `XenotypeDef` (Biotech, VRE, Big & Small, Det's, EBSG, Alpha Genes, Aetheric Crystalloid, custom xenotypes) and humanlike `ThingDef` race (Ratkin, Milira, Kiiro, Wolfein, Cinders, Dragonian, Rabbie, Yuran, Maru, Kurin, Kijin, Mincho, Paniel, Androids, and more).
- **Class Spawn Chances & Per-Class Weights** — scale Mage, Might, and Support trait spawn rates (`0.0x–5.0x`) and set weights/bans per class.
- **Bonuses & Negative Penalties** — 7 Magic stats, 6 Might stats, and 8 general RimWorld pawn stats applied live with stat breakdown tooltips and zero save bloat.
- **Visible Racial Affinity Hediff (`TM_RS_RacialBonus`)** — color-coded summary (green bonuses, red penalties), colony World Seed, favored/banned classes, and active FantasyCE notice.
- **Per-Colony New-Game Randomizer with Point-Buy Balance** — powered by `WorldComponent_RaceSupport`. Rolls strictly on New Game (never rerolls on Save/Load), with weighted pros/cons budget balancing (`Target Score` + `Allowed Variance`).
- **11 Built-in Archetype Presets** — auto-detection and 1-click presets (`ArcaneElfFey`, `SturdyDwarfGolem`, `BrutalOrcWarrior`, `DarkVampireUndead`, `DraconicReptilian`, `NimbleBeastkin`, `SyntheticConstruct`, `ExoticBioInsectSlime`, `CelestialAngelic`, `InfernalDemonic`, `BalancedNomad`).
- **Custom Presets & Sharing (`RWOM-RS1:` + XML)** — save global reusable presets in `ModSettings`, display budget badges (`net (+/−)`), share compact `RWOM-RS1:` codes for Discord/Steam comments, or export/import XML files in `Config/RWoM_RaceSupport_Presets/`.
- **Smart Compatibility** — Fantasy CE 5.6.7 (`SmartRespect / FullDeferClassRolls / IgnoreFantasyCe`), RWoM faction class presets (`MultiplyRespectBans / DeferCustomizedClasses / RaceSupportOverridesFaction`), and Race + Xenotype stacking modes.
- **Languages:** English · Русский (`140/140` keys).

---

## Requirements & Load Order

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [A RimWorld of Magic: Aetheric](https://github.com/kelnmaari/RWoM)
3. Load **after** RWoM, RWoM Integrations, race/xenotype mods, and Fantasy CE (if installed).

---

## Build

```powershell
dotnet build Source/TorannMagic.RaceSupport/TorannMagic.RaceSupport.csproj -c Release
```

---

## Community & License

- **Author:** HUGINN (`kelnmaari`)
- **Discord:** https://discord.gg/H2KPpBn4w6
- **Issues / PRs:** [github.com/kelnmaari/RWOM-Race-Support](https://github.com/kelnmaari/RWOM-Race-Support/issues)
- **License:** **BSD 3-Clause** — see [`LICENSE`](./LICENSE) (Copyright © 2026 HUGINN).
