<h1 align="center">
    Outward Enemies Levels
</h1>
<br/>
<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Enemies-Levels/refs/heads/main/Public/icon.png" alt="Outward Enemies Levels icon"/>
</div>

<div align="center">
	<a href="https://thunderstore.io/c/outward/p/GymMed/Enemies_Levels/">
		<img src="https://img.shields.io/thunderstore/dt/GymMed/Enemies_Levels" alt="Thunderstore Downloads">
	</a>
	<a href="https://github.com/GymMed/Outward-Enemies-Levels/releases/latest">
		<img src="https://img.shields.io/thunderstore/v/GymMed/Enemies_Levels" alt="Thunderstore Version">
	</a>
	<a href="https://github.com/GymMed/Outward-Mods-Communicator/releases/latest">
		<img src="https://img.shields.io/badge/Mods_Communicator-v1.2.0-D4BD00" alt="Mods Communicator">
	</a>
	<a href="https://thunderstore.io/c/outward/p/GymMed/Loot_Manager/">
		<img src="https://img.shields.io/badge/Loot_Manager-optional_v0.1.0-7A5CFF" alt="Loot Manager (optional)">
	</a>
</div>

Elemental winds sweep through Aurai.

This mod brings enemy levels to Outward - not just bigger numbers, but creatures that have adapted to the wilds. Some beasts grow larger and harsher, carrying elemental affinities that change how they fight. Others appear weakened, broken by the road, and far less dangerous than their kin. Every encounter can feel familiar... until it doesn't.

<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Enemies-Levels/refs/heads/main/preview/images/xfog_hyena.png" alt="A leveled hyena showing increased size"/>
  <p><em>A stronger beast may tower over what you remember.</em></p>
</div>

## What changes in your journey

