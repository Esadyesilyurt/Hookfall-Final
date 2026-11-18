# Hookfall: project context for Claude

Read this first in every session. The full design is in the GDD (Claude Docs artifact "Hookfall – Midterm GDD"); ask Esad for it when you need detail beyond this file.

## The game in one paragraph

3D survivor-like (Megabonk / Vampire Survivors pacing) in Unity 6000.4.0f1 with URP. The player, a Warden, swings between floating islands above a bottomless abyss with a mouse-aimed grappling hook. **Auto-attacks fire only while the player is airborne** and stop on islands. Islands are safe from the fall but leave the player defenceless. Endless runs, no win condition; the goal is the player's own record. Lose by health reaching zero or falling into the abyss. A fixed tower with the Heartstone stands on the central island; islands around it are procedural every run.

## Design rules that must not be broken

- Nothing carries power from one run to the next: no permanent upgrades (an upgrade shop was built and removed on 2026-11-12).
- `PlayerController.IsAirborne` is the core flag: it turns combat on (airborne) and puts enemies into Frenzy (grounded).
- Enemy AI is **controlled chaos**: no limits on how many enemies attack at once, no waiting for turns, enemies never back off. Up to 120 alive (300 until 2026-11-08; the performance test still checks 300). The player wins by hit-and-run. Only very short attack warnings (0.3–0.4 s) for Wyvern and Golem.
- Items come **only from chests**, which offer 3 choices to pick from; rarer chests offer rarer items (Common, Rare, Epic, Legendary), never more levels. 6 attack slots and 6 passive slots; passives that deal damage act only in flight. Level-ups give either a level for an owned item or a stat upgrade. Stats have no cap (movement stats soft-capped at +100%).
- No AI API, LLM or online model runs inside the game. In-game AI is our own C#.
- No AI-generated audio.

## Environment

- Unity 6000.4.0f1, Universal Render Pipeline (URP 17.4).
- UI: uGUI (Canvas) with TextMeshPro (part of `com.unity.ugui` 2.0.0), built from code by `UIFactory`. UI Toolkit is not used for game UI.
- `Assets/_Hookfall/`: `Art/` (models, materials, textures, shader graphs), `Audio/`, `Data/` (ScriptableObjects), `Editor/` (builders and setup menus), `Prefabs/`, `Scenes/` (generated), `Scripts/<System>/`, `Tests/PlayMode/`.
- UI sprites (icons, skin) are imported at 100 Pixels Per Unit by `UISetup`; keep that for any new 2D art.
- Dev tools: MCP for Unity (`com.coplaydev.unity-mcp`, Window > MCP For Unity), Context7, PixelLab MCP (art only, never audio), the `unity` and `unity-coding-skills` plugins. Packages added for UI work: Unity UI Extensions (uGUI), PrimeTween (OpenUPM). UI Toolkit Extensions was removed on 2026-11-17: unused, and its editor assembly broke player builds.
- Kütüphane/API dokümanı gerektiğinde her zaman Context7 kullan.

## Code conventions

- All game content lives in `Assets/_Hookfall/`. Scripts in `Scripts/<System>/`, namespace `Hookfall.<System>`.
- One class per file; file name = class name, PascalCase.
- Asset prefixes: `PF_` prefabs, `M_` materials, `T_` textures, `SO_` ScriptableObjects, `SFX_` / `MUS_` audio.
- Tunable values are serialized fields or ScriptableObjects, never hard-coded. Starting values come from GDD section 4.
- Input: the project uses the **Input System package only** (`activeInputHandler: 1`). Use `Keyboard.current` / `Mouse.current` or Input Actions, never `UnityEngine.Input`.
- Unity 6 API: `Rigidbody.linearVelocity`, not `velocity`.
- Every AI-assisted script starts with the AI disclosure header used in the existing scripts, and the work is added to `Docs/PromptLog.md`.
- `main` must always open and play with no Console errors. Work on `feature/<name>` branches.

## Systems and where they live

