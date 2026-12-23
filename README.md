# RWoM: Race Support (RimWorld 1.7)

![RWoM: Race Support Preview](About/Preview.png)

Universal runtime **Race & Xenotype integration** for **[A RimWorld of Magic: Aetheric](https://steamcommunity.com/sharedfiles/filedetails/?id=3823345404)** on **RimWorld 1.7**.

Automatically detects every loaded humanlike **Race** (Humanoid Alien Races & custom race frameworks) and **Biotech Xenotype** at startup — with **zero hard dependencies** on HAR, Biotech, or FantasyCE.

---

## ✨ Key Features

- **Automatic Runtime Detection:** Discovers every `XenotypeDef` (Biotech, Vanilla Races Expanded, Big & Small, Det's Xenotypes, EBSG, Alpha Genes, Aetheric Crystalloid, custom xenotypes) and humanlike `ThingDef` race (NewRatkinPlus, Milira, Kiiro, Wolfein, Cinders, Dragonian, Rabbie, Yuran, Maru, Kurin, Kijin, Mincho, Paniel, Androids, and any other mod).
- **Class Spawn Chances & Per-Class Weights:** Scale Mage, Might, and Support trait spawn rates (`0.0x–5.0x`) and set individual weights (`0.0x–5.0x`, `0.0x` bans) for every stock and custom class.
- **Bonuses & Negative Penalties:**
  - **7 Magic Stats:** Max Mana, Mana Regen, Mana Cost, Spell Power, Cooldown, XP Gain, Arcane Resistance.
  - **6 Might Stats:** Max Stamina, Stamina Regen, Stamina Cost, Might Power, Cooldown, XP Gain.
  - **8 RimWorld Pawn Stats:** Psychic Sensitivity, Move Speed, Melee Damage Factor, Ranged Cooldown, Incoming Damage Factor, Global Learning Factor, Mental Break Threshold, Global Work Speed — applied live with inspect-pane tooltips and zero save bloat.
- **Visible Racial Affinity Hediff (`TM_RS_RacialBonus`):** Shown on every eligible pawn's Health tab (non-bad, non-curable, non-tendable) with a color-coded tooltip breakdown (green bonuses, red penalties), colony World Seed, favored/banned classes, and active FantasyCE notice.
- **Per-Colony New-Game Randomizer:** Powered by `WorldComponent_RaceSupport`. Rolls fresh seeded bonuses/penalties **strictly on `Game.InitNewGame()`** and saves them inside your save file — **never rerolls on Save/Load**!
- **11 Built-in Archetype Presets:** `ArcaneElfFey`, `SturdyDwarfGolem`, `BrutalOrcWarrior`, `DarkVampireUndead`, `DraconicReptilian`, `NimbleBeastkin`, `SyntheticConstruct`, `ExoticBioInsectSlime`, `CelestialAngelic`, `InfernalDemonic`, and `BalancedNomad`.
- **Aetheric Grimoire / Settings Hub UI:** Dark arcane card layout with gold/violet/emerald/cyan accents, live search, filters (`All / Xeno / Race / On / FCE`), centered `1.00x` deviation slider bars, Copy/Paste, Reset, and active Save Seed pill.
- **Localization:** English · Русский (`98/98` keys).

---

## 🤝 Compatibility

### Fantasy CE - Combined Test 5.6.7 (`local.fantasyce.combinedtest`)
Zero-hard-dependency reflection bridge reads live `FantasyHair.HairMod.Config` rules & modes (`Cultural`, `Exception`, `Dominance`, all 38 affinity keys including `MightShadow → TM_TheShadow`, and legendary flags):
- **`SmartRespect` (default):** Leaves FantasyCE affinity classes untouched while still applying stat modifiers and non-conflicting class weights.
- **`FullDeferClassRolls`:** Defers all class spawn multipliers and weights for active FantasyCE xenotypes.
- **`IgnoreFantasyCe`:** Applies Race Support rules regardless of FantasyCE.

### RWoM Faction Class Weight Presets
- **`MultiplyRespectBans` (default):** Blends race and faction weights multiplicatively; **never revives `0.0x` faction bans**.
- **`DeferCustomizedClasses`:** Leaves faction-customized classes untouched.
- **`RaceSupportOverridesFaction`:** Race Support overrides faction weight.

### Race + Xenotype Stacking
- **`XenotypeOverridesRace` (default)** · **`RaceOverridesXenotype`** · **`CombineMultiplicative`**

---

## 📦 Installation & Load Order

1. Subscribe to / install **Harmony** and **A RimWorld of Magic: Aetheric**.
2. Place `RWOM-Race-Support` in `RimWorld/Mods/`.
3. Load **after** A RimWorld of Magic, RWoM Integrations, race/xenotype mods, and Fantasy CE (if installed).

## 🧪 Build & Verification

```powershell
dotnet build Source/TorannMagic.RaceSupport/TorannMagic.RaceSupport.csproj -c Release
```

- Verified against RimWorld `1.7.5005` (`0 warnings, 0 errors`, `60/60` headless contract checks, `54/54` live RimWorld 1.7 graphical acceptance checks including `Save → Load` zero-reroll stability).
- Repository: https://github.com/kelnmaari/RWOM-Race-Support
