// Hookfall - records footage for the trailer and the gameplay video from the running game (course final, 2026-12-22):
// an autopilot throws the real hook and swings from island to island, prays to the Heartstone (the real local model
// answers) and fights the boss. Every frame is rendered at 1080p60 and piped to ffmpeg; every sound the AudioManager
// starts is logged with its frame, to be laid under the picture afterwards (batch mode renders no sound).
// Runs only when HOOKFALL_TRAILER_DIR names an output folder; HOOKFALL_TRAILER_SHOTS picks the shots
// (swing,clean,oracle,boss,session) and HOOKFALL_TRAILER_SECONDS their length. Needs graphics (no -nographics) and ffmpeg in the path.
// The autopilot is a stand-in for a player: it gets a mid-run build and is healed, and the session shot thins the boss's health
// to fit a whole run, menu to end screen, into three minutes.
// AI disclosure: written with Claude (Anthropic) on 2026-12-22. Prompts and changes are recorded in Docs/PromptLog.md.
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace Hookfall.Tests
{
    public class TrailerCapture
    {
        private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        private readonly RecordGuard record = new RecordGuard();
        private FrameRecorder recorder;
        private GameObject player;
        private Rigidbody body;
        private Component stats, hook, levelUp, controller;
        private object gm, stage;
        private Transform aim;
        private Component orbit;
        private float yaw, yawVelocity, thrownAt, pickAt = -1f;

        [SetUp] public void SaveRecord() => record.Save();
        [TearDown] public void RestoreRecord()
        {
            if (recorder != null) recorder.Stop();
            Time.captureFramerate = 0;
            record.Restore();
        }

        private static string Folder => Environment.GetEnvironmentVariable("HOOKFALL_TRAILER_DIR");
        private static float Seconds => float.TryParse(Environment.GetEnvironmentVariable("HOOKFALL_TRAILER_SECONDS"), out float s) ? s : 45f;
        private static Type T(string name) => Type.GetType("Hookfall." + name + ", Assembly-CSharp");
        private static object Get(object target, string name)
        {
            Type type = target.GetType();
            for (Type t = type; t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
                if (p != null) return p.GetValue(target);
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target);
            }
            throw new MissingMemberException(type.Name, name);
        }
        private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Any).Invoke(target, args);
        private string State => Get(gm, "State").ToString();

        [UnityTest, Timeout(3600000)]
        public IEnumerator Shots()
        {
            if (string.IsNullOrEmpty(Folder)) Assert.Ignore("Set HOOKFALL_TRAILER_DIR to record footage.");
            Directory.CreateDirectory(Folder);
            LogAssert.ignoreFailingMessages = true;
            string shots = Environment.GetEnvironmentVariable("HOOKFALL_TRAILER_SHOTS") ?? "swing,oracle,boss";
            if (shots.Contains("swing")) yield return Swing("swing");
            if (shots.Contains("clean")) yield return Swing("clean");   // without the HUD
            if (shots.Contains("oracle")) yield return Oracle();
            if (shots.Contains("boss")) yield return BossFight();
            if (shots.Contains("session")) yield return Session();
            if (shots.Contains("measure")) yield return Measure();
        }

        // ---------- The shots ----------

        private IEnumerator Swing(string name)
        {
            yield return Arena(240f);
            body.position = player.transform.position = new Vector3(0f, 48f, -62f);
            body.linearVelocity = new Vector3(24f, 4f, 0f);
            yield return Fly(3f);
            if (name == "clean") foreach (Canvas canvas in Find("UI.HUD").GetComponentsInChildren<Canvas>()) canvas.enabled = false;
            recorder.Begin(Path.Combine(Folder, name));
            yield return Fly(Seconds);
            recorder.Stop();
        }

        private IEnumerator Oracle()
        {
            yield return Arena(150f);
            recorder.Begin(Path.Combine(Folder, "oracle"));
            yield return Pray(Environment.GetEnvironmentVariable("HOOKFALL_TRAILER_WISH") ?? "I am too slow, let me fly faster");
            yield return Fly(12f);
            recorder.Stop();
        }

        private IEnumerator BossFight()
        {
            yield return Arena(200f);
            yield return FlyTo((Vector3)Get(Find("World.IslandGenerator"), "TowerTop") + new Vector3(0f, 1.2f, -3f));
            recorder.Begin(Path.Combine(Folder, "boss"));
            yield return Fight(Seconds, 1f);
            recorder.Stop();
        }

        /// <summary>One whole run, menu to end screen and back: two stages, a prayer on each, the boss between them.</summary>
        private IEnumerator Session()
        {
            Time.captureFramerate = 60;
            PlayerPrefs.SetInt("hf_tutorial_done", 1);
            PlayerPrefs.SetString("hf_character", "Warden");
            T("Core.Loc").GetProperty("Turkish").SetValue(null, false);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            recorder = FrameRecorder.Create();
            recorder.Begin(Path.Combine(Folder, "session"));
            yield return Hold(4f);
            Component menu = Find("UI.MainMenuUI");
            Call(menu, "OnPlay");
            yield return Hold(2.5f);
            object warden = null;
            foreach (object c in (IEnumerable)Get(menu, "characters")) if ((string)Get(c, "id") == "Warden") warden = c;
            Call(menu, "Choose", warden);
            yield return null;
            yield return null;
            Bind(150f);
            float abyss = (float)Get(Find("World.IslandGenerator"), "AbyssKillHeight");
            Call(Find("AI.HeartstoneOracle"), "LoadModel");
            yield return Fly(26f);
            yield return Pray("I am too slow, the wyverns catch me");
            yield return Fly(14f);
            yield return Fight(32f, 0.3f);

            for (float t = 0f; t < 20f && Get(stage, "Portal") as UnityEngine.Object == null; t += Time.unscaledDeltaTime) { Hover(); yield return null; }
            for (float t = 0f; t < 5f; t += Time.unscaledDeltaTime) { Hover(); yield return null; }   // it rises, the boss's chest opens
            object portal = Get(stage, "Portal");
            for (float t = 0f; t < 12f && Get(stage, "Current").ToString() == "Portal"; t += Time.unscaledDeltaTime)
            {
                if (Playing()) Toward((Vector3)Get(portal, "Centre"));
                yield return null;
            }
            while (State != "Playing" || (int)Get(stage, "Stage") < 2) yield return null;
            yield return Fly(9f);
            yield return Pray("The horde is hurting me, keep me alive");
            yield return Fly(9f);

            // The end: no more hooks, and the abyss takes the Warden.
            Call(stats, "SetAbyssKillHeight", abyss);
            for (float t = 0f; t < 25f && State != "Dead"; t += Time.unscaledDeltaTime)
            {
                if (Playing() && !(bool)Get(controller, "IsAirborne")) body.linearVelocity = new Vector3(body.position.x, 0f, body.position.z).normalized * 16f + Vector3.up * 14f;
                yield return null;
            }
            yield return Hold(6f);
            Call(gm, "QuitToMenu");
            yield return Hold(2.5f);
            recorder.Stop();
        }

        /// <summary>Twelve wishes to the real model, timed (the report's table), then back to the menu: nothing may stay behind.</summary>
        private IEnumerator Measure()
        {
            yield return Arena(150f);
            Time.captureFramerate = 0;
            Component oracle = Find("AI.HeartstoneOracle");
            for (float limit = Time.realtimeSinceStartup + 60f; !(bool)Get(oracle, "ModelReady") && Time.realtimeSinceStartup < limit;) { Hover(); yield return null; }
            string[] wishes =
            {
                "I am too slow", "make me stronger", "the bats are killing me", "I want more items", "my rope is too short", "let me level up faster",
                "\u00e7ok yava\u015f\u0131m", "daha \u00e7ok hasar istiyorum", "can\u0131m hemen bitiyor", "kancam yeti\u015fmiyor", "\u015fans\u0131m k\u00f6t\u00fc", "asdf"
            };
            for (int i = 0; i < wishes.Length; i++)
            {
                T("Core.Loc").GetProperty("Turkish").SetValue(null, i >= 6);
                var ask = (System.Threading.Tasks.Task)Call(oracle, "Ask", wishes[i]);
                while (!ask.IsCompleted) { Hover(); yield return null; }
                object b = ask.GetType().GetProperty("Result").GetValue(ask);
                Debug.Log($"[Hookfall] Trailer measure: {wishes[i]} | {Get(b, "FromModel")} | {Get(b, "Boon")} x{Get(b, "Power")} | {Get(b, "Price")} | {Get(b, "Line")}");
            }
            recorder.Stop();
            Call(gm, "QuitToMenu");
            yield return Hold(1f);
            Assert.IsNull(Find("World.Altars"), "the altars and the model must leave with the arena");
        }

        // ---------- Pieces of the shots ----------

        private static IEnumerator Hold(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>To the tower top, the wish typed, the real model's answer (or the fallback's, said on screen), accepted.</summary>
        private IEnumerator Pray(string wish)
        {
            Vector3 top = (Vector3)Get(Find("World.IslandGenerator"), "TowerTop");
            yield return FlyTo(top + new Vector3(0.3f, 1.1f, 0.3f));
            for (float t = 0f; t < 1.3f || State != "Playing"; t += Time.unscaledDeltaTime) { Playing(); Look(225f, 14f); yield return null; }

            Component oracle = Find("AI.HeartstoneOracle"), ui = Find("UI.OracleUI");
            recorder.Paused = true;
            for (float limit = Time.realtimeSinceStartup + 60f; !(bool)Get(oracle, "ModelReady") && Time.realtimeSinceStartup < limit;) { Playing(); yield return null; }
            recorder.Paused = false;
            while (!(bool)Call(ui, "Open", stats)) { Playing(); yield return null; }
            object field = Get(ui, "wishField");
            yield return Hold(0.7f);
            for (int i = 1; i <= wish.Length; i++)
            {
                field.GetType().GetProperty("text").SetValue(field, wish.Substring(0, i));
                for (int f = 0; f < 3; f++) yield return null;
            }
            yield return Hold(0.5f);
            Call(ui, "Pray");
            for (float limit = Time.realtimeSinceStartup + 25f; Get(ui, "bargain") == null && Time.realtimeSinceStartup < limit;) yield return null;
            object bargain = Get(ui, "bargain");
            Debug.Log($"[Hookfall] Trailer bargain at {recorder.Seconds:0.0} s: model {Get(bargain, "FromModel")}, {Get(bargain, "Boon")} x{Get(bargain, "Power")}, {Get(bargain, "Price")}, {Get(bargain, "Line")}");
            yield return Hold(5f);
            Call(ui, "Accept");
            body.linearVelocity = new Vector3(-16f, 18f, -16f);
        }

        private IEnumerator Fight(float seconds, float health)
        {
            Call(stage, "SummonBoss");
            object boss = null;
            for (float t = 0f; t < 25f; t += Time.unscaledDeltaTime)
            {
                boss = Get(stage, "Boss");
                if (boss as UnityEngine.Object != null && (bool)Get(boss, "Fighting") && State == "Playing") break;
                Playing();
                yield return null;
            }
            Type enemy = T("Enemies.EnemyBase");
            enemy.GetField("healthMultiplier", Any).SetValue(boss, (float)Get(boss, "healthMultiplier") * health);
            enemy.GetProperty("Health").SetValue(boss, Get(boss, "MaxHealth"));
            Vector3 centre = (Vector3)Get(stage, "ArenaCentre");
            for (float t = 0f; boss as UnityEngine.Object != null && !(bool)Get(boss, "IsDead"); )
            {
                if (Playing())
                {
                    t += Time.deltaTime;
                    if (t > seconds && health >= 1f) yield break;
                    if (t > seconds) enemy.GetProperty("Health").SetValue(boss, 1f);   // the next hit ends it
                    Vector3 to = ((Component)boss).transform.position - body.position;
                    float a = t * 0.75f;
                    Toward(centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (22f + Mathf.Sin(t * 0.5f) * 4f) + Vector3.up * (Mathf.Sin(t * 0.8f) * 6f));
                    Look(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 8f);
                    yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
                yield return null;
            }
        }

        private void Toward(Vector3 target)
        {
            Vector3 wanted = Vector3.ClampMagnitude((target - body.position) * 2.5f, 28f);
            body.linearVelocity = Vector3.Lerp(body.linearVelocity, wanted, 6f * Time.deltaTime);
            if (new Vector2(wanted.x, wanted.z).magnitude > 6f) yaw = Mathf.SmoothDampAngle(yaw, Mathf.Atan2(wanted.x, wanted.z) * Mathf.Rad2Deg, ref yawVelocity, 0.4f);
            Look(yaw, 12f);
        }

        private IEnumerator FlyTo(Vector3 target)
        {
            Call(hook, "Release");
            for (float t = 0f; t < 14f && Vector3.Distance(body.position, target) > 1.3f; t += Time.unscaledDeltaTime)
            {
                // From above, so no island or parapet stands in the way.
                Vector3 flat = target - body.position;
                flat.y = 0f;
                if (Playing()) Toward(target + Vector3.up * Mathf.Clamp(flat.magnitude - 1.5f, 0f, 14f));
                yield return null;
            }
            body.linearVelocity = Vector3.zero;
        }

        // ---------- Set-up ----------

        private static Component Find(string type) => (Component)UnityEngine.Object.FindAnyObjectByType(T(type), FindObjectsInactive.Include);

        private IEnumerator Arena(float runSeconds)
        {
            Time.captureFramerate = 60;
            PlayerPrefs.SetInt("hf_tutorial_done", 1);
            PlayerPrefs.SetString("hf_character", "Warden");
            T("Core.Loc").GetProperty("Turkish").SetValue(null, false);
            SceneManager.LoadScene("Arena");
            yield return null;
            yield return null;
            Bind(runSeconds);
            Component oracle = Find("AI.HeartstoneOracle");
            Call(oracle, "LoadModel");   // batch mode skips it; the footage shows the real model
            recorder = FrameRecorder.Create();
            yield return Wait(5f);   // the altars and the first of the horde
        }

        private void Bind(float runSeconds)
        {
            player = GameObject.Find("Player");
            body = player.GetComponent<Rigidbody>();
            stats = player.GetComponent(T("Player.PlayerStats"));
            hook = player.GetComponent(T("Player.GrappleHook"));
            controller = player.GetComponent(T("Player.PlayerController"));
            levelUp = player.GetComponent(T("Progression.LevelUpSystem"));
            gm = T("Core.GameManager").GetProperty("Instance").GetValue(null);
            stage = T("World.StageDirector").GetProperty("Instance").GetValue(null);
            Call(stats, "SetAbyssKillHeight", -100000f);
            gm.GetType().GetProperty("RunTime").SetValue(gm, runSeconds);
            stage.GetType().GetProperty("StageTime").SetValue(stage, runSeconds);
            Component director = Find("Enemies.EnemyDirector");
            director.GetType().GetField("minFps", Any).SetValue(director, 0f);   // recording is slow, the game is not

            Component combat = player.GetComponent(T("Combat.CombatSystem"));
            Type reward = T("Combat.ChestReward"), statType = T("Player.StatType");
            string[] build = { "PF_Item_HomingSparks", "PF_Item_SkyboltCrossbow", "PF_Item_ChainLightning", "PF_Item_Starfall" };
            foreach (Component prefab in (IList)Get(combat, "itemPrefabs"))
                if (Array.IndexOf(build, prefab.name) >= 0)
                    Call(combat, "Claim", Activator.CreateInstance(reward, Get(prefab, "Rarity"), prefab, true, 3, Enum.ToObject(statType, 0)), stats, null);
            foreach (Component item in (IList)Get(combat, "Items")) Call(item, "SetLevel", 3);

            // The real hook, aimed by the autopilot instead of the screen centre.
            aim = new GameObject("Trailer Aim").transform;
            hook.GetType().GetField("aimSource", Any).SetValue(hook, aim);
            foreach (Component c in Find("Player.CameraRig").GetComponents<Component>())
                if (c.GetType().Name == "CinemachineOrbitalFollow") orbit = c;
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { Hover(); yield return null; }
        }

        private void Hover()
        {
            Playing();
            if (Time.timeScale > 0f && body.position.y < 12f) Lift(16f);
        }

        private void Keep()
        {
            float max = (float)Get(stats, "MaxHealth");
            if ((float)Get(stats, "CurrentHealth") < max * 0.45f) stats.GetType().GetProperty("CurrentHealth").SetValue(stats, max);
        }

        /// <summary>Keeps the Warden alive and answers level-ups after a look at the cards. True while the run plays.</summary>
        private bool Playing()
        {
            Keep();
            string state = State;
            if (state == "Playing") { pickAt = -1f; return true; }
            if (state != "LevelUp" && state != "ChestResult") return false;
            if (pickAt < 0f) pickAt = Time.unscaledTime + (state == "LevelUp" ? 1.3f : 2.2f);
            else if (Time.unscaledTime >= pickAt)
            {
                Call(state == "LevelUp" ? levelUp : Find("UI.ChestResultUI"), "Pick", 0);
                pickAt = -1f;
            }
            return false;
        }

        // ---------- The autopilot ----------

        private IEnumerator Fly(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (Playing())
                {
                    Steer(Vector3.zero, 72f, 30f);
                    SwingOn();
                    Vector3 v = body.linearVelocity;
                    if (new Vector2(v.x, v.z).magnitude > 4f) yaw = Mathf.SmoothDampAngle(yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, ref yawVelocity, 0.45f);
                    Look(yaw, 10f);
                }
                yield return null;
            }
            Call(hook, "Release");
        }

        /// <summary>A gentle push round a circle, like a player holding W/A/S/D in the air.</summary>
        private Vector3 Steer(Vector3 centre, float radius, float speed)
        {
            Vector3 from = body.position - centre;
            from.y = 0f;
            Vector3 outward = from.sqrMagnitude > 1f ? from.normalized : Vector3.forward;
            Vector3 heading = (Vector3.Cross(Vector3.up, outward) + outward * Mathf.Clamp((radius - from.magnitude) / 25f, -1f, 1f)).normalized;
            Vector3 flat = body.linearVelocity;
            flat.y = 0f;
            body.linearVelocity += Vector3.ClampMagnitude(heading * speed - flat, 16f * Time.deltaTime);
            return heading;
        }

        private void Lift(float up)
        {
            Vector3 v = body.linearVelocity;
            v.y = Mathf.Max(v.y, up);
            body.linearVelocity = v;
        }

        /// <summary>Throws at an island ahead and above when falling, and lets go on the way up past it.</summary>
        private void SwingOn()
        {
            Vector3 p = body.position, v = body.linearVelocity;
            Vector3 heading = new Vector3(v.x, 0f, v.z).normalized;
            if ((bool)Get(hook, "IsAttached"))
            {
                Vector3 to = (Vector3)Get(hook, "AnchorPoint") - p;
                float held = Time.time - thrownAt;
                if ((held > 0.7f && v.y > 7f && Vector3.Dot(to, heading) < 2f) || held > 2.6f) Call(hook, "Release");
                return;
            }
            if ((bool)Get(hook, "IsOut")) return;
            if (!(bool)Get(controller, "IsAirborne")) { Lift(17f); return; }
            if (v.y > 3f || Time.time - thrownAt < 0.5f) return;

            float range = (float)Get(hook, "MaxRange") - 1f, best = float.MinValue;
            Vector3 target = Vector3.zero;
            foreach (Component island in (IList)T("World.Island").GetField("All").GetValue(null))
            {
                Vector3 point = (Vector3)Get(island, "Top") + Vector3.down * 1.5f, to = point - p;
                if (to.magnitude > range || to.y < 3f) continue;
                float ahead = Vector3.Dot(to.normalized, heading);
                if (ahead < 0.35f) continue;
                float score = ahead + to.magnitude / range * 0.6f;
                if (score > best) { best = score; target = point; }
            }
            if (best > float.MinValue)
            {
                aim.position = p;
                aim.LookAt(target);
                Call(hook, "TryThrow", false);
                if ((bool)Get(hook, "IsOut")) { thrownAt = Time.time; return; }
            }
            if (p.y < 16f) Lift(20f);   // nothing to catch: up again, as the double jump would
        }

        private void Look(float horizontal, float vertical)
        {
            foreach ((string name, float value) in new[] { ("HorizontalAxis", horizontal), ("VerticalAxis", vertical) })
            {
                FieldInfo axis = orbit.GetType().GetField(name);
                object boxed = axis.GetValue(orbit);
                boxed.GetType().GetField("Value").SetValue(boxed, name[0] == 'H' ? Mathf.DeltaAngle(0f, value) : value);
                axis.SetValue(orbit, boxed);
            }
        }
    }

    /// <summary>Renders the main camera after everything has moved, pipes the frame to ffmpeg and logs the sounds.</summary>
    [DefaultExecutionOrder(32000)]
    public class FrameRecorder : MonoBehaviour
    {
        private const int Width = 1920, Height = 1080;
        private Camera cam;
        private RenderTexture target;
        private Texture2D frame;
        private Process ffmpeg;
        private StreamWriter sounds;
        private int frames;
        private float lastReal, owed;
        private Component audioManager;
        private readonly System.Collections.Generic.Dictionary<string, float> heard = new System.Collections.Generic.Dictionary<string, float>();

        /// <summary>Frames are neither drawn nor written.</summary>
        public bool Paused;
        public float Seconds => frames / 60f;

        public static FrameRecorder Create()
        {
            var go = new GameObject("Frame Recorder");
            DontDestroyOnLoad(go);
            return go.AddComponent<FrameRecorder>();
        }

        private void Awake()
        {
            target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        }

        /// <summary>Overlay canvases are never drawn into a texture: they move onto the camera.</summary>
        private void ConvertCanvases()
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
            }
        }

        public void Begin(string path)
        {
            frames = 0;
            owed = 0f;
            lastReal = Time.realtimeSinceStartup;
            heard.Clear();
            ffmpeg = Process.Start(new ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {Width}x{Height} -r 60 -i - -vf vflip -c:v h264_nvenc -preset p5 -rc constqp -qp 16 -pix_fmt yuv420p \"{path}.mp4\"",
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true
            });
            sounds = new StreamWriter(path + ".sounds.csv");
        }

        private void LateUpdate()
        {
            float real = Time.realtimeSinceStartup;
            // The world runs on the capture clock, but screens and cutscenes (time stopped) run on the real one, and so
            // does the wait on the model: there a frame is written as often as it really lasted.
            owed = Time.timeScale == 0f || SceneManager.GetActiveScene().name == "MainMenu" ? owed + (real - lastReal) * 60f : 1f;
            int copies = Mathf.FloorToInt(owed);
            owed -= copies;
            lastReal = real;
            if (copies == 0) return;
            if (ffmpeg == null || Paused) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            cam.targetTexture = target;
            ConvertCanvases();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = target;
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            RenderTexture.active = null;
            byte[] pixels = frame.GetRawTextureData();
            LogSounds();
            for (int i = 0; i < copies; i++) ffmpeg.StandardInput.BaseStream.Write(pixels, 0, pixels.Length);
            frames += copies;
        }

        // The AudioManager notes when it last played each sound: a new time is a sound started on this frame.
        private void LogSounds()
        {
            const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Instance;
            if (audioManager == null) audioManager = (Component)FindAnyObjectByType(Type.GetType("Hookfall.Audio.AudioManager, Assembly-CSharp"));
            if (audioManager == null) return;
            Type type = audioManager.GetType();
            foreach (DictionaryEntry e in (IDictionary)type.GetField("lastPlayed", any).GetValue(audioManager))
            {
                string id = e.Key.ToString();
                if (heard.TryGetValue(id, out float at) && at == (float)e.Value) continue;
                heard[id] = (float)e.Value;
                sounds.WriteLine($"{frames},{id}");
            }
            var wind = (AudioSource)type.GetField("wind", any).GetValue(audioManager);
            if (wind != null && frames % 6 == 0) sounds.WriteLine($"{frames},Wind,{wind.volume.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        public void Stop()
        {
            if (ffmpeg == null) return;
            ffmpeg.StandardInput.Close();
            ffmpeg.WaitForExit();
            ffmpeg = null;
            sounds.Dispose();
            if (cam != null) cam.targetTexture = null;
            Debug.Log($"[Hookfall] Trailer: {frames} frames written");
            Destroy(gameObject);
        }

        private void OnDestroy() => Stop();
    }
}
