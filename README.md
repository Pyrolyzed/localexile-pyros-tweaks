# Pyro's Tweaks

English | [简体中文](README.zh-Hans.md)

Pyrolyzed's LocalExile tweaks in one mod. Each feature has its own section in Waypoint's settings, with an
**Enabled** switch and its own options. Every feature starts off, and every option starts at the game's own value,
so installing the mod changes nothing until you turn something on. The settings and what the mod says in game are in
English or Simplified Chinese: pick it under **Language** with LocalExile running, save, and open the settings again.

It comes as two mods; install one of them:

| Mod in Waypoint | Core patches | Features |
|---|---|---|
| **Pyro's Tweaks** | none | all below, except the ones marked *Core Patch* |
| **Pyro's Tweaks Core Patch** | four | all |

Both need LocalExile `main` with LocalExile#2549 (merged 2026-12-22), or a release after 0.9.1.

| Feature | What it does |
|---|---|
| Auto-Level Gems | Shift+click a gem's level-up arrow and it levels up by itself from then on; lock it to stop. `/autolevel [clear]` |
| Chain Proliferation | A proliferated ignite, chill, freeze or shock proliferates again (enemy 1 → 2 → 3...) |
| Cosmetic Tiers Unlocked | Every tier of every tiered cosmetic, and every Currency Orb Charge Effect |
| Experience Multiplier | Kill experience (`/xp_mult`), the penalties for being below or above an area's level, passive points per level, ascendancy points per Labyrinth, Book of Skill points, Atlas points |
| Fireball Return Explosion | A returning Fireball (Nimis) explodes where it hits and again at the end of its return, as before 3.21 |
| Foulborn Affinity | A Foulborn stash tab affinity: Ctrl + click sends Foulborn uniques to that tab |
| Gamble Prices by Character Level | Gold gambling priced by the current character's level |
| Gambling (*Core Patch*) | Multipliers for how often a gambled item is magic, rare or unique, and biases toward higher (or lower) base types, modifier tiers and values, within your level |
| Gem Picker (*Core Patch*) | Transfiguring a gem at the Divine Font opens a window with every transfigured gem of its colour, and it becomes the one you pick. For both the "same gem" and the "same colour" craft. Needs DirectX 12 or Vulkan; without them the font works as usual |
| Gold Pickup Radius | Multiplies how far away gold is picked up by itself |
| Genesis Tree 3.27 | The Genesis Tree's 52 nerfed nodes at their 3.27 values, more points per sub-tree |
| Hide Phasing Visual | Phasing without its blue effect on the character; the buff icon stays |
| Hiveblood (*Core Patch*) | Multiplies the Hiveblood you gain and how much you can hold (100,000) |
| Ignore Attribute Requirements | Items and gems ask for no attributes; attributes keep their bonuses |
| Ignore Level Requirements | Items and gems ask for no character level (Foreknowledge's effect for everyone) |
| Item Quantity and Rarity | A flat amount and a multiplier for every area's item quantity and rarity, campaign and maps |
| Jewel Radius (*Core Patch*) | Other sizes for the Small, Medium and Large radius of passive tree jewels (the game: 800, 1200, 1500; at most 2400). Thread of Hope's rings stay |
| Kingsmarch Mapping (*Core Patch*) | Multiplies the currency, scarabs, maps, equipment and uniques your mappers bring back |
| Kingsmarch Shipping | Multiplies the currency, tattoos and runegrafts, equipment and uniques your shipments bring back |
| League Level Gate | How many levels above a campaign area you may be and still find Mercenaries (the game: 10; the only mechanic LocalExile gates by level) |
| Map Reveal Radius | Multiplies how far around you the map is revealed, and how far away its icons show |
| Modifier Bias (*Core Patch*) | Biases modifier tiers and values toward the best (or worst), each on its own: Divine, Blessed, Exalted, Regal and Augmentation Orbs, the crafting bench, drops, and all other crafting |
| Monster Multipliers (*Core Patch*) | Every hostile monster's damage, life and energy shield, attack and cast speed, resistances, evasion and armour: normal, magic, rare, unique and bosses |
| More Loot | More maps, scarabs, divination cards, currency, gold and Atlas drops (maps and scarabs), multiplying with the maps' own |
| Pack Scaling | Pack count, pack size, magic and rare monsters: multipliers and flat amounts |
| Passive Multiplier | Passive tree, Atlas tree, Genesis Tree, ascendancy, mastery and drawback multipliers, with matching tooltips |
| 3.30 Rarity | Item rarity also makes currency, divination cards and uniques rarer ones, with an effect multiplier for each |
| Restored Nerfs | Switches for the Sentinel of Radiance before 3.24, the Elementalist's 100% golem buff effect, the Trickster's 3.25 strength and a double-Foulborn Berek's Respite |
| Retaliation Cooldown | Retaliation skills' cooldowns from 0% (none) to 500% |
| Roll Bias | Unique modifier values and armour base defences biased toward their best (or worst) end; 100 always rolls the max |
| Scarab Power (*Core Patch*) | Multiplies the amounts and chances of the scarabs used with a map |
| Shotgunning | Every projectile of your skills can hit the same enemy (Volley, GMP...), impact explosions included |
| Socket Bias (*Core Patch*) | Biases how many sockets, links and coloured sockets new items get, and what Jeweller's, Fusing and Chromatic Orbs give. No roll gets likelier to pass the item level's socket limit |
| Stash Limits | Gem and Flask tabs up to 255 rows, special tab stacks up to 65,535 |
| Trigger Cooldowns | Cooldown multipliers for each trigger support gem (CoC, CWC's interval, CwDT, Spellslinger...) and one for all item triggers (Mjolner, Cospri's, Poet's Pen...) |
| Voices Passives | The weights of a Voices' 1, 3, 5 or 7 added passives |

Server changes apply when a setting is saved (the mod reloads). Client changes (tooltips, unlocked tiers, the Foulborn
tab setting, the Phasing visual, Auto-Level Gems' Shift+click, Map Reveal Radius, Jewel Radius' tooltips and circles)
apply at the next game start.

Good to know:

- **Kingsmarch**: the reward window shows a limited number of rewards. The rest stays stored: take some and open it again.
  Shipping also has LocalExile's own `shippingRewardMultiplier` setting; the two multiply.
- **Modifier Bias and Roll Bias**: while Roll Bias' setting for unique modifiers is not 0, it decides unique items' values.
- **Jewel Radius**: one size can come out one smaller than you set, because the client tells sizes apart by their number.

It replaces the separate mods AutoLevelGems, CosmeticTiers, ExperienceMultiplier, FoulbornAffinity,
GambleCharacterLevel, Genesis327, PackScaling, PassiveMultiplier and StashLimits: uninstall those first.

## Installing

1. **Core patches**, for Pyro's Tweaks Core Patch only; without them it does not compile. Close LocalExile first.

   - Source install, from the checkout:

     ```powershell
     Get-ChildItem 'D:\Games\LocalExile\My Mods\PyrosTweaks\core-patch\monster-*.patch' | ForEach-Object { git apply $_.FullName }
     ```

     ```powershell
     git apply 'D:\Games\LocalExile\My Mods\PyrosTweaks\core-patch\item-roll-hooks-2.patch'
     ```

     ```powershell
     git apply 'D:\Games\LocalExile\My Mods\PyrosTweaks\core-patch\socket-roll-hooks.patch'
     ```

     ```powershell
     dotnet build GameServer.slnx
     ```

     Leave the changes uncommitted so Waypoint's update (`git pull --ff-only`) keeps working; reapply after an update
     if a patch conflicts.
   - Release install (after 0.9.1): `core-patch\install-core-patches.ps1 -LocalExile <install>`, after every LocalExile update.

2. **The mod**, either way:

   - Waypoint → Mods → add the repository `Pyrolyzed/localexile-pyros-tweaks` and install Pyro's Tweaks or
     Pyro's Tweaks Core Patch (it takes the latest release's zip).
   - Or build it yourself (`.\build.ps1`) and use Waypoint → Mods → **Install from folder** → `out\pyrostweaks`
     or `out\pyrostweaks-core-patch`. Not the folders in `mods\`: those are the source.

3. Start the game twice the first time. The first start builds the replaced client tables (cosmetic tiers, the
   Foulborn affinity, the Genesis Tree's tooltips, the Phasing visual, the masteries' tooltips) from your own client into
   `Client\Mods\.<mod id>\`; some show at once, the rest from the second start. That folder survives updating the
   mod, so after an update everything shows at the first start. No game data is shipped.

**Switching to the other one:** uninstall the first. Settings are kept per mod; to take them along, copy
`data\mods\pyrostweaks.json` to `data\mods\pyrostweaks-core-patch.json` (or back) while LocalExile is closed.

## Releasing

Bump the version in the mod's `mod.json` (`mods/pyrostweaks` or `mods/pyrostweaks-core-patch`) and in `mods.json`, run
`.\build.ps1`, then publish a GitHub release tagged `<id>-v<version>` with `out\<id>-<version>.zip` and its `.sha256`.

## Core patches

| Patch | Adds | For |
|---|---|---|
| `item-roll-hooks-2` | `ItemRollScope` (`ValueHook`, `AffixHook`), `GameEvents.GambleRolls`, `RadiusJewelCatalogue.RadiusHook`, `Item.SentModsOf`, `GameHooks.GemTransfiguration`, the `settlers_mapping` reward pool | Gambling, Modifier Bias, Jewel Radius, Gem Picker, Kingsmarch Mapping |
| `monster-ground-damage` | Boss fights' own ground and beam damage follows `MonsterScaling.Damage` | Monster Multipliers |
| `monster-scarab-hiveblood-hooks` | `GameHooks.MonsterStatsComposed`, `MonsterScaling`, `MapRunCatalog.ScarabStatHook`, `BreachHiveblood.GainHook`, `CapacityHook` | Monster Multipliers, Scarab Power, Hiveblood |
| `socket-roll-hooks` | `SocketRolls` (`WeightsHook`, `NonWhiteHook`) | Socket Bias |
| `stash-league-layout` | a new league's stash copies Standard's tab layout; `AccountStash.UpgradeToPremium` | (optional, no feature needs it) |

`core-patch/merged/` has the patches of earlier versions, whose hooks are in LocalExile now.

## License

Public domain, under the [Unlicense](LICENSE), except the patches in `core-patch/`: they change LocalExile's source, so they
stay under LocalExile's GPL-2.0 license.

Experience Multiplier's kill experience part, in [ExperienceMultiplier.cs](mods/pyrostweaks/Server/ExperienceMultiplier.cs),
comes from LocalExile-Mods' Fast Campaign, so that file stays under the Apache License 2.0
([LICENSE-APACHE](LICENSE-APACHE)).
