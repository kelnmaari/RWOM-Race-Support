[English](./README.md) | **Русский**

# RWoM: Xenotype & Race Support (RimWorld 1.7)

[![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-blue.svg)](https://rimworldgame.com/)
[![License: BSD 3-Clause](https://img.shields.io/badge/License-BSD%203--Clause-green.svg)](./LICENSE)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2.svg)](https://discord.gg/H2KPpBn4w6)
[![Steam Workshop](https://img.shields.io/badge/Steam%20Workshop-3861877811-1b2838.svg)](https://steamcommunity.com/sharedfiles/filedetails/?id=3861877811)

![RWoM: Xenotype & Race Support Preview](About/Preview.png)

Универсальная рантайм-интеграция **рас и ксенотипов** для **A RimWorld of Magic: Aetheric** на **RimWorld 1.7**. Автоматически обнаруживает все загруженные человекоподобные **расы** (HAR и кастомные фреймворки) и **ксенотипы Biotech** при запуске — **без жёстких зависимостей**.

---

## Экосистема и репозитории

| Мод | GitHub | Steam Workshop |
| --- | --- | --- |
| **A RimWorld of Magic: Aetheric** *(Content)* | [kelnmaari/RWoM](https://github.com/kelnmaari/RWoM) | [3823345404](https://steamcommunity.com/sharedfiles/filedetails/?id=3823345404) |
| **RWoM Core: Aetheric** *(Общий API)* | [kelnmaari/RWOM-Core](https://github.com/kelnmaari/RWOM-Core) | [3833946439](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946439) |
| **RWoM Integrations: Aetheric** *(Опциональные адаптеры)* | [kelnmaari/RWOM-Integrations](https://github.com/kelnmaari/RWOM-Integrations) | [3833946677](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946677) |
| **RWoM: Aether Appliances** *(Аддон)* | [kelnmaari/RWOM-Aether-Appliance](https://github.com/kelnmaari/RWOM-Aether-Appliance) | [3860258171](https://steamcommunity.com/sharedfiles/filedetails/?id=3860258171) |
| **RWoM: Aether Realms** *(Аддон)* | [kelnmaari/RWOM-Aether-Realms](https://github.com/kelnmaari/RWOM-Aether-Realms) | [3860261079](https://steamcommunity.com/sharedfiles/filedetails/?id=3860261079) |
| **RWoM: Aetheric Crystalloid** *(Аддон)* | [kelnmaari/RWOM-Aether-Crystalloid](https://github.com/kelnmaari/RWOM-Aether-Crystalloid) | [3861672419](https://steamcommunity.com/sharedfiles/filedetails/?id=3861672419) |
| **RWoM: Xenotype & Race Support** *(Этот репозиторий)* | [kelnmaari/RWOM-Race-Support](https://github.com/kelnmaari/RWOM-Race-Support) | [3861877811](https://steamcommunity.com/sharedfiles/filedetails/?id=3861877811) |

---

## Ключевые особенности

- **Автоматическое обнаружение** — находит все `XenotypeDef` (Biotech, VRE, Big & Small, Det's, EBSG, Alpha Genes, Aetheric Crystalloid и пользовательские) и человекоподобные `ThingDef`-расы (Ratkin, Milira, Kiiro, Wolfein, Cinders, Dragonian, Rabbie, Yuran, Maru, Kurin, Kijin, Mincho, Paniel, Androids и любые другие).
- **Шансы и веса по классам** — настройка множителей мага/воина/поддержки (`0.0x–5.0x`) и весов/запретов по каждому классу.
- **Бонусы и штрафы** — 7 магических статов, 6 статов Might и 8 общих статов пешки RimWorld на лету с тултипами без раздувания сейвов.
- **Видимый Hediff (`TM_RS_RacialBonus`)** — цветная сводка бонусов (зелёные) и штрафов (красные), сид мира, любимые/запрещённые классы и статус FantasyCE.
- **Рандомайзер на новую игру с балансом по весам** — на базе `WorldComponent_RaceSupport`. Генерируется строго при старте новой игры (не перебрасывается при Save/Load) с балансировкой бюджета плюсов и минусов (`Target Score` + `Allowed Variance`).
- **11 встроенных пресетов архетипов** — автоопределение и применение в один клик (`ArcaneElfFey`, `SturdyDwarfGolem`, `BrutalOrcWarrior`, `DarkVampireUndead`, `DraconicReptilian`, `NimbleBeastkin`, `SyntheticConstruct`, `ExoticBioInsectSlime`, `CelestialAngelic`, `InfernalDemonic`, `BalancedNomad`).
- **Пользовательские пресеты и обмен (`RWOM-RS1:` + XML)** — глобальное сохранение в `ModSettings`, бейджи бюджета (`net (+/−)`), компактные коды `RWOM-RS1:` для Discord/Steam и экспорт/импорт XML-файлов из `Config/RWoM_RaceSupport_Presets/`.
- **Совместимость** — Fantasy CE 5.6.7 (`SmartRespect / FullDeferClassRolls / IgnoreFantasyCe`), пресеты фракций RWoM (`MultiplyRespectBans / DeferCustomizedClasses / RaceSupportOverridesFaction`) и режимы стекинга расы/ксенотипа.
- **Языки:** English · Русский (`140/140` ключей).

---

## Требования и порядок загрузки

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [A RimWorld of Magic: Aetheric](https://github.com/kelnmaari/RWoM)
3. Загружайте **после** RWoM, RWoM Integrations, модов рас/ксенотипов и Fantasy CE (если установлен).

---

## Сборка

```powershell
dotnet build Source/TorannMagic.RaceSupport/TorannMagic.RaceSupport.csproj -c Release
```

---

## Сообщество и лицензия

- **Автор:** HUGINN (`kelnmaari`)
- **Discord:** https://discord.gg/H2KPpBn4w6
- **Issues / PR:** [github.com/kelnmaari/RWOM-Race-Support](https://github.com/kelnmaari/RWOM-Race-Support/issues)
- **Лицензия:** **BSD 3-Clause** — см. [`LICENSE`](./LICENSE) (Copyright © 2026 HUGINN).