| System | Scripts |
| --- | --- |
| Core | `GameManager` (run state, modal screens, cutscenes, death, record, scene changes), `RunState`, `GameSettings`, `RunRecord`, `Codex` (enemies killed and items owned, for the menu's codex), `Layers`, `Loc` + `LocTable` (English source text, Turkish table; UIFactory.Text translates fixed labels, dynamic text uses Loc.T/Loc.F) |
| Player | `PlayerController` (`IsAirborne`, `CurrentIsland`, 1.8x air gravity, 40 m/s cap raised by Max flight speed, wall jump, ledge climb, double jump and dash once per flight), `GrappleHook` (120 m/s hook head, taut-rope swing with downhill pump, right-click power swing that reels in), `PlayerStats` + `StatType` (11 stats), `CharacterDefinition` + `CharacterRoster` + `CharacterLoadout` + `UnlockKind` (four characters, SO_Character_* in `Data/`, quest unlocks), `SignatureAbility` + `SignatureKind` + `SignatureInfo` + `Abilities/` (each character's own right click since 2026-11-13: `Retrace`, `Bastion`, `LightLance`, `CinderTrail`, `WintersGaze`, `Thunderstep`; the Warden keeps the Zip in `GrappleHook`; all sit on the player, off, and `CharacterLoadout` turns one on), `CameraRig` (drives the Cinemachine orbit camera; a Deoccluder keeps it out of the `World` layer), `WardenAnimator` (procedural animation of the Warden model, air tricks) |
| Combat | `CombatSystem` (airborne rule, chest choices: `RollChest` then `Claim`), `School` + `SchoolInfo` + `SynergySystem` (schools, 2/4-item set bonuses, statuses applied on item hits via `ItemBase.Strike`, queued chain effects), `SchoolCharm`, `RingPulse`, `Duo` + `DuoInfo` (cross-school duos, run in SynergySystem), `ItemBase`, `ProjectileItem`, `Projectile`, `EnemyQuery`, `Rarity`, `ChestReward`, `PassiveItem` (always-on base), `Items/` (the 6 attack items, the long-range `SkyboltCrossbow`, `ChainLightning`, `Starfall`, `TetherCoil` the Zip item, `StatCharm` for the stat passives, and the passives `VampireFang`, `SoulHarvest`, `HuntersEye`, `ThornMail`, `WardShell`, `WindSigil`, `BerserkerBlood`, `PhoenixFeather`, `HeartstoneCore`) |
| Enemies | `StateMachine`, `IEnemyState`, `EnemyBase` (steering, catch-up speed, think rate, pooling, glow, fallbacks), `Bat`, `Wyvern`, `Golem`, `Boulder`, `Boss` + `BossShard` (the Colossus, boss of the odd stages, and its shards; the base class of every boss), `TempestWyrm` (the boss of the even stages: circles, spits, dives), `Razorwing` + `Flock`, `Blightpuff`, `Venomwing`, `GloomJelly`, `Blast`, `EliteAffix` (Shielded, Swift, Explosive, Splitting), `States/`, `EnemyDirector` (spawns, mix, golems, elite waves, pools, stage scaling, the boss's escorts, spawn points clear of islands) |
| World | `StageDirector` (stages: the boss bar, stage multipliers, the boss zone, the portal, the next stage, which boss a stage gets), `Atmosphere` (a sky for each stage; `Backdrop` tints to it), `ShrineSpawner` (three island shrines per stage: stand by one for two picks of its stat), `Altars` (the boss is called with E at its altar on the tower top once the gold is earned; two mini-boss altars near the edge of the map), `OrbitingIsland` (the three islands circling the boss; the hook follows them and they carry the Warden), `Portal`, `Island` (also cracks and breaks under a hook held over 5 s, unhookable while it mends), `IslandKind` (Tower, Inner, Outer, Large, Boss), `IslandGenerator` (height bands, rim-to-rim reachability, models, props, clouds, a new layout per stage, the boss arena's islands), `Chest`, `ChestSpawner`, `TowerCache`, `GravityZone`, `StormWall` (arena edge, wind push-back), `Backdrop` (far scenery), `PowerUpSpawner` + `PowerUp` + `PowerUpKind` (five touch-to-use power-ups; golem drops), `SkyFeatures` (places `Updraft`, `AirChannel`, `RefillCrystal`, `HookAnchor` between islands every run; `WindRings` animates their rings) |
| Progression | `XPSystem`, `GoldWallet`, `LevelUpSystem` (3 cards, owned items likelier than stats; chests also offer 3, through `ChestResultUI`), `ChoiceTokens` (rerolls, banishes, skip gold; shared by level-ups and chests), `FlowChain` (kills in one flight raise XP and gold), `LevelUpOption`, `Pickup`, `PickupKind`, `PickupSpawner` |
| UI | uGUI + TextMeshPro built from code by `UIFactory` with the generated skin (`UISkin`, `UIPop`, `UIHover`): `HUD` (+ `HudMarkers`, `HudBuild`, `HudDamageRing`, `HudFlow`, `UIBar`), `LevelUpUI`, `ChestResultUI`, `ChoiceToolbar` (Reroll, Banish, Skip), `PauseMenuUI`, `RunEndUI`, `SettingsPanel`, `MainMenuUI` (+ `LeaderboardPanel`, `CodexPanel`, `MenuStage`: the camera on the tower top with the chosen character; typing HEPSIAC on the menu opens every character and the codex, builds included), `UITheme`. Fonts: Cinzel and Barlow Semi Condensed TTFs in `Art/UI/Resources/Fonts`, made into TMP fonts at run time by `UISkin` |
| Tutorial | `TutorialDirector` (the guided first run, 2026-11-15, automatic since 2026-11-17 until finished once: one line per step with its keys, a glow on the HUD part, a marker in the world; Enter skips; no record) |
| Online | `ILeaderboard` (what the game needs from a leaderboard), `UgsLeaderboard` (Unity Gaming Services, for now), `Leaderboard` (current board, run submission; never from batch-mode tests), `LeaderboardRow`; setup in `Docs/Leaderboard.md` |
| VFX, Audio, Feel | `VfxManager` (one world-space particle system for all bursts), `AudioManager` + `SoundId` (clips wired by file name), `FeelDirector` (shake, hit-stop, FOV kicks, post-FX pulses), `CutsceneDirector` (the boss's entrance and the portal, in unscaled time), `LightBeam`, `DamageNumbers` |
| Editor | Menu **Hookfall > Build All Scenes** (`ArenaSceneBuilder`) rebuilds MainMenu and Arena; **Hookfall > Build Windows Player** (`PlayerBuild`, batch: `-executeMethod Hookfall.EditorTools.PlayerBuild.BatchBuildWindows`) builds into `Builds/Hookfall_Windows`; `EnemyPrefabs`, `ItemPrefabs`, `ModelSetup` (**Import Models**), `ToonSetup` (**Setup Toon Rendering**), `UISetup` (**Build UI Skin**), `FeelSetup`, `AudioWiring`, `RecordTools` (**Clear Best Run**), `BuildUtil` |
| Tests | `Tests/PlayMode/SceneSmokeTests` (scenes run clean, kills happen, every enemy and item, tower cache, the horde keeps up with a fast Warden, large islands stay empty, each character's right click), `PerformanceTests` (the game's 120 enemies and the plan's 300, each asserts 60 FPS; needs graphics, so ask first), `ScreenshotCapture` (runs only when `HOOKFALL_SHOT_DIR` is set), `BalanceProbe` (explicit: flies every character on one map, times a boss fight, and crosses the map for six minutes counting the enemies in reach and the gold against the boss target; `-testFilter Hookfall.Tests.BalanceProbe`, `HOOKFALL_PROBE=Warden,FrostSeer` for some), `RecordGuard` (tests never touch the saved best run, hints or codex) |
| Tools | `Tools/Blender/hookfall_models.py` (+ `hookfall_models_v2.py`, `hookfall_characters.py`, `hookfall_item_icons.py`, `hookfall_boss.py`) makes every model, the item icons, the character portraits and the UI icons; `Tools/UI/make_ui.js` draws the 135 icons and the UI skin as SVG and renders them with headless Chrome (`node Tools/UI/make_ui.js [icons|skin] [names]`); `Tools/Blender/hookfall_enemies.py` makes the newer enemies and the Wyrm; `Tools/ShaderGraph/make_graphs.js` makes `SG_Toon`, `SG_Backdrop` and `SG_Outline` from Unity's samples; `Tools/Audio/make_sfx.js` synthesises the placeholder audio, `Tools/Audio/make_boss_sfx.js` the boss, portal and stage sounds |

Scenes and prefabs are generated: change the builder code, not the scene, then run **Build All Scenes**. Defaults the GDD does not give, and deviations from it, are in `Docs/Defaults.md`.

## Checking work without the editor

- Compile and build: `Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Hookfall.EditorTools.ArenaSceneBuilder.BatchBuild -logFile <log>`, then search the log for `error CS`.
- Play-mode tests: `Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults <xml> -logFile <log>` (no `-quit`). `SceneSmokeTests` pass with `-nographics`. Without it Unity opens a window that takes focus from whatever Esad is doing: run the FPS tests (`PerformanceTests`) and screenshots only after asking Esad, who should close GPU-heavy programs first (a game left running cut the measured FPS to a third).
- In batch mode `AssetDatabase.ImportPackage` does nothing and `WaitForEndOfFrame` never fires. `EditorSceneManager.NewScene` unloads assets loaded before it, so load prefabs after it.

## Schedule (from the production plan)

| Week | Goal | State on 2026-11-07 |
| --- | --- | --- |
| 9 | Hook, swing and air strafe feel good; hook projectile; Cinemachine camera | Built; feel needs playtesting |
| 10 | Core loop playable with placeholders: XP gems and gold pickups, 3-card level-up screen, run-end screen | Built |
| 11 | Wyvern and Golem state machines, steering separation and island avoidance, object pooling, 300-enemy test at 60 FPS; island model pipeline | Built; 300 enemies: 114 FPS average at 1080p on an RTX 2060, the game's 120: 169 (PerformanceTests, 2026-11-09; 300 gave 87 on 2026-11-08 and 118 before bats could keep up) |
| 12 | All 6 items, all stats, chests and gold costs, tower cache, gravity zone, elite waves; first playtest | Built; playtest to do |
| 13 | Toon shader and outline, VFX, licensed audio, final uGUI HUD; second playtest | Built; Kenney CC0 effects, synthesised music |
| 14 | Bug fixes, optimisation, final build | To do |

## Known gaps

- Effects are Kenney CC0 recordings (`Tools/Audio/use_kenney.js`); wind, heartbeat and music are synthesised by `Tools/Audio/make_sfx.js`.
- The Warden and enemies are animated procedurally (no Mixamo rig); see `Docs/Defaults.md`.
- The 300-enemy number comes from a batch-mode test; confirm in the Profiler on the target PC.
- Play-mode tests share PlayerPrefs with the editor: wrap anything that saves in `RecordGuard`.
- The boss's entrance stops time: long tests call `SceneSmokeTests.NoBoss()` (in `KeepAlive`), or a wait on a physics step hangs.
- New PlayerPrefs keys must be added to `RecordGuard`, or tests overwrite the player's progress.
- Turkish text lives in `LocTable`: a key used twice there throws when the table loads (check with `grep -o '^ *{ "[^"]*",' LocTable.cs | sort | uniq -d`).
- The fonts' `OFL.txt` licence files are not in the repository yet (Docs/Credits.md).
- The boss, portal and stage sounds are synthesised placeholders (`Tools/Audio/make_boss_sfx.js`); the balance numbers come from an autopilot probe, not from play.
