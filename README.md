# Pyro's Tweaks

Pyrolyzed's LocalExile tweaks in one mod. Each feature has its own section in Waypoint's settings, with an
**Enabled** switch and its own options. Every feature starts off, and every option starts at the game's own value,
so installing the mod changes nothing until you turn something on.

| Feature | What it does |
|---|---|
| Auto-Level Gems | Shift+click a gem's level-up arrow and it levels up by itself from then on; lock it to stop. `/autolevel [clear]` |
| Chain Proliferation | A proliferated ignite, chill, freeze or shock proliferates again (enemy 1 → 2 → 3...) |
| Cosmetic Tiers Unlocked | Every tier of every tiered cosmetic, and every Currency Orb Charge Effect |
| Experience Multiplier | Kill experience (`/xp_mult`), the penalties for being below or above an area's level, passive points per level, ascendancy points per Labyrinth, Book of Skill points, Atlas points |
| Fireball Return Explosion | A returning Fireball (Nimis) explodes where it hits and again at the end of its return, as before 3.21 |
| Foulborn Affinity | A Foulborn stash tab affinity: Ctrl + click sends Foulborn uniques to that tab |
| Gamble Prices by Character Level | Gold gambling priced by the current character's level |
| Gold Pickup Radius | Multiplies how far away gold is picked up by itself |
| Genesis Tree 3.27 | The Genesis Tree's 52 nerfed nodes at their 3.27 values, more points per sub-tree |
| Hide Phasing Visual | Phasing without its blue effect on the character; the buff icon stays |
| Ignore Attribute Requirements | Items and gems ask for no attributes; attributes keep their bonuses |
| Ignore Level Requirements | Items and gems ask for no character level (Foreknowledge's effect for everyone) |
| Item Quantity and Rarity | A flat amount and a multiplier for every area's item quantity and rarity, campaign and maps |
| League Level Gate | How many levels above a campaign area you may be and still find Mercenaries (the game: 10; the only mechanic LocalExile gates by level) |
| Map Reveal Radius | Multiplies how far around you the map is revealed, and how far away its icons show |
| More Loot | More maps, scarabs, divination cards, currency, gold and Atlas drops (maps and scarabs), multiplying with the maps' own |
| Pack Scaling | Pack count, pack size, magic and rare monsters: multipliers and flat amounts |
| Passive Multiplier | Passive tree, Atlas tree, Genesis Tree, ascendancy, mastery and drawback multipliers, with matching tooltips |
| 3.30 Rarity | Item rarity also makes currency, divination cards and uniques rarer ones, with an effect multiplier for each |
| Restored Nerfs | Switches for the Sentinel of Radiance before 3.24, the Elementalist's 100% golem buff effect, the Trickster's 3.25 strength and a double-Foulborn Berek's Respite |
| Retaliation Cooldown | Retaliation skills' cooldowns from 0% (none) to 500% |
| Roll Bias | Unique modifier values and armour base defences biased toward their best (or worst) end; 100 always rolls the max |
| Shotgunning | Every projectile of your skills can hit the same enemy (Volley, GMP...), impact explosions included |
| Stash Limits | Gem and Flask tabs up to 255 rows, special tab stacks up to 65,535 |
| Trigger Cooldowns | Cooldown multipliers for each trigger support gem (CoC, CWC's interval, CwDT, Spellslinger...) and one for all item triggers (Mjolner, Cospri's, Poet's Pen...) |
| Voices Passives | The weights of a Voices' 1, 3, 5 or 7 added passives |

Server changes apply when a setting is saved (the mod reloads). Client changes (tooltips, unlocked tiers, the Foulborn
tab setting, the Phasing visual, Auto-Level Gems' Shift+click, Map Reveal Radius) apply at the next game start.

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
     if a patch conflicts. `gem-level-up-clicked-hook.patch`, and `requirement-level-hook.patch` (also shipped by
     Foreknowledge), may already be applied (`git apply --check` tells).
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
| `foulborn-retired-hook` | `MutatedUniqueCatalog.AllowRetiredHook` | Restored Nerfs |
| `gem-level-up-clicked-hook` | `GameEvents.GemLevelUpClicked` | Auto-Level Gems |
| `genesis-tree-hooks` | `BreachGenesisTree.NodeStatsHook`, `PointsHook` | Genesis Tree |
| `gold-auto-loot-radius-hook` | `GameHooks.GoldAutoLootRadius` | Gold Pickup Radius |
| `ground-item-view-hook` | `Game.GroundItemViewCellsHook` | Map Reveal Radius |
| `item-roll-hooks` | `UniqueCatalog.ValueRollHook`, `ItemCatalog.DefenceRollHook` | Roll Bias |
| `level-penalty-hook` | `Progression.LevelDifferencePenaltyHook` | Experience Multiplier |
| `loot-hooks` | `GameHooks.AreaQuantityRarity`, `DropWeights.CurrencyMore`, `ItemDrops.TierPicksHook` | Item Quantity and Rarity, More Loot, 3.30 Rarity |
| `pack-scale-hooks` | `GameHooks.AreaPackScale`, `AreaPackDensity` (LocalExile#2264) | Pack Scaling |
| `passive-multiplier-hooks` | `PassiveTree.StatsHook`, `MasteryStatsHook`, `AtlasPassives.StatsHook`, `ClusterJewelStats.AlsoGrantHook` | Passive Multiplier |
| `passive-stat-caps` | `StatCaps.Hook` | Passive Multiplier |
| `progression-hooks` | `AscendancyRules.AwardPointsHook`, `QuestStaticRewards.BookPointsHook`, `AtlasPointRules.PointsHook` | Experience Multiplier |
| `skill-combat-hooks` | `SkillCatalog.CooldownHook`, `UniqueCatalog.RollWeightHook`, `MonsterIgnites`/`MonsterElementalAilments.ProliferatedCopiesSpread`, `GatewayProjectileSkillProfiles.ResolvedHook` | Trigger Cooldowns, Voices Passives, Chain Proliferation, Shotgunning, Fireball Return Explosion |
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
