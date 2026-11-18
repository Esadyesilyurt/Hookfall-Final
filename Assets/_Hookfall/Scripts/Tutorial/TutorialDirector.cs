// Hookfall - the tutorial (2026-11-15): the guided first run. One short line at a time (with its keys), a glow round
// the part of the HUD it talks about, and a marker on the place it points at. Each step waits for the player to do the
// thing, and Enter skips it. The Warden cannot die here (health tops up, a fall brings him back to the tower), the horde
// waits until the weapons have been shown, XP never reaches a level-up before the level-up step, and the run counts for
// no record. 2026-11-18: the rope (W/S), steering in the air (A/D), power-ups and the mini boss altars are shown, any
// island that breaks under the hook ends the crack step, and the boss is only told about in the last line (the gold it
// takes, the altar on the tower top): no boss fight.
// AI disclosure: written with Claude (Anthropic) on 2026-11-15. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Audio;
using Hookfall.Core;
using Hookfall.Enemies;
using Hookfall.Player;
using Hookfall.Progression;
using Hookfall.UI;
using Hookfall.VFX;
using Hookfall.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hookfall.Tutorial
{
    public class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [Tooltip("The beam that marks the first island to hook.")]
        [SerializeField] private Material beamMaterial;
        [Tooltip("Bats sent at the Warden when the weapons are shown, and the kills that step waits for.")]
        [SerializeField] private int firstBats = 10;
        [SerializeField] private int killsToShow = 6;
        [Tooltip("Metres the rope has to be climbed or let out on the rope step.")]
        [SerializeField] private float ropeChange = 3f;
        [Tooltip("Seconds of steering in the air the steer step waits for.")]
        [SerializeField] private float steerTime = 0.6f;
        [Tooltip("How close to an altar counts as having found it.")]
        [SerializeField] private float altarReach = 12f;
        [Tooltip("Seconds an altar step points before it lets the run go on without the player going there.")]
        [SerializeField] private float altarTime = 14f;
        [SerializeField] private float tipTime = 5f;
        [Tooltip("Seconds the last line (the boss: how much gold, where to call it) stays.")]
        [SerializeField] private float bossWordTime = 8f;
        [SerializeField] private float lastWordTime = 4f;

        private enum Step { Hook, Crack, Fly, Rope, Steer, Weapons, AirMoves, Land, PowerUp, LevelUp, Chest, RightClick, MiniBoss, Tip, End, Boss, Done }

        // Per step: the keys shown, the line (English source text), the HUD element that glows.
        private static readonly string[][] Keys =
        {
            new[] { "LMB" }, new[] { "LMB" }, new[] { "LMB" }, new[] { "W", "S" }, new[] { "A", "D" }, new string[0],
            new[] { "Space", "Shift" }, new string[0], new string[0], new[] { "1", "2", "3" }, new[] { "E" }, new[] { "RMB" },
            new[] { "E" }, new string[0], new string[0], new[] { "E" },
        };
        private static readonly string[] Lines =
        {
            "Hold to hook an island", "Hang on too long and the island cracks", "Let go: you fly",
            "On the rope: W climbs, S lets it out", "A and D steer you in the air", "Weapons fire only in the air",
            "Double jump · dash", "Islands refill Space and Shift, but enemies reach you there",
            "Power-ups float in the air: touch one to use it", "Level up: pick one of three upgrades",
            "Gold opens chests: stand by one and press E", "{0}: your own power",
            "Altars at the edge call a mini boss for gold", "Hit and run: stay in the air", "Survive as long as you can",
            "Collect {0} gold, then call the boss at the top of the tower",
        };
        private static readonly string[] Glows =
        {
            null, null, null, null, null, null, "Abilities", "Abilities", null, null, null, "Zip", null, null, null, "Boss Meter",
        };

        /// <summary>Set to 1 in PlayerPrefs once the last line has been reached (or skipped to): later runs are normal ones.</summary>
        public const string DoneKey = "hf_tutorial_done";

        /// <summary>Set by the main menu while the tutorial has not been finished; the next Arena load runs it.</summary>
        public static bool Requested { get; set; }
        /// <summary>True for the whole tutorial run (no record, no first-run hints).</summary>
        public static bool Active { get; private set; }

        private GrappleHook hook;
        private PlayerStats stats;
        private XPSystem xp;
        private GoldWallet wallet;
        private LevelUpSystem levelUp;
        private EnemyDirector enemies;
        private ChestSpawner chests;
        private PowerUpSpawner powerUps;
        private AudioManager sound;
        private Transform hud;
        private Vector3 start;

        private Step step;
        private float timer, pop, ropeAtStart;
        private int killsAtStart;
        private bool done;
        private Island target;
        private PowerUp power;
        private GameObject beam;

        private GameObject root;
        private RectTransform card, keyRow;
        private TextMeshProUGUI line, progress;
        private Image glow;

        private void Awake()
        {
            if (!Requested) { enabled = false; return; }
            Requested = false;
            Active = true;
        }

        private void OnDestroy()
        {
            if (!enabled) return;
            Active = false;
            HUD.TutorialMarker = null;
        }

        private void Start()
        {
            hook = player.GetComponent<GrappleHook>();
            stats = player.GetComponent<PlayerStats>();
            xp = player.GetComponent<XPSystem>();
            wallet = player.GetComponent<GoldWallet>();
            levelUp = player.GetComponent<LevelUpSystem>();
            enemies = FindAnyObjectByType<EnemyDirector>();
            chests = FindAnyObjectByType<ChestSpawner>();
            powerUps = PowerUpSpawner.Instance;
            sound = FindAnyObjectByType<AudioManager>();
            var hudComponent = FindAnyObjectByType<HUD>();
            hud = hudComponent != null ? hudComponent.transform : null;
            start = player.transform.position;
            stats.SetAbyssKillHeight(-100000f);   // a fall brings the Warden back instead (KeepSafe)
            xp.HoldBelowLevel = true;             // no level-up screen before the level-up step
            if (enemies != null) enemies.Paused = true;
            player.AirJumped += OnAirMove;
            player.Dashed += OnAirMove;
            levelUp.Picked += OnPicked;
            levelUp.Skipped += OnSkipped;
            if (chests != null) chests.ChestOpened += OnChest;
            if (powerUps != null) powerUps.Used += OnPowerUp;
            BuildUI();
            Enter(Step.Hook);
        }

        private void OnDisable()
        {
            if (player == null || hook == null) return;
            player.AirJumped -= OnAirMove;
            player.Dashed -= OnAirMove;
            if (levelUp != null) { levelUp.Picked -= OnPicked; levelUp.Skipped -= OnSkipped; }
            if (chests != null) chests.ChestOpened -= OnChest;
            if (powerUps != null) powerUps.Used -= OnPowerUp;
            if (xp != null) xp.HoldBelowLevel = false;
        }

        private void OnAirMove() { if (step == Step.AirMoves) done = true; }
        private void OnPicked(LevelUpOption option) { if (step == Step.LevelUp) done = true; }
        private void OnSkipped() { if (step == Step.LevelUp) done = true; }
        private void OnChest(Vector3 position, Hookfall.Combat.Rarity rarity) { if (step == Step.Chest) done = true; }
        private void OnPowerUp(PowerUpKind kind) { if (step == Step.PowerUp) done = true; }

        // ---------------------------------------------------------------- the steps

        private void Enter(Step next)
        {
            step = next;
            timer = 0f;
            done = false;
            ropeAtStart = 0f;
            HUD.TutorialMarker = null;
            if (beam != null) Destroy(beam);
            if (step > Step.LevelUp) xp.HoldBelowLevel = false;   // skipped past the level-up step with Enter
            int i = (int)step;
            if (step == Step.Done)
            {
                root.SetActive(false);
                Highlight(null);
                // From here it is a real run: the Warden can die again, and the next run starts without the tutorial.
                IslandGenerator islands = FindAnyObjectByType<IslandGenerator>();
                stats.SetAbyssKillHeight(islands != null ? islands.AbyssKillHeight : -70f);
                if (enemies != null) enemies.Paused = false;
                PlayerPrefs.SetInt(DoneKey, 1);
                PlayerPrefs.Save();
                return;
            }
            ShowLine(i);
            Highlight(Glows[i]);
            switch (step)
            {
                case Step.Hook:
                    target = FirstIsland(start);
                    if (target != null && beamMaterial != null) beam = LightBeam.Build(target.transform, beamMaterial, 40f, 2f, UITheme.Gold);
                    break;
                case Step.Weapons:
                    killsAtStart = GameManager.Instance != null ? GameManager.Instance.Kills : 0;
                    if (enemies != null)
                        for (int b = 0; b < firstBats; b++)
                        {
                            float a = b * Mathf.PI * 2f / firstBats;
                            enemies.SpawnEscort(false, player.transform.position + new Vector3(Mathf.Cos(a) * 18f, 3f, Mathf.Sin(a) * 18f), false);
                        }
                    break;
                case Step.AirMoves:
                    if (enemies != null) enemies.Paused = false;   // the horde comes now
                    break;
                case Step.PowerUp:
                    SpawnPowerUp();
                    break;
                case Step.LevelUp:
                    xp.HoldBelowLevel = false;
                    xp.AddXP(xp.XPToNextLevel - xp.CurrentXP + 0.5f);
                    break;
                case Step.Chest:
                    if (chests != null)
                    {
                        if (chests.Chests.Count == 0) chests.SpawnNow();
                        wallet.Add(chests.CurrentCost);
                    }
                    break;
                case Step.MiniBoss:
                    if (Altars.Instance != null) wallet.Add(Altars.Instance.MiniCost);
                    break;
            }
        }

        private void Next()
        {
            if (sound != null) sound.Play(SoundId.XPPickup);
            Enter(step + 1);
        }

        private void Update()
        {
            if (step != Step.Done) KeepSafe();
            GameManager gm = GameManager.Instance;
            RunState state = gm != null ? gm.State : RunState.Playing;
            float dt = Time.deltaTime;

            if (step != Step.Done)
            {
                // The line is shown over the game, and over the level-up cards on that step; never over a cutscene.
                bool modal = state == RunState.LevelUp || state == RunState.ChestResult;
                root.SetActive(state != RunState.Cutscene && state != RunState.Dead && state != RunState.Paused && (!modal || step == Step.LevelUp));
                card.anchoredPosition = new Vector2(0f, modal ? 470f : 175f);   // under the announcements; over the cards' title in a level-up
                progress.enabled = !modal;
                pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 4f);
                card.localScale = Vector3.one * (1f + 0.12f * pop);
                if (glow != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                    glow.color = UITheme.WithAlpha(UITheme.Gold, 0.45f + 0.55f * pulse);
                }
                if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) { Next(); return; }
            }

            switch (step)
            {
                case Step.Hook:
                    if (target != null) HUD.TutorialMarker = target.Top;
                    if (hook.IsAttached)
                    {
                        target = hook.HeldIsland != null ? hook.HeldIsland : target;
                        Island keep = target;
                        Next();
                        target = keep;   // the Crack step watches the island that was caught
                    }
                    break;
                case Step.Crack:
                    // Whichever island is held cracks and breaks; the hook lets go on its own (Island).
                    if (hook.HeldIsland != null) target = hook.HeldIsland;
                    if (target != null) HUD.TutorialMarker = target.Top;
                    if (AnyBroken()) Next();
                    break;
                case Step.Fly:
                    // The swing often ends back on the tower when the island breaks: then point at a whole island to hook.
                    bool standing = !player.IsAirborne && !hook.IsOut;
                    if (standing && (target == null || target.Broken)) target = FirstIsland(player.transform.position);
                    HUD.TutorialMarker = standing && target != null ? target.Top : (Vector3?)null;
                    timer = player.IsAirborne && !hook.IsOut ? timer + dt : 0f;
                    if (timer >= 1f) Next();
                    break;
                case Step.Rope:
                    // Hooked: climb or let out a few metres of rope. Not hooked: point at an island to hook.
                    if (!hook.IsAttached)
                    {
                        ropeAtStart = 0f;
                        if (target == null || target.Broken) target = FirstIsland(player.transform.position);
                        HUD.TutorialMarker = target != null ? target.Top : (Vector3?)null;
                        break;
                    }
                    HUD.TutorialMarker = null;
                    if (ropeAtStart <= 0f) ropeAtStart = hook.RopeLength;
                    if (Mathf.Abs(hook.RopeLength - ropeAtStart) >= ropeChange) Next();
                    break;
                case Step.Steer:
                    if (player.IsAirborne && Mathf.Abs(player.MoveInput.x) > 0.5f) timer += dt;
                    if (timer >= steerTime) Next();
                    break;
                case Step.Weapons:
                    if (gm != null && gm.Kills - killsAtStart >= killsToShow) Next();
                    break;
                case Step.AirMoves:
                    if (done) Next();
                    break;
                case Step.Land:
                    if (!player.IsAirborne) timer += dt;   // added up, not reset by a hop: bumps used to restart it
                    if (timer >= 0.5f) Next();
                    break;
                case Step.PowerUp:
                    if (done) { Next(); break; }
                    if (power == null) SpawnPowerUp();   // it timed out untouched: another one
                    if (power != null) HUD.TutorialMarker = power.transform.position + Vector3.up;
                    break;
                case Step.LevelUp:
                    if (done && state == RunState.Playing) Next();
                    break;
                case Step.Chest:
                    HUD.TutorialMarker = NearestChest();
                    if (done && state == RunState.Playing) Next();
                    break;
                case Step.RightClick:
                    SignatureAbility ability = SignatureAbility.Current;
                    if (ability != null ? ability.Charges < ability.MaxCharges : hook.IsZipping) Next();
                    break;
                case Step.MiniBoss:
                    Vector3? altar = NearestMiniAltar();
                    HUD.TutorialMarker = altar;
                    timer += dt;
                    bool called = Altars.Instance != null && Altars.Instance.MiniBoss != null;
                    if (called || timer >= altarTime || (altar.HasValue && Vector3.Distance(altar.Value, player.transform.position) <= altarReach)) Next();
                    break;
                case Step.Tip:
                    timer += dt;
                    if (timer >= tipTime) Next();
                    break;
                case Step.End:
                    timer += dt;
                    if (timer >= lastWordTime) Next();
                    break;
                case Step.Boss:
                    // Only told: how much gold, and the altar on the tower top. The player finds the fight later.
                    HUD.TutorialMarker = Altars.BossAltar;
                    timer += dt;
                    if (timer >= bossWordTime) Next();
                    break;
            }
        }

        /// <summary>The tutorial is for learning: the Warden is kept alive, and a fall brings him back to the tower.</summary>
        private void KeepSafe()
        {
            if (stats.CurrentHealth < stats.MaxHealth * 0.3f) stats.Heal(stats.MaxHealth);
            if (player.Body.position.y > start.y - 120f) return;
            hook.Release();
            player.Body.position = start;
            player.transform.position = start;
            player.Body.linearVelocity = Vector3.zero;
        }

        private static bool AnyBroken()
        {
            foreach (Island island in Island.All) if (island.Broken) return true;
            return false;
        }

        /// <summary>A power-up in the open air ahead of the Warden, a short flight away.</summary>
        private void SpawnPowerUp()
        {
            if (powerUps == null) return;
            Vector3 ahead = Camera.main != null ? Camera.main.transform.forward : player.transform.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            power = powerUps.SpawnAt(player.transform.position + ahead.normalized * 12f + Vector3.up * 4f, PowerUpKind.HealingDew);
        }

        /// <summary>An island to hook from a place: an inner island about 30 m off, within the hook's reach, not broken.</summary>
        private static Island FirstIsland(Vector3 from)
        {
            Island best = null;
            float bestScore = float.MaxValue;
            foreach (Island island in Island.All)
            {
                if (island.Kind == IslandKind.Tower || island.Kind == IslandKind.Boss || island.Broken) continue;
                float d = Vector3.Distance(island.Top, from);
                if (d < 15f) continue;
                float score = Mathf.Abs(d - 30f) + (island.Kind == IslandKind.Inner ? 0f : 20f);
                if (score < bestScore) { bestScore = score; best = island; }
            }
            return best;
        }

        private Vector3? NearestChest()
        {
            if (chests == null) return null;
            Vector3? best = null;
            float bestDistance = float.MaxValue;
            foreach (Chest chest in chests.Chests)
            {
                if (chest == null) continue;
                float d = (chest.transform.position - player.transform.position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = chest.transform.position + Vector3.up * 2f; }
            }
            return best;
        }

        private Vector3? NearestMiniAltar()
        {
            if (Altars.Instance == null) return null;
            Vector3? best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform altar in Altars.Instance.MiniAltars)
            {
                if (altar == null) continue;
                float d = (altar.position - player.transform.position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = altar.position + Vector3.up * 3f; }
            }
            return best;
        }

        // ---------------------------------------------------------------- the line and the glow

        private void BuildUI()
        {
            Canvas canvas = UIFactory.Canvas(transform, "Tutorial Canvas", 30);
            root = canvas.gameObject;
            card = UIFactory.Centre(canvas.transform, "Line", new Vector2(0f, 175f), new Vector2(900f, 72f));
            UIFactory.Image(card, Color.white, UISkin.Plaque);
            HorizontalLayoutGroup row = UIFactory.Row(card, 16f, 0);
            row.padding = new RectOffset(26, 26, 10, 10);
            row.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            keyRow = UIFactory.Item(card, "Keys", -1f, 52f);
            UIFactory.Row(keyRow, 8f, 0).childForceExpandHeight = false;
            line = UIFactory.Text(card, "Text", "", 32f, UITheme.Text, TextAlignmentOptions.Center, true);
            line.fontStyle = FontStyles.Bold;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            progress = UIFactory.Text(UIFactory.Rect(card, "Progress", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(600f, 24f)),
                "", 17f, UITheme.TextMuted, TextAlignmentOptions.Center, true);
            progress.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        private void ShowLine(int i)
        {
            for (int c = keyRow.childCount - 1; c >= 0; c--) Destroy(keyRow.GetChild(c).gameObject);
            foreach (string key in Keys[i]) UIFactory.KeyCap(keyRow, key, 48f);
            keyRow.gameObject.SetActive(Keys[i].Length > 0);
            SignatureAbility ability = SignatureAbility.Current;
            string name = ability != null ? SignatureInfo.Name(ability.Kind) : SignatureInfo.Name(SignatureKind.Zip);
            line.text = (Step)i == Step.Boss ? Loc.F(Lines[i], StageDirector.Instance != null ? StageDirector.Instance.GoldTarget : 0) : Loc.F(Lines[i], name);
            progress.text = $"{i + 1} / {Lines.Length}   ·   " + Loc.T("Enter · skip");
            pop = 1f;
        }

        private void Highlight(string name)
        {
            if (glow != null) Destroy(glow.gameObject);
            glow = null;
            Transform target = name != null && hud != null ? FindDeep(hud, name) : null;
            if (target != null) glow = UIFactory.Layer(target, "Tutorial Glow", UISkin.GlowFrame, UITheme.Gold, -16f);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
