# Hookfall – Defaults and deviations

Values the GDD does not give, picked by Claude on 2026-11-07 when building Weeks 9–13 (see Docs/PromptLog.md #16–20). Every value is a serialized field you can change in the Inspector; the script is named in brackets. Playtests in Weeks 12–13 should tune them.

## Values the GDD leaves open

### Hook, movement, camera
| Value | Default | Where |
| --- | --- | --- |
| Rope length after attach | 85% of distance (GDD: 15% reel-in; the skeleton used 80%) | GrappleHook |
| Rope minimum length | 25% of distance | GrappleHook |
| Base health regen | 1 HP/s from the start of a run (0 until 2026-11-08); each Health regen pick adds 0.5 HP/s | PlayerStats |
| Movement soft cap | Bonuses count fully up to +100%; above that each pick counts 25% | PlayerStats |
| Camera | Orbit radius 8 m, target offset 1.6 m, pitch −80° to 80° (−40° to 75° until 2026-11-08), damping 0.1 | Player Camera (Cinemachine) |
| Camera collision | Cinemachine Deoccluder against the World layer (islands, tower, props): pulls the camera towards the Warden, camera radius 0.45 m, at least 0.6 m from the target, 0.35 s return | Player Camera |

### Pickups and level-up
| Value | Default | Where |
| --- | --- | --- |
| Gem size | XP ≥ 3 medium gem, XP ≥ 5 large gem | PickupSpawner |
| Magnet | 80 m/s² pull once inside the pickup radius, collected within 1.2 m | Pickup |
| Pickup lifetime | 90 s, then it disappears | Pickup |
| Level-up cards | 3 cards drawn evenly from the 11 stats and every owned item below level 5 | LevelUpSystem |

### Chests and the tower cache
| Value | Default | Where |
| --- | --- | --- |
| First chest | 15 s into the stage, then every 30 s, up to 7 at once (GDD: 20 s, every 45 s, 3 at once; 4 at once after the map doubled; more on 2026-11-09 because chests were hard to find on the doubled map) | ChestSpawner |
| Chest islands | An island at least 5 m wide that is not the tower, a large island or a boss island; a new chest goes on one 30-170 m from the Warden when one is free, otherwise anywhere (anywhere until 2026-11-09) | ChestSpawner |
| Chest reach | E opens a chest within 7 m, standing or flying (3 m and on the ground only until 2026-11-08) | Chest |
| Luck | Multiplies the Rare and Epic weights | ChestSpawner.Roll |
| Rarity effect | Rarer chests offer rarer items, never more levels: new items of the chest's rarity first, then lower rarities; owned items gain +1 level; stats fill what is left (levels per rarity until 2026-11-08) | CombatSystem.RollChest |
| Chest rarity weights | Common 60, Rare 28, Epic 10, Legendary 2; Luck multiplies all but Common. Tower cache: Rare 45, Epic 40, Legendary 15 | ChestSpawner, TowerCache |
| Item slots | 6 attack items and 6 passives | CombatSystem |
| Attack item rarity | Common: Orbit Blades, Shard Burst. Rare: Homing Sparks, Ram Strike. Epic: Arc Laser, Storm Aura. Legendary: Tether Coil | ItemPrefabs |
| Common passives (stat charms, per level) | Heart Locket +20 max health; Iron Hide +1 armor; Gale Feather +10% max flight speed and +8% walk speed; Lodestone +25% pickup radius; Mending Moss +0.5 HP/s; Sage's Lens +10% XP | ItemPrefabs, StatCharm |
| Rare passives | Whetstone +10% damage; Quick Draw +16% attack speed; Lucky Coin +20% luck (per level); Vampire Fang 2% lifesteal per level; Soul Harvest 0.6 HP per kill per level; Hunter's Eye 6% crit chance per level (×2 damage); Thorn Mail 15 damage per level back to enemies within 5 m when hit in flight | Items/ |
| Epic passives | Ward Shell blocks one hit, recharges in 12 s (−1.5 s per level); Wind Sigil refills the double jump and dash in the air every 10 s (−1.25 s per level); Berserker Blood +20% damage per level below half health | Items/ |
| Legendary passives | Phoenix Feather revives at zero health with 40% (+10% per level) health, recharges in 150 s (−20 s per level), not against the abyss; Heartstone Core pulses every 7 s (−0.75 s per level) in flight: 40 damage (+50% per level) within 10 m and heals 4% max health | Items/ |
| Chest choice | 3 different choices of the rolled rarity (single random item until 2026-11-08): new items while a slot is free, levels for owned items that are not maxed; the game pauses until one is picked | CombatSystem.RollChest, ChestResultUI |
| Everything maxed | The 3 choices become stats, each given once per level the chest would have given | CombatSystem |
| Tower cache | Open within 3 m; progress drains at half speed while you are away | TowerCache |
| Low gravity | A vertical cylinder of radius 40 m around the tower | GravityZone |
| Sky features (2026-11-08) | Per run, fewer when the layout has no room: 8 updrafts, 4 air channels, 12 refill crystals, 10 hook anchors | SkyFeatures |
| Updraft | Radius 5 m, 32 m/s² up (about 14 net of air gravity), rising at most 16 m/s, fading over the top 6 m; half beside island rims (28 m below to 6 m above the top), half between islands | SkyFeatures, Updraft |
| Air channel | Radius 3.5 m, 38 m/s, between rims 40–120 m apart, 3 m above the start island; carries the Warden's weight while inside | SkyFeatures, AirChannel |
| Refill crystal | Touch within 2.5 m in flight: refills the double jump and dash if either was spent; back after 8 s | SkyFeatures, RefillCrystal |
| Hook anchor | A floating rock (PF_Rock_1 ×1.6) 5–15 m above the higher of two islands 30–110 m apart, at least 20 m from other features | SkyFeatures, HookAnchor |

### Enemies and difficulty
| Value | Default | Where |
| --- | --- | --- |
| Bat flocks | 4–8 bats, 4 m spread | EnemyDirector |
| Bat bite | 0.25 s recovery; pursuit looks ahead by the time to close the gap, at most 0.5 s (a fixed 0.5 s until 2026-11-09 aimed 19 m in front of a Warden at full speed, and the horde circled that point) | PF_Bat, ChaseState |
| Wyverns | From minute 1; 5% of spawns, +3% per minute, max 20% | EnemyDirector |
| Wyvern | Chase 20 m/s (14 until 2026-11-08), dash 24 m (0.8 s at 30 m/s), hits within 2 m, recovers at 30% speed, dives from 10 m above an island-bound player | PF_Wyvern |
| Golems | From minute 2 (GDD), one every 15 s up to 2 + 1 per minute, on free inner islands within 110 m | EnemyDirector |
| Golem | Throws from 3 m up; boulder hits within 1.3 m, breaks on islands, lives 3 s | PF_Golem, PF_Boulder |
| Elite wave | Every 5 min (GDD): 15 bats, 3 wyverns, 1 golem; ×3 health, ×1.5 damage, ×1.4 size, ×3 XP and gold, magenta glow | EnemyDirector |
| Spawn distance | 60 m around the player, out of camera view; 90 m ahead of the flight path; never inside an island or within 14 m above a large island (up to 6 retries, from 2026-11-09) | EnemyDirector |
| Steering | Acceleration 60 m/s² (40 until 2026-11-08), separation 1.6 m, island raycast 0.5 s ahead; stuck twice in a row → respawn | EnemyBase |
| Catch-up | Chasing bats and wyverns fly at least the Warden's speed, plus 0.8 m/s for every metre beyond 2.5 m, so at full speed the horde closes in within a few seconds and rides inside the Orbit Blades' ring but outside a bite (80% and 0.4 m/s beyond 15 m until 2026-11-09: the horde trailed 30 m behind, out of view and out of reach); bats 18 m/s base (12 until 2026-11-08) | EnemyBase, PF_Bat |
| Lost flyers | A bat or wyvern that has not come within 30 m of the Warden for 10 s (behind an island, left behind) comes back ahead of them; beyond 120 m at once (from 2026-11-09) | EnemyBase, EnemyDirector |
| Low FPS | Below 50 FPS (smoothed) the horde stops growing past 60 (spawning stopped outright until 2026-11-09); hit sparks drop to a quarter | EnemyDirector, VfxManager |

### Items
| Item | Defaults beyond GDD 4.5 |
| --- | --- |
| Orbit Blades | 2 blades at level 1 |
| Shard Burst | 8 shards at level 1, 1 s life (30 m), spread flattened towards the horizon |
| Arc Laser | Sweep takes 0.4 s; hits enemies up to 4 m above or below |
| Ram Strike | Contact radius 1.6 m; the same enemy can be rammed again after 0.5 s |
| Homing Sparks | 2 missiles at level 1, 22 m/s, turn 540°/s, 2 s life |

### Look and sound
| Value | Default | Where |
| --- | --- | --- |
| Light bands | 3 (GDD: 2–3) | LightToon subgraph `_Steps` |
| Outline | 0.035 object units, colour #1C1724 | M_Outline |
| Music | One more layer every 2 minutes; all layers for 40 s after an elite wave | AudioManager |
| Heartbeat | Below 30% health | AudioManager |
| Wind | Full volume at 35 m/s | AudioManager |

### Added after the first playtest (2026-11-07)
| Value | Default | Where |
| --- | --- | --- |
| Island height bands | −32…−14 m, −6…10 m, 18…38 m, plus 4–6 small perches at 28–46 m within 24–60 m of the tower | IslandGenerator |
| Reachability | Every island within 32 m (centre to centre) of one the player can reach; hook range is 40 m | IslandGenerator |
| Storm wall | 195 m from the tower, 5 cloud layers from −120 m to 30 m, turns 1.5°/s, lightning every 2.5–7 s | StormWall |
| Storm wind | Starts pushing at 170 m, up to 80 m/s² at the wall; outward speed removed inside it | StormWall |
| Spawns | Kept within 180 m of the tower (inside the storm) | EnemyDirector |
| Far scenery | 14 pieces at 430–600 m, scaled 1.6–3.2, drifting 0.4°/s; no fog, pale colours | Backdrop |
| Zip | 50 m range, 4 s cooldown, hook head 220 m/s, pull 48 m/s, ends within 3 m or after 1.6 s, +6 m/s lift at the end; the speed cap then decays 18 m/s per second | GrappleHook, PlayerController |
| Zip stats | Zip cooldown ×0.9 per pick (minimum 0.6 s), Zip range +5 m per pick | PlayerStats |
| Tether Coil | Cooldown ×0.9/0.85/0.8/0.75/0.7 at levels 1–5, +1 charge at levels 3 and 5, 25 damage (+25% per level) to enemies zipped through, 30-damage 6 m shockwave on landing from level 4 | PF_Item_TetherCoil |
| Shake | Hook catch 0.15, Zip 0.35, hurt 0.6, elite or golem kill 0.4, landing 0.1–0.5 by fall speed | FeelDirector |
| Hit-stop | Hurt 0.06 s, elite or golem kill 0.04 s, at 5% time speed | FeelDirector |
| FOV kick | Zip +14°, landing up to −4° | FeelDirector, CameraRig |
| Knockback | Bat 7 m/s, wyvern 2.5 m/s, golem 0; hit squash 0.3 / 0.15 / 0.08 | Enemy prefabs |
| Damage numbers | At most 8 per frame (2 when the frame rate is low), big hits from 40 damage | DamageNumbers |
| Post-processing | Bloom threshold 1.05, intensity 0.9; vignette 0.2 (0.45 at low health); saturation +8, contrast +6; glowing materials ×2.2 HDR | PP_Hookfall, FeelSetup |

### Swing and movement rework (2026-11-08, after Esad's playtest)
| Value | Default | Where |
| --- | --- | --- |
| Rope | Taut rope: spring 60, damper 0.6, slack allowed, 10% reel-in on attach | GrappleHook |
| Swing pump | +10 m/s² along the swing while it is going down | GrappleHook |
| Letting go | Speed ×1.1, +3 m/s up when rising; the speed cap follows, up to 15% over the cap | GrappleHook, PlayerController |
| Air gravity | ×1.8 while airborne (faster swings, harder climbs) | PlayerController |
| Max air speed | 40 m/s, +10% per Max flight speed pick (soft-capped at +100%); Zip and release boosts at most 15% over it (55 m/s with uncapped boosts until later on 2026-11-08; GDD 4.1: 35) | PlayerController, PlayerStats |
| Ledge climb | Touching an island side or rim underside with the feet up to 8 m below the top: a 0.35 s move out past the rim, 1.2 m above the top, then onto the surface 1.5 m inside the rim | PlayerController |
| Air strafe | A/D only: 40 m/s² up to 16 m/s sideways, faster momentum kept (12 m/s² until later on 2026-11-08; GDD 4.1: 6) | PlayerController |
| Rope climb | W shortens the rope at 12 m/s with a 14 m/s² pull (down to 4 m), S lets it out up to hook range | GrappleHook |
| Lifesteal | A stat since 2026-11-08: 2% of damage dealt per pick (level-up cards); Leech in a Jar 2%, Vampire Lord's Fang 4%, Blood Moon Chalice 6% and +10% damage per level | PlayerStats, ItemPrefabs |
| Level damage | +2% damage on every level-up, whatever card is picked | LevelUpSystem |
| Zip (power swing) | Spring 120, pump 22 m/s², 20% reel-in; after 0.9 s held it reels in at 10 m/s with a 16 m/s² pull, down to 4 m; ends after 4 s or on release | GrappleHook |
| Wall jump | Space within 0.2 s of touching an island side: 14 m/s up, 8 m/s off the wall, 9 m/s towards W/A/S/D; 0.3 s cooldown | PlayerController |
| Air tricks | Above 24 m/s, airborne, no rope out, after 0.2 s: front flip, back flip or barrel roll at 620°/s, finishing the turn | WardenAnimator |
| Chest light | Spotlight 14 m above the chest (26°, warm gold, breathing), plus an additive light cone | PF_Chest |
| Speed FOV | Full at 40 m/s | CameraRig |
| Double jump | Space in the air when no wall is near: +11 m/s up (a fall counts as 0), once per flight, refilled on landing | PlayerController |
| Dash | Left Shift in the air: 32 m/s (or the current speed if faster) for 0.18 s towards W/A/S/D relative to the camera, or where the camera looks; once per flight, refilled on landing | PlayerController |
| Props | Rocks, ruins, crystals, bushes, lanterns and statues are only to look at: the island props lose their colliders when placed (2026-11-18: they blocked the way to chests and altars; mesh colliders from 2026-11-08 until then) | IslandGenerator, ModelSetup |
| Sound mix | Effects 60%, music 45% by default; hits play at most every 0.09 s and two at once, deaths every 0.07 s, gems every 0.06 s; rare events louder | GameSettings, AudioWiring |

### Characters (2026-11-08)
| Character | Start | Unlock |
| --- | --- | --- |
| Warden | 100 health, Orbit Blades, 1 double jump, 1 dash | Always |
| Skyrunner | 80 health, +20% max flight speed, +8% walk speed, Shard Burst and Gale Feather, 2 dashes | Survive 5:00 in one run |
| Bulwark | 150 health, +2 armor, Orbit Blades and Ward Shell | 1,500 kills over all runs |
| Lumen | 90 health, +10% damage, +8% attack speed, Homing Sparks and Mending Moss, 2 double jumps | Reach level 15 in one run |

### Builds: schools and set bonuses (2026-11-08)
Every item belongs to one or two schools; owning 2 and 4 items of a school unlocks its set bonuses, and a character's affinity counts as one more. Attack items leave their school's status on every enemy they hit.

| School | Status on hit | 2 items | 4 items |
| --- | --- | --- | --- |
| Flame | Burn: 30% of the hit per second for 3 s | Burns +50% | Burning enemies spread their burn within 5 m when they die |
| Frost | Chill: 30% slower for 2 s | Chill 50%; chilled take +15% damage | 12% chance on a hit to freeze a chilled enemy for 1.5 s |
| Storm | Shock: +10% damage taken for 2 s | Shocked take +25% more | A shocked enemy's death bursts for 25 damage within 4 m and shocks them |
| Blood | Bleed: 20% of the hit per second for 3 s | +4% lifesteal | Every hit bleeds; lifesteal doubles below half health |
| Arcane | - | +1 projectile per volley (bolts, sparks, stars, shards, chain jumps) | Attack items recharge 20% faster |
| Guardian | - | +3 armor | Getting hit in the air: a 6 m shockwave for 30 damage (2 s cooldown) |
| Wild | - | +10% flight, +8% walk speed | +1.2% damage per m/s above 10 m/s, up to +40% |
| Fortune | - | +20% XP, +20% luck | Chests offer 4 choices |

| Character | Affinity | Starts with | Unlock |
| --- | --- | --- | --- |
| Warden | Guardian | Moonblade Halo | Always |
| Skyrunner | Wild | Elven Skybow, Griffin Plume | Survive 5:00 |
| Bulwark | Guardian | Moonblade Halo, Turtle Spirit Shell | 1,500 kills over all runs |
| Lumen | Arcane | Will-o'-Wisps, Owl Sage's Monocle | Reach level 15 |
| Ember Witch | Flame | Salamander Familiar, Ember Brazier | Reach level 10 |
| Frost Seer | Frost | Frost Wyrm's Breath, Frostbite Rune | Survive 7:00 |
| Storm Herald | Storm | Thundering Bell, Lightning Rod | 4,000 kills over all runs |

School charms (Rare passives): Ember Brazier +25% burn, Frostbite Rune chilled take +6%, Lightning Rod shocked take +6%, Hemomancer's Knot +25% bleed, Arcane Focus +10% Arcane item damage, all per level. The full item-to-school table is ItemPrefabs.ItemSchools.

### Duo synergies (two schools at 2 items each)
| Duo | Schools | Effect |
| --- | --- | --- |
| Thermal Shock | Flame + Frost | Chilling a burning enemy (or burning a chilled one) bursts steam: 80% of the hit within 3.5 m |
| Plasma | Flame + Storm | Shocked enemies burn twice as hard |
| Superconductor | Frost + Storm | Storm hits on frozen enemies arc for half the hit within 4 m |
| Boiling Blood | Blood + Flame | Burning and bleeding at once: +50% from both |
| Frostbitten Wounds | Blood + Frost | Hits on chilled enemies bleed |
| Iron Will | Blood + Guardian | Overhealing raises a one-hit shield (every 6 s at most) |
| Tailwind Thunder | Storm + Wild | Above 25 m/s in flight: lightning on the nearest enemy within 18 m every 0.6 s (20 damage, shock) |
| Spellstorm | Arcane + Storm | Every projectile hit shocks |
| Golden Touch | Arcane + Fortune | 35% of kills drop 2 extra gold |
| Glacier Wall | Guardian + Frost | Getting hit chills every enemy within 7 m (also on islands) |
| Wildfire | Wild + Flame | Wild items burn |

Bridge passives (Rare, two schools each): Steamforged Gauntlet (Flame, Frost), Thunderblood Totem (Storm, Blood), Glacier Heart (Frost, Guardian), Wildfire Torch (Flame, Wild), Stormglass Orb (Storm, Arcane), Midas Leech (Blood, Fortune).

### Power-ups (2026-11-08)
| Value | Default | Where |
| --- | --- | --- |
| Spawning | Every 18-30 s, 20-40 m from the Warden, at most 3, gone after 45 s; flies in from 14 m, used within 3 m | PowerUpSpawner |
| Weights | Treasure Gale 28, Healing Dew 24, Berserk Rage 22, Timefrost 20, Heartstone Nova 4 | PowerUpSpawner |
| Effects | Gale: every gem and coin flies to you; Dew: heals 60%; Rage: +60% damage and 35% faster attacks for 10 s; Timefrost: every enemy frozen 5 s; Nova: every enemy destroyed | PowerUpSpawner, SynergySystem |
| Golems | 20 XP, 15 gold (5 and 5 before); 40% chance to drop a power-up | EnemyPrefabs, PowerUpSpawner |
| Tower cache | Destroys every enemy within 45 m, then one pick from three Legendary choices | TowerCache, ChestResultUI |
| Enemy damage | +8% per minute and +10% per Warden level above 1, fixed at spawn | EnemyDirector |
| Full slots | Chests still offer new items; with every slot full one choice stays a level or a stat. A new item replaces an owned item of its kind chosen on a second screen (when the screen cannot open: the lowest-level one). Set bonuses already granted stay | CombatSystem, ChestResultUI |

### Stages and the boss (2026-11-08)
| Value | Default | Where |
| --- | --- | --- |
| Boss bar | Gold earned on the stage (spending on chests does not slow it): 1400 on stage 1 (1500 until 2026-11-09, never reached in play; 1000 until 2026-11-11, when the flight chain and the wider horde tripled the gold: the probe earned 386 / 969 / 1836 at 2 / 4 / 6 min), x1.6 per stage | StageDirector |
| Enemies per stage | Health x2.5, damage x1.8, growth per minute and per level 35% faster, spawns x1.2, XP and gold per kill x1.5 (each once per stage after the first); waves and elite timers follow the stage clock | StageDirector, EnemyDirector |
| New stage | New map; the Warden back to level 1 at the foot of the tower with full health; items, item levels, stats and gold kept; the chest price keeps rising; the tower cache waits its full time | StageDirector |
| Boss arena | The boss 108 m above the tower (78 until 2026-11-09); six islands at 30 m around it, 14-24 m below it; three updrafts and eight hook anchors lead up | StageDirector, SkyFeatures |
| Circling islands | Three 13 m islands at 34 m from the boss, 6 m below it, circle it at 6 degrees per second (a lap a minute); the hook holds on them and a Warden standing on one is carried along (2026-11-09) | StageDirector, OrbitingIsland, GrappleHook, PlayerController |
| Boss zone | Inside 85 m of the arena's axis the plain horde cannot rise above 30 m below the boss; wyverns and elites can | StageDirector, EnemyBase |
| Boss | 10000 health (14000 until 2026-11-12) x the stage's health; never moves, immune to freeze, not killed by Heartstone Nova (10% of its health) or the tower cache; touching it hurts (20) and throws the Warden off | EnemyPrefabs, Boss |
| Shard volley | Every 3 s (0.5 s warning: the core flares): 6 shards in a 30 degree fan, 34 m/s, turning 38 degrees/s towards the Warden, 16 damage; islands block them | Boss |
| Shockwave | Within 31 m, every 6.5 s (0.7 s warning: red glow, arms up): a ring at the boss's height grows to 46 m at 32 m/s, 36 damage within 3.2 m of its plane | Boss |
| Escorts and rage | At 70% and 35%: 3 wyverns and 6 elite bats (5 and 10 until 2026-11-12) (elite wyverns at 35%); below 30% everything 45% faster and 2 more shards; 60% faster while the Warden stands on an island | Boss |
| After the boss | It crumbles in slow motion, its gold and XP fly to the Warden, an island with the portal rises where it stood, then one pick from three Legendary items | StageDirector |
| Cutscenes | Entrance about 5 s (camera to the arena, islands rise, the boss falls, lands and roars, name card); portal about 4.5 s (dive into the ring, white, the next stage's card); Space, Enter or Esc skips | CutsceneDirector |
| Record and board | The best run is the latest stage, then the longest time; the leaderboard score is (stage - 1) x 100000 + seconds, so old scores stay stage 1 | RunRecord, Leaderboard |
| Test codes | Typed during a run: BOSSGEL calls the boss now, BOSSOL kills it while it fights; a run that used one saves nothing (record, unlocks, leaderboard) (2026-11-09) | CheatCodes, GameManager |

### Map size (2026-11-08: twice as wide)
| Value | Default | Where |
| --- | --- | --- |
| Large islands | 6-8, 26-40 m wide, 70-270 m out; kept empty: no golems, no chests (from 2026-11-09), and flyers never spawn on them or inside any island | IslandGenerator, EnemyDirector, ChestSpawner |
| Inner and outer rings | 22-30 islands 40-210 m out; 42-58 small ones 190-310 m out; 8-12 perches | IslandGenerator |
| Reach | Every island's rim within 16 m of a reachable rim (22 m until 2026-11-18, when some crossings were too long; 32 m centre to centre before that) | IslandGenerator |
| Start | No prop within 4 m of the Warden's start on the tower island | IslandGenerator |
| Edge and view | Storm wall at 390 m (wind from 350 m), far scenery 700-920 m, fog 110-400 m, far clip 1000 m | StormWall, Backdrop, ArenaSceneBuilder |
| Open sky | 16 updrafts, 8 air channels, 24 crystals, 20 anchors; 7 chests at once (4 until 2026-11-09) | SkyFeatures, ChestSpawner |

### Pickups and balance (2026-11-08, from the balance probe)
| Value | Default | Where |
| --- | --- | --- |
| Gold | Flies to the Warden on its own 0.5 s after it drops | Pickup |
| XP gems | Within 10 pickup radii (40 m at the start), they follow after 1.5 s | Pickup |
| Salamander Familiar | 12 damage every 0.85 s, 24 m, 46 m/s fireballs that home in and splash 50% within 2.8 m (11, 0.9 s, 30 m, 32 m/s straight before) | ItemPrefabs |
| Elven Skybow | Two bolts from level 1, 13 damage every 1 s, slight homing (one bolt, 14, 1.1 s before) | ItemPrefabs |
| Frost Wyrm's Breath | Aims at the nearest enemy, 10 damage every 1.3 s, reach 18 m (along the flight, 9, 1.4 s, 13 m before) | ShardBurst, ItemPrefabs |

### The polish pass (2026-11-10 and 2026-11-11)
| Value | Default | Where |
| --- | --- | --- |
| Fonts | Cinzel Bold and Black for titles, Barlow Semi Condensed Medium, SemiBold and Bold for everything else (SIL Open Font License 1.1); TMP font assets are made from the TTFs at run time | UISkin, Art/UI/Resources/Fonts |
| Icons and skin | 120 icons and the UI skin drawn as SVG in `Tools/UI/` and rendered by headless Chrome; sprites at 100 pixels per unit | Tools/UI/make_ui.js, UISetup |
| New flyers | Razorwing 14 health, 26 m/s, 8 damage, in flocks of 5-7 that hold formation, strafe and wheel; Blightpuff 6 health, bursts beside the Warden and hurts enemies too; Venomwing 30 health, keeps to the flank and spits; Gloom Jelly 90 health, pulses, leaves three young, at most 6 alive | EnemyPrefabs, Razorwing, Blightpuff, Venomwing, GloomJelly |
| When they come | By the stage's minute, each later stage starting 2 minutes ahead: Blightpuffs from 1.5 min (5% of spawns, up to 12%), flocks from 2.5 min (2% up to 5%), Venomwings from 3.5 min (4% up to 10%), Jellies from 4.5 min (2% up to 5%) | EnemyDirector |
| Elite traits | Every elite gets one: Shielded (a barrier takes the first blows), Swift, Explosive (bursts when it dies), Splitting (leaves two lesser ones); golems only Shielded or Explosive | EnemyDirector, EnemyBase, EliteAffix |
| Flight chain | +1% XP and gold per kill in the chain, up to +75%; breaks on landing (attacks off), on a hit, or after 5 s without a kill; named at 10, 25, 50 and 75 kills (Gust, Gale, Storm, Tempest); shown from 3 kills | FlowChain, HudFlow |
| Level-up cards | A card for an owned item is 3 times as likely as a card for one stat | LevelUpSystem |
| Reroll, banish, skip | 2 rerolls and 2 banishes per run, shared by level-ups and chests; a banished card is not offered again in the run; skipping a level-up pays 8 gold; chests cannot be skipped; keys R, B, X | ChoiceTokens, ChoiceToolbar |
| Shrines | 3 per stage on inner and outer islands at least 7 m wide, 4 s after the stage starts; standing within 3.5 m for 4 s gives 2 picks of the shrine's stat (random); progress drains at half speed away from it | ShrineSpawner |
| Codex | Enemies open at the first kill and count kills; items open once owned; schools and duos always open; saved at the end of a run | Codex, CodexPanel |
| Stage skies | Stage 1 calm day, then golden evening, violet dusk, moonlit night, red storm, and round again; a change takes 2.5 s; the far scenery is tinted to the sky | Atmosphere, Backdrop |
| Second boss | The Tempest Wyrm takes stages 2, 4, ...; the Colossus keeps 1, 3, ... under its names in order. 8000 health (12000 until 2026-11-12) x the stage's; circles at 40 m and 20 m/s, 9 body pieces 6 m apart; lightning fan every 3.5 s; every 9 s a 0.5 s red warning, then a dive at 62 m/s that carries 28 m past the Warden (32 damage); touching the head or body 20 damage; same escorts and rage as the Colossus. Entrance: it flies in on a wide closing circle from 110 m out and 26 m below, body streaming behind, and stops 16 m over the arena's middle; no crash, no light beam (2.4 s, from 0.2 s into the cutscene) | TempestWyrm, StageDirector, CutsceneDirector, EnemyPrefabs |
| Main menu | The camera stands on the tower top 4 m from the chosen character, who stands there (50 degree view, a 2.5 degree sway every 28 s); violet dusk with a low warm sun; 8 bats and a wyvern circle beyond the wall; the menu is one strip along the bottom edge with Play in the middle | MenuStage, MainMenuUI, ArenaSceneBuilder |
| Healing from fighting | Lifesteal and the Soul Lantern's heal per kill give back at most 4% of max health per second together (8% while the Blood set doubles lifesteal below half health); regen, Healing Dew and the Heartstone Core are not capped (2026-11-12: a late build was immortal) | PlayerStats, SoulHarvest |
| Bosses, eased | Colossus 10000 health (14000), Wyrm 8000 (12000); escorts 3 wyverns and 6 bats per call (5 and 10) (2026-11-12: the fights were only long) | EnemyPrefabs, Boss |
| Hook on a boss | The hook catches a boss's body (the Wyrm's head); the boss shakes it off after 2.5 s, and it can be thrown again at once | GrappleHook |
| Boss altar | The boss no longer comes by itself: once the stage's gold is earned the altar on the tower top (1.9 m and 1.9 m off its middle) calls it with E from within 5 m; before that it says how much gold is missing | Altars, StageDirector |
| Mini bosses | 2 altars per stage on outer islands at least 5.5 m wide, 170 m or more from the tower where such islands exist, else the farthest, 120 gold for the first mini boss of the run and 60 more for each after it (free until 2026-11-13), one mini boss at a time, not during the boss fight. A mini boss is a wyvern with 28x health, 1.5x damage, 2.4x size and 90x reward (180 gold, 270 XP before stage scaling; 50x until 2026-11-13); killing it also gives full health, one reroll, one banish and one Epic pick | Altars, EnemyDirector |
| Bosses, harder again | With the altar the boss is called when the Warden is ready: Colossus 12500 health, shards every 2.6 s for 20, slam 44; Wyrm 10000 health, spit every 3 s, dive every 7.5 s for 40 | EnemyPrefabs, Boss, TempestWyrm |
| Relics | Nine stat charms named after the old gods. Legendary (5 picks a level): Staff of Ra, Boots of Hermes, Wings of Icarus, Hammer of Thor, Girdle of Atlas, Eye of Odin. Epic (3-4 picks): Scales of Anubis, Pearl of Poseidon, Helm of the Valkyrie | ItemPrefabs, Tools/UI/icons_items.js |
| Islands under the hook | Any island held by the hook (the tower and the boss's islands too) holds 5 s, then cracks for 2 s (darkening, shedding rock), then breaks: the hook lets go and cannot catch it for 8 s while it lies grey and crumbling. The strain fades at half the rate it builds while the island is not held, so letting go just before the end does not reset it (2026-11-16: circling one island for ever was too easy) | Island, GrappleHook |
| Tutorial | The first run started from the menu is the tutorial (2026-11-17: no Tutorial button), until its last line has been reached or skipped to once ("hf_tutorial_done" in PlayerPrefs); then the run goes on as a normal one in which a fall kills again, still with no record. Sixteen one-line steps since 2026-11-18: hook, hang on till an island breaks (any island), fly (with a marked island if the swing ended back on the tower), the rope (3 m climbed or let out), A/D steering in the air (0.6 s), weapons only in the air (10 bats, 6 kills), double jump and dash, islands refill Space and Shift but enemies reach you there, a power-up put in the air ahead, the level-up (XP never reaches a level before this step), a chest (its gold given), the right click, the nearest mini boss altar (its gold given; reaching it, calling it or 14 s), hit and run, survive, and last the boss, only told (2026-11-18): "Collect N gold, then call the boss at the top of the tower" with the stage's gold target and a marker on the altar, 8 s, no gold and no fight. Each has its keys, a gold glow on the HUD part it talks about and a marker; Enter skips. Health tops up below 30% and a fall of 120 m brings the Warden back to the tower | TutorialDirector, XPSystem, PowerUpSpawner, EnemyDirector, ChestSpawner, HUD, GameManager |
| Rope climb onto an island | Holding W to the rope's end (4 m) under an island whose top is at most 14 m above the Warden climbs over its rim onto the top, as the ledge climb does (2026-11-14: hooked under a small island the Warden hung below the ledge climb's 8 m reach) | GrappleHook, PlayerController |
| Right click | The Warden keeps the Zip; every other character has its own (SignatureAbility). Charges come back one at a time; Ability cooldown cards (Zip cooldown until 2026-11-13) shorten every right click's wait by 10% each; the Zip range card and the Tether Coil are offered only to the Zip's user | SignatureAbility, PlayerStats, CombatSystem, LevelUpSystem, ShrineSpawner |
| Retrace (Skyrunner) | Back to where she was 3 s ago (game time) with that moment's speed and health if it was higher; 0.6 s without damage on arrival; 14 s | Retrace |
| Bastion (Bulwark) | A golden dome of 5.5 m for 3 s: no damage at all, and every 0.4 s each foe inside takes 12 and is knocked back; works on the ground; 15 s | Bastion |
| Heartlight Lance (Lumen) | Only in the air: a 70 m lance along the aim, stopped by islands, 90 damage to every foe within 2.2 m of it; 6 s | LightLance |
| Cinder Trail (Ember Witch) | For 5 s her flight lays fire every 0.12 s; each patch burns 2.5 s; foes within 3 m take 14 every 0.4 s and keep burning 3 s; fire is laid only in the air; 12 s | CinderTrail |
| Winter's Gaze (Frost Seer) | Every foe within 24 m freezes for 3 s, takes 20 and stays chilled 2 s more (bosses do not freeze); works on the ground; 15 s | WintersGaze |
| Thunderstep (Storm Herald) | Up to 40 m along the aim, short of islands, flying on at least 22 m/s; foes within 3.5 m of the bolt or 7 m of its end take 45 and are shocked 3 s; 2 charges, 6 s each | Thunderstep |
| Ability damage | Scales like the items': Damage cards, the +2% per level-up and set bonuses | SignatureAbility |
| No upgrade shop | Heartstone shards and permanent upgrades were built on 2026-11-11 and removed on 2026-11-12: nothing carries power from one run to the next | Esad's decision |

## Where the build differs from the GDD

| GDD | What was built | Why |
| --- | --- | --- |
| Island base shapes from Tripo, fixed in Blender MCP (8.3, Part D) | Every model is made by `Tools/Blender/hookfall_models.py`, run headless | Esad's choice on 2026-11-07; Tripo was not available to Claude |
| Warden rigged and animated with Mixamo; enemies with simple rigs (8.3) | Models are split into parts (arms, legs, wings, cape, lid); `WardenAnimator`, `EnemyBase` and `Golem` animate them in code | Mixamo needs Esad's Adobe login; 300 Animators would also cost more than moving a few transforms |
| Toon shader made in Shader Graph (8.1) | Shader Graph, generated from Unity's own Custom Lighting Toon sample and Unlit template by `Tools/ShaderGraph/make_graphs.js` | Keeps Shader Graph (Esad's choice) while the graph stays reproducible from a script |
| Spawn zone beyond 150 m (7.1) | 60 m out of view, 90 m ahead | At 150 m bats need about 12 s to arrive, which empties the screen |
| Own vector icons (8.3) | Vector icons since 2026-11-10: drawn as SVG by `Tools/UI/make_ui.js` (3D symbols rendered in Blender before) | Esad asked for better icons on 2026-11-10 |
| One boss is not in the GDD at all | Two stage bosses, the Colossus and the Tempest Wyrm, in turn | Esad asked for stages (2026-11-08) and approved a second boss (2026-11-10) |
| Licensed sound and music (8.3) | Kenney CC0 recordings for the effects; wind, heartbeat and music synthesised in code by Tools/Audio/make_sfx.js | Esad's choices on 2026-11-08 (Docs/Credits.md); no AI audio model is used |
| Hook values 4.1: spring 4.5, damper 7, max air speed 35, strafe 6 | A taut rope with a downhill pump, 1.8x air gravity, 40 m/s with capped boosts, strafe 12, a power-swing Zip, wall jumps, air tricks | Esad found the swing slow and islands hard to climb (2026-11-08) |
| Spawn rate 2/s, +15% per minute, flocks of 4–8 (4.8) | 3/s, +20% per minute, flocks of 4–8, at most 120 alive | Esad found the first build too calm (2026-11-07: 5/s, flocks of 8–14, 300 alive), then far too crowded (2026-11-08: 2/s), then too empty on the doubled map (2026-11-09) |
| Six items, eleven stats (4.5, 4.6) | A seventh chest item (Tether Coil) and two Zip stats | Added with the right-click Zip on Esad's request (2026-11-07) |
| Bat 10 health (5.3) | 8 health | With the stage's growth a fresh bat had 10.1-10.6 health, so the 10-damage Orbit Blades needed two hits and the first one knocked it out of reach: a Warden flying fast killed almost nothing (2026-11-09) |
| Islands at any height, arena edge not described (4.9, 7.1) | Three height bands with a reachability check, and a storm wall at 390 m (195 m until the map doubled on 2026-11-08) with far scenery beyond | Esad's feedback: islands could not be climbed and the edge felt empty |
