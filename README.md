# Hookfall

**Team:** Esad Yesilyurt (solo): game design, programming, AI design, art and audio integration, production.
*Game Studio: AI in Game Development*, Istanbul Kent University, Fall 2026, final project.

**Pitch:** a fast 3D survivor-like where you swing between floating islands with a grappling hook, your weapons fire only while you fly, and an ancient stone on the tower bargains with you through a language model running on your own PC.

## 1. How to run the build (clean Windows PC)

1. Download `Hookfall_Final_Build.zip` and extract it anywhere (about 1.7 GB; the language model is inside).
2. Open the extracted folder and run `Hookfall.exe`. Nothing else needs to be installed: no Unity, no Python, no internet, no API key.
3. If Windows SmartScreen warns about an unknown app, choose **More info**, then **Run anyway**.
4. The first run starts the tutorial. After it, press **Play** in the main menu to start a run.
5. Quit from the main menu (**Quit**) or pause with **Esc** and choose **Quit to menu**.

Requirements: Windows 10 or 11, 64-bit, a CPU with AVX (any PC from the last ten years), 8 GB RAM (the model uses about 1.8 GB), a graphics card with DirectX 12.

## 2. Controls

| Input | Action |
| --- | --- |
| Mouse | Aim and turn the camera |
| Left mouse button | Throw the hook at an island; hold to swing, release to fly on |
| Right mouse button | The character's own ability (the Warden's Zip: a power swing that reels in) |
| W A S D | Walk on islands; strafe in the air; W/S climb or slide on the rope |
| Space | Jump; wall jump; one double jump per flight |
| Left Shift | Dash in the air, once per flight |
| E | Open a chest, use an altar (the boss, a mini boss, the Heartstone) |
| 1 / 2 / 3 or click | Pick a level-up card or a chest item |
| Esc | Pause |

Attacks are automatic and fire only while you are airborne. The tutorial teaches every control on the first run.

## 3. The AI feature: the Heartstone oracle

**Local, model in the build.** On top of the central tower stands the Heartstone's altar. Once per stage the player presses **E** there and types a wish ("I am too slow", "too many bats", "make me stronger"). The game sends the wish and a summary of the run (minute, health, level, kills, stage) to **Qwen2.5-1.5B-Instruct** (Q4_K_M GGUF, Apache 2.0), which runs on the player's CPU through **LLM for Unity 3.0.3** (Apache 2.0, on llama.cpp, MIT). For each prayer the code offers two of the five prices at random. The model proposes a bargain as JSON: a boon (one of the game's stats, power 1 to 3) and a price (more bats, more wyverns, golems, an elite wave or tougher enemies). The code checks every field before using it, then the boon is applied and the price changes the next waves.

- **The model proposes, the code decides:** a llama.cpp grammar limits the reply to the allowed names; `OracleBargain.Parse` still refuses unknown names, clamps the power to 1 to 3, strips rich-text tags and cuts the line to 160 characters.
- **Fallback:** with no model file, an error, a refused reply or no reply in 15 seconds, a keyword fallback picks the boon from the wish (English and Turkish words) with written lines. The game never waits on the model.
- **No frozen frames:** the call is async; the world is paused on the altar screen and "The Heartstone is listening..." animates while the model works.
- **Measurements:** every call writes its time and the process memory to `oracle_metrics.csv` in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Hookfall\`.
- **No keys:** nothing runs in the cloud; the game needs no account or API key.

**Setting it up from the repository** (the model and LLM for Unity's native libraries are not in git, they are too large):

1. Open the project once in Unity 6000.4.0f1; LLM for Unity downloads its llama.cpp libraries into `Assets/StreamingAssets/LlamaLib-v2.0.5` by itself.
2. Download `qwen2.5-1.5b-instruct-q4_k_m.gguf` (1.1 GB) from huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF and put it in `Assets/StreamingAssets/`.
3. Without the model file the game still plays; the Heartstone answers with the written fallback.

Code: `Assets/_Hookfall/Scripts/AI/` (`HeartstoneOracle`, `OracleBargain`, `OraclePrice`), `Scripts/UI/OracleUI.cs`, the prices in `Scripts/Enemies/EnemyDirector.cs` (`ApplyOraclePrice`), the altar in `Scripts/World/Altars.cs`. Tests: `Tests/PlayMode/OracleTests.cs`.

## 4. Unity version and packages

Unity **6000.4.0f1**, Universal Render Pipeline 17.4.

| Package | Used for |
| --- | --- |
| LLM for Unity 3.0.3 (`ai.undream.llm`, git) | Runs the local language model |
| Input System 1.19.0 | All input |
| Cinemachine 3.1.7 | The orbit camera |
| Universal RP 17.4.0, Shader Graph | Toon shading and outlines |
| uGUI 2.0.0 with TextMeshPro | Every screen, built from code |
| Unity Gaming Services: Authentication 3.8.1, Leaderboards 2.3.4 | The online leaderboard |
| AI Navigation 2.0.11, Timeline 1.8.11, Test Framework 1.6.0 | Unity packages used by the project and its tests |

To rebuild the scenes from code: **Hookfall > Build All Scenes**. To build the player: **Hookfall > Build Windows Player** (output `Builds/Hookfall_Windows`).

## 5. Known bugs

- The leaderboard needs the internet; offline, it shows an "Offline" line instead of scores, and the game plays on.
- On a slow CPU the model may take longer than 15 seconds; the Heartstone then answers with the written fallback.
- The model writes poor Turkish and sometimes answers in English while the game is in Turkish; its lines are best in English. It sometimes misses an indirect wish.
- The build has been tested on one PC only (Windows 10, RTX 2060).

## AI use

Code, models, shaders and documents were made with the help of Claude and Claude Code (Anthropic); every AI-assisted script says so in its header comment, and every use is logged in `Docs/PromptLog.md`. Third-party assets and their licences are listed in `Docs/Credits.md`, the licence texts are in `Docs/Licences/`. No audio is AI-generated.
