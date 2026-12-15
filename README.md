# Pyro's Tweaks

Pyrolyzed's LocalExile tweaks in one mod. Each feature has its own section in Waypoint's settings, with an
**Enabled** switch and its own options. Every feature starts off, and every option starts at the game's own value,
so installing the mod changes nothing until you turn something on.

| Feature | What it does |
|---|---|
| Auto-Level Gems | Shift+click a gem's level-up arrow and it levels up by itself from then on; lock it to stop. `/autolevel [clear]` |
| Cosmetic Tiers Unlocked | Every tier of every tiered cosmetic, and every Currency Orb Charge Effect |
| Experience Multiplier | Kill experience (`/xp_mult`), passive points per level, ascendancy points per Labyrinth, Book of Skill points, Atlas points |
| Foulborn Affinity | A Foulborn stash tab affinity: Ctrl + click sends Foulborn uniques to that tab |
| Gamble Prices by Character Level | Gold gambling priced by the current character's level |
| Gold Pickup Radius | Multiplies how far away gold is picked up by itself |
| Genesis Tree 3.27 | The Genesis Tree's 52 nerfed nodes at their 3.27 values, more points per sub-tree |
| Hide Phasing Visual | Phasing without its blue effect on the character; the buff icon stays |
| Ignore Attribute Requirements | Items and gems ask for no attributes; attributes keep their bonuses |
| Pack Scaling | Pack count, pack size, magic and rare monsters: multipliers and flat amounts |
| Passive Multiplier | Passive tree, Atlas tree, ascendancy, mastery and drawback multipliers, with matching tooltips |
| Retaliation Cooldown | Retaliation skills' cooldowns from 0% (none) to 500% |
| Roll Bias | Unique modifier values and armour base defences biased toward their best (or worst) end; 100 always rolls the max |
| Stash Limits | Gem and Flask tabs up to 255 rows, special tab stacks up to 65,535 |

Server changes apply when a setting is saved (the mod reloads). Client changes (tooltips, unlocked tiers, the Foulborn
tab setting, the Phasing visual, Auto-Level Gems' Shift+click) apply at the next game start.

It replaces the separate mods AutoLevelGems, CosmeticTiers, ExperienceMultiplier, FoulbornAffinity,
GambleCharacterLevel, Genesis327, PackScaling, PassiveMultiplier and StashLimits: uninstall those first.

## Installing

1. **Core patches.** The mod uses hooks LocalExile doesn't have yet; without every patch the mod does not compile.
   The patches in `core-patch/` are against upstream `main`. Close LocalExile first.

   - Source install (LocalExile-Dev), from the checkout:

     ```powershell
     Get-ChildItem 'D:\Games\LocalExile\My Mods\PyrosTweaks\core-patch\*.patch' | Sort-Object Name | ForEach-Object { git apply $_.FullName }
     ```

     ```powershell
     dotnet build GameServer.slnx
     ```

     Leave the changes uncommitted so Waypoint's update (`git pull --ff-only`) keeps working; reapply after an update
     if a patch conflicts. `gem-level-up-clicked-hook.patch` may already be applied (`git apply --check` tells).
   - Release install: `core-patch\install-core-patches.ps1 -LocalExile <install>`, after every LocalExile update.

2. **The mod**, either way:

   - Waypoint → Mods → add the repository `Pyrolyzed/localexile-pyros-tweaks` and install Pyro's Tweaks (it takes the
     latest release's zip).
   - Or build it yourself (`.\build.ps1`) and use Waypoint → Mods → **Install from folder** → `out\pyrostweaks`.
     Not `mods\pyrostweaks`: that's the source, and Waypoint refuses its `Client\` folder.

3. Start the game twice the first time. The first start builds the replaced client tables (cosmetic tiers, the
   Foulborn affinity, the Genesis Tree's tooltips, the Phasing visual, the masteries' tooltips) from your own client into
   `Client\Mods\.pyrostweaks\`; some show at once, the rest from the second start. That folder survives updating the
   mod, so after an update everything shows at the first start. No game data is shipped.

## Releasing

Bump the version in `mods/pyrostweaks/mod.json` and `mods.json`, run `.\build.ps1`, then publish a GitHub release
tagged `pyrostweaks-v<version>` with `out\pyrostweaks-<version>.zip` and its `.sha256`.

## Core patches

| Patch | Adds | For |
|---|---|---|
| `gem-level-up-clicked-hook` | `GameEvents.GemLevelUpClicked` | Auto-Level Gems |
| `genesis-tree-hooks` | `BreachGenesisTree.NodeStatsHook`, `PointsHook` | Genesis Tree |
| `gold-auto-loot-radius-hook` | `GameHooks.GoldAutoLootRadius` | Gold Pickup Radius |
| `item-roll-hooks` | `UniqueCatalog.ValueRollHook`, `ItemCatalog.DefenceRollHook` | Roll Bias |
| `pack-scale-hooks` | `GameHooks.AreaPackScale`, `AreaPackDensity` (LocalExile#2264) | Pack Scaling |
| `passive-multiplier-hooks` | `PassiveTree.StatsHook`, `MasteryStatsHook`, `AtlasPassives.StatsHook`, `ClusterJewelStats.AlsoGrantHook` | Passive Multiplier |
| `passive-stat-caps` | `StatCaps.Hook` | Passive Multiplier |
| `progression-hooks` | `AscendancyRules.AwardPointsHook`, `QuestStaticRewards.BookPointsHook`, `AtlasPointRules.PointsHook` | Experience Multiplier |
| `stash-league-layout` | a new league's stash copies Standard's tab layout; `AccountStash.UpgradeToPremium` | (general) |
| `stash-limit-hooks` | `GameEvents.StashStackLimit`, `StashTabGrid` | Stash Limits |
| `stash-tab-deposit` | `GameEvents.StashDepositTabs` | Foulborn Affinity |
| `used-currency-bits-hook` | `Game.UsedCurrencyBitsHook` | Cosmetic Tiers |

## License

Public domain, under the [Unlicense](LICENSE), except `core-patch/*.patch`: they change LocalExile's source, so they
stay under LocalExile's GPL-2.0 license.

Experience Multiplier's kill experience part, in [ExperienceMultiplier.cs](mods/pyrostweaks/Server/ExperienceMultiplier.cs),
comes from LocalExile-Mods' Fast Campaign, so that file stays under the Apache License 2.0
([LICENSE-APACHE](LICENSE-APACHE)).