- **Stars mean danger (or relief)**: enemies can appear with positive levels (stronger) or negative levels (weaker).
- **Elemental adaptations**: stronger enemies can take on an element, changing their presence, damage feel, and status pressure.
- **The world remembers**: once a creature's level is set, it stays tied to that character and scene (saved by this mod). If the area/game resets and respawns enemies, newly spawned enemies may roll new levels.
- **Weaker foes are not harmless**: under-leveled enemies are weaker overall, but they still carry an element identity (weakness, tint, and remap can still apply).
- **Optional loot twists**: when [OutwardLootManager](https://thunderstore.io/c/outward/p/GymMed/Loot_Manager/) is installed, leveled enemies can influence loot drops.

<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Enemies-Levels/refs/heads/main/preview/images/xfrostAndEthereal.png" alt="Enemies adapted to frost and ethereal elements"/>
  <p><em>Elemental winds can reshape old threats into something new.</em></p>
</div>

<details>
	<summary>The story behind the stars (how leveling works)</summary>

- Each eligible enemy can roll a level from your configured min/max range.
- **Positive levels** make an enemy stronger and give it an elemental identity (Physical, Ethereal, Decay, Electric, Frost, or Fire).
- **Negative levels** make an enemy weaker overall and show a dark/broken star look. They still keep an element type, so element tint and element-based stat/status-remap behavior can apply, but they do not receive positive bonuses.
- Levels are saved per player character and per scene by this mod, then reapplied when you return. If the area resets and the game respawns enemies, respawned/new enemies may be rolled again depending on the spawn.

</details>

<details>
	<summary>When an enemy adapts (stats, visuals, status remap)</summary>

- **Stats**: health, impact resistance, damage, protection, and resistances scale by level (all configurable). Negative levels get weakened outcomes (penalties/weakness), while positive levels gain growth bonuses.
- **Visuals**: leveled enemies (positive or negative) can scale in size and gain element tint; negative levels use a dark/broken star look.
- **Status remap**: leveled enemies with an eligible element can have status effects remapped safely by category (DoT ↔ DoT, Hex ↔ Hex). If no safe target exists, the original status stays.
- **Skill/FX visuals**: tint refresh also catches visuals that appear when far-away enemies become active.

<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Enemies-Levels/refs/heads/main/preview/images/xHorrorlvl3.png" alt="A level 3 horror enemy"/>
  <p><em>A familiar horror, remade by the wind.</em></p>
</div>

</details>

<details>
	<summary>Loot on the wind (optional OutwardLootManager integration)</summary>

If [OutwardLootManager](https://thunderstore.io/c/outward/p/GymMed/Loot_Manager/) is installed and loot integration is enabled, Enemies Levels publishes loot rules for leveled enemies:

- **Under-leveled enemies**: can lose part of their original loot (chance-budget removal, capped so some drops remain).
- **Leveled enemies**: can gain bonus drops (element-related materials and configurable legacy rewards).
- Rules are synced on scene load and level changes, and cleaned up when levels are reset/removed.

If Loot Manager is not installed, the rest of the mod works normally.

</details>

<details>
	<summary>Configuration (tune the winds)</summary>

Each section below shows the BepInEx config key, default value, and what it does.

<details>
	<summary>Levels</summary>

| Setting | Default | Description |
|---|---:|---|
| `MinLevel` | `-5` | Minimum enemy level (negative = weaker/shrunk, positive = stronger/growth). |
| `MaxLevel` | `5` | Maximum enemy level. |
| `ShrinkChancePercent` | `35` | When a level is rolled, chance (0-100) the level is negative (weaker) instead of growth. |
| `ExcludeSideLoaderCharacters` | `true` | Exclude SideLoader `SL_Character` template-spawned characters from enemy level assignment. |

</details>

<details>
	<summary>Spawn Chance</summary>

| Setting | Default | Description |
|---|---:|---|
| `BaseStarChancePercent` | `10` | Base chance for 1 star at day 0 (10%). Each additional star divides chance by 2 (1 star = 10%, 2 stars = 5%, 3 stars = 2.5%). |
| `ChanceGrowthWindowDays` | `70` | In-game days over which star chance ramps up to maximum. After this window, chance stays at max. |
| `ChanceGrowthPerWeekPercent` | `7` | Extra percentage points added to 1-star chance per in-game week until the growth window is reached. |

</details>

<details>
	<summary>Stats</summary>

| Setting | Default | Description |
|---|---:|---|
| `HealthPercentPerLevel` | `50` | Max health change per star level (%). Growth adds, shrink subtracts. |
| `MaxHealthReductionPercent` | `75` | Max total health reduction for under-leveled enemies (%). |
| `MinHealthFlat` | `75` | Flat minimum max-health floor for under-leveled enemies. |
| `ImpactResistancePerLevel` | `10` | Impact resistance (stability) change per star level. |
| `MaxStabilityReduction` | `15` | Max total stability/impact resistance reduction for under-leveled enemies. |
| `DamagePerLevel` | `1` | Damage bonus per growth star (raw points, element stat). |
| `DamagePerLevelShrink` | `0.1` | Damage penalty per shrink star (raw points). |
| `DamageProtectionPerLevel` | `1` | Protection/defense change per star level for the enemy element. |
| `DamageResistancePerLevel` | `7` | Resistance change per star level for the enemy element (percentage points). |
| `OppositeDamageResistancePerLevel` | `3.5` | Resistance penalty per level applied to the opposite element. |
| `NeutralResistanceTowardCapPerLevel` | `0` | Per-level move of neutral resistances (below cap) toward `NeutralResistanceCap`. |
| `NeutralResistanceCap` | `0` | Target cap for neutral resistance normalization. |
| `MaxDefenseReduction` | `35` | Max total defense/resistance reduction for under-leveled enemies. |
| `OppositeDefensePenaltyRatio` | `0.5` | Opposite-element defense penalty ratio relative to main element bonus. |

</details>

<details>
	<summary>Visuals</summary>

| Setting | Default | Description |
|---|---:|---|
| `ScalePerLevel` | `0.1` | Visual size increase per absolute star level (0.1 = +10%). Never shrinks model size. |
| `ScaleCharacterController` | `false` | Also scale CharacterController (height/radius/center/step offset). Off by default for stability. |
| `EnableTint` | `true` | Enable element tinting on enemy visuals and level stars. |
| `TintIntensityPerLevel` | `0.35` | Tint strength per absolute star level. |
| `StarAlignment` | `Center` | Star alignment on enemy health bar (`Left`, `Center`, `Right`). |
| `StarVerticalOffset` | `6` | Vertical offset for stars above the health bar. |
| `DeepTintScan` | `false` | Deep material scan (slower). Use only if some visuals are not tinted. |

</details>

<details>
	<summary>Status Effects</summary>

| Setting | Default | Description |
|---|---:|---|
| `ScaleStatusBuildupByLevel` | `true` | Scale status effect buildup inflicted by leveled enemies. |
| `StatusBuildupPercentPerLevel` | `25` | Buildup change per star level (%). |
| `RemapElementalStatuses` | `true` | Remap elemental statuses to the enemy's assigned element when a safe same-family match exists. |
| `DoTComboRequiredBuildupMultiplier` | `0.5` | Frost/Electric DoT combo: buildup multiplier for required `Burning`. |
| `DoTComboMainBuildupMultiplier` | `0.5` | Frost/Electric DoT combo: buildup multiplier for main `Blaze`/`HolyBlaze`. |

</details>

<details>
	<summary>Live Update</summary>

| Setting | Default | Description |
|---|---:|---|
| `AutoApplyConfigChanges` | `true` | Automatically reapply changed settings to active enemies after a short delay. |
| `ConfigApplyDelaySeconds` | `0.75` | Delay before auto-applying config changes (debounce). |
| `ApplyConfigNowKey` | `F10` | Hotkey to reapply current config to active leveled enemies. |
| `ResetAndRerollNowKey` | `F11` | Hotkey to clear saved/applied levels for current character scene and reroll. |

</details>

<details>
	<summary>Loot Integration</summary>

| Setting | Default | Description |
|---|---:|---|
| `EnableLootIntegration` | `true` | Publish loot add/remove rules to OutwardLootManager (requires Loot Manager installed). |
| `EnableUnderlevelDropRemoval` | `true` | Remove some original drops for under-leveled enemies. |
| `UnderlevelRemovalPerStarPercent` | `10` | Removal budget per underlevel star (%). |
| `UnderlevelRemovalMaxPercent` | `90` | Max removal budget (always leaves some drops). |
| `EnableGrowthBonusDrops` | `true` | Add bonus drops for leveled enemies. |
| `Lvl1IncenseChancePercent` | `5` | Lvl1+ chance for incense (element-relative). |
| `Lvl1ElementalParticleChancePercent` | `5` | Lvl1+ chance for elemental particle (enemy element). |
| `Lvl1EnchantmentTableChancePercent` | `1` | Lvl1+ chance for enchantment table. |
| `Lvl1PillarChancePercent` | `3` | Lvl1+ chance for pillar. |
| `Lvl1RootsChancePercent` | `3` | Lvl1+ chance for Dreamer's Root. |
| `Lvl1TourmalineChancePercent` | `5` | Lvl1+ chance for Tourmaline. |
| `Lvl1PurifyingQuartzChancePercent` | `5` | Lvl1+ chance for Purifying Quartz. |
| `Lvl1PillarMinCount` / `Lvl1PillarMaxCount` | `1` / `2` | Pillar count range. |
| `Lvl1RootsMinCount` / `Lvl1RootsMaxCount` | `1` / `2` | Dreamer's Root count range. |
| `Lvl1IncenseMinCount` / `Lvl1IncenseMaxCount` | `1` / `2` | Incense count range. |
| `Lvl2BonusChanceMultiplier` | `1.5` | Multiplier for lvl1 bonus chances at level 2+ (+50%). |
| `ExtraLevelBonusChancePercent` | `5` | Extra bonus chance per level above 5. |
| `EnableLegacyDrops` | `true` | Enable legacy drops for level 3+ enemies. |
| `LegacyChanceLvl3Percent` | `10` | Legacy chance at level 3. |
| `LegacyChanceLvl4Percent` | `15` | Legacy chance at level 4. |
| `LegacyChanceLvl5Percent` | `20` | Legacy chance at level 5. |
| `LegacyChancePerExtraLevelPercent` | `5` | Extra legacy chance per level above 5. |
| `LegacyEasyMaxSilverValue` | `100` | Cheap-legacy silver cap used by legacy cap rule (lvl3 and lvl4+ non-switching enemies). |

</details>

<details>
	<summary>Events</summary>

| Setting | Default | Description |
|---|---:|---|
| `EnableLevelUpEvent` | `true` | Enable hourly chance to increase an existing enemy's level. |
| `LevelUpEventChancePerCyclePercent` | `3` | Chance per cycle (%) for the hourly level-up event. |

</details>

<details>
	<summary>Diagnostics</summary>

| Setting | Default | Description |
|---|---:|---|
| `VerboseLogging` | `false` | Detailed logs for level rolls/apply decisions and integration diagnostics. |

</details>

Dependencies: [Mods Communicator](https://github.com/GymMed/Outward-Mods-Communicator), [SideLoader](https://thunderstore.io/c/outward/p/sinai-dev/SideLoader/). Optional: [Loot Manager](https://thunderstore.io/c/outward/p/GymMed/Loot_Manager/).

</details>

<details>
	<summary>Saved data</summary>

- Enemy levels: `BepInEx/config/gymmed.Mods_Communicator/Enemies_Levels/Saves/<CharacterUID>/<SceneName>.xml`
- Diagnostics report: `BepInEx/config/gymmed.Mods_Communicator/Enemies_Levels/Diagnostics/StatusEffects_Report.txt`

</details>

## Events

Enemies Levels talks through [Outward Mods Communicator](https://github.com/GymMed/Outward-Mods-Communicator). Other mods can command it or listen to what happened.

<details>
	<summary>Subscribe (incoming commands)</summary>

Mod namespace (listener): <code>gymmed.outward_enemies_levels_*</code>

<details>
	<summary>EnemiesLevels@ResetLevels</summary>

Resets saved/applied enemy levels for the current character scene and optionally rerolls active enemies.

| Parameter | Type | Description |
|---|---|---|
| `callerGUID` | string | Optional caller mod GUID. |
| `sceneName` | string | Optional scene name. Empty/null means current scene. |
| `reroll` | bool | Reroll active enemies after clear (default `true`). |
| `applyToActive` | bool | Apply operation to active scene enemies (default `true`). |
| `reason` | string | Optional reason for logs/events. |

<details>
	<summary>Example</summary>
<pre><code>using OutwardModsCommunicator;
using OutwardModsCommunicator.EventBus;
...
var payload = new EventPayload
{
    ["callerGUID"] = "mymod.guid",
    ["sceneName"] = "",      // current scene
    ["reroll"] = true,
    ["applyToActive"] = true,
    ["reason"] = "manual reset"
};
EventBus.Publish("gymmed.outward_enemies_levels_*", "EnemiesLevels@ResetLevels", payload);</code></pre>
</details>
</details>

<details>
	<summary>EnemiesLevels@SetEnemyLevel</summary>

Sets or rerolls a level for a specific enemy UID (and optionally persists/applies immediately).

| Parameter | Type | Description |
|---|---|---|
| `callerGUID` | string | Optional caller mod GUID. |
| `enemyUid` | string | Target enemy UID (required). |
| `sceneName` | string | Optional scene name. Empty/null means current scene. |
| `level` | int | Fixed level to apply. |
| `random` | bool | If `true`, pick a random level. |
| `minLevel` | int | Optional min level for random rolls. |
| `maxLevel` | int | Optional max level for random rolls. |
| `elementType` | int | Optional `DamageType.Types` value. |
| `persist` | bool | Persist applied level to save (default `true`). |
| `applyNow` | bool | Apply immediately to active enemies (default `true`). |
| `reason` | string | Optional reason for logs/events. |

<details>
	<summary>Example (fixed level)</summary>
<pre><code>using OutwardModsCommunicator;
using OutwardModsCommunicator.EventBus;
...
var payload = new EventPayload
{
    ["callerGUID"] = "mymod.guid",
    ["enemyUid"] = "enemy_uid_here",
    ["level"] = 3,
    ["persist"] = true,
    ["applyNow"] = true,
    ["reason"] = "debug set"
};
EventBus.Publish("gymmed.outward_enemies_levels_*", "EnemiesLevels@SetEnemyLevel", payload);</code></pre>
</details>

<details>
	<summary>Example (random level)</summary>
<pre><code>using OutwardModsCommunicator;
using OutwardModsCommunicator.EventBus;
...
var payload = new EventPayload
{
    ["callerGUID"] = "mymod.guid",
    ["enemyUid"] = "enemy_uid_here",
    ["random"] = true,
    ["minLevel"] = -2,
    ["maxLevel"] = 5,
    ["persist"] = true,
    ["applyNow"] = true
};
EventBus.Publish("gymmed.outward_enemies_levels_*", "EnemiesLevels@SetEnemyLevel", payload);</code></pre>
</details>
</details>
</details>

<details>
	<summary>Publish (outgoing notifications)</summary>

Mod namespace (publisher): <code>gymmed.outward_enemies_levels</code>

<details>
	<summary>EnemiesLevels@LevelsReset</summary>

Published after enemy levels were reset/rerolled.

| Parameter | Type | Description |
|---|---|---|
| `callerGUID` | string | Caller mod GUID (when available). |
| `sceneName` | string | Scene name. |
| `reason` | string | Reason string. |

</details>

<details>
	<summary>EnemiesLevels@LevelApplied</summary>

Published after a level was applied to an enemy.

| Parameter | Type | Description |
|---|---|---|
| `callerGUID` | string | Caller mod GUID (when available). |
| `enemyUid` | string | Enemy UID. |
| `sceneName` | string | Scene name. |
| `level` | int | Applied level. |
| `elementType` | int | Applied `DamageType.Types` value. |
| `reason` | string | Reason string. |

</details>

<details>
	<summary>Subscribe example</summary>
<pre><code>using OutwardModsCommunicator;
using OutwardModsCommunicator.EventBus;
...
void Awake()
{
    EventBus.Subscribe("gymmed.outward_enemies_levels", "EnemiesLevels@LevelApplied", OnEnemyLevelApplied);
}

void OnEnemyLevelApplied(EventPayload payload)
{
    if (payload == null) return;
    string uid = payload.Get&lt;string&gt;("enemyUid", null);
    int level = payload.Get&lt;int&gt;("level", 0);
    // Your code...
}</code></pre>
</details>
</details>

### If you liked the mod, leave a star on [GitHub](https://github.com/GymMed/Outward-Enemies-Levels) - it's free!
