// Hookfall - the tutorial (2026-11-15): a guided run started from the main menu, made to show the game to someone
// watching. One short line at a time (with its keys), a glow round the part of the HUD it talks about, and a marker on
// the place it points at. Each step waits for the player to do the thing, and Enter skips it. The Warden cannot die
// here (health tops up, a fall brings him back to the tower), the horde waits until the weapons have been shown, and
// the run counts for no record. After the last line the run simply goes on.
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
        [Tooltip("Seconds the boss fight is talked about before the tutorial lets the run go on.")]
        [SerializeField] private float bossTalkTime = 25f;
        [SerializeField] private float lastWordTime = 4f;

        private enum Step { Hook, Crack, Fly, Weapons, AirMoves, Land, LevelUp, Chest, RightClick, Boss, Fight, End, Done }

        // Per step: the keys shown, the line (English source text), the HUD element that glows.
        private static readonly string[][] Keys =
        {
            new[] { "LMB" }, new[] { "LMB" }, new[] { "LMB" }, new string[0], new[] { "Space", "Shift" }, new string[0], new[] { "1", "2", "3" },
            new[] { "E" }, new[] { "RMB" }, new[] { "E" }, new string[0], new string[0],
        };
        private static readonly string[] Lines =
        {
            "Hold to hook an island", "Hang on too long and the island cracks", "Let go: you fly", "Weapons fire only in the air", "Double jump · dash",
            "On islands you are safe, but unarmed", "Pick an upgrade", "Gold opens chests", "{0}: your own power",
            "Gold earned: call the boss at the tower", "Hit and run: stay in the air", "Climb as high as you can",
        };
        private static readonly string[] Glows =
        {
            null, null, null, "Attack Pill", "Abilities", "Attack Pill", null, null, "Zip", "Boss Meter", null, null,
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
        private AudioManager sound;
        private Transform hud;
        private Vector3 start;

        private Step step;
        private float timer, pop;
        private int killsAtStart;
        private bool done;
        private Island target;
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
            sound = FindAnyObjectByType<AudioManager>();
            var hudComponent = FindAnyObjectByType<HUD>();
            hud = hudComponent != null ? hudComponent.transform : null;
            start = player.transform.position;
            stats.SetAbyssKillHeight(-100000f);   // a fall brings the Warden back instead (KeepSafe)
            if (enemies != null) enemies.Paused = true;
            player.AirJumped += OnAirMove;
            player.Dashed += OnAirMove;
            levelUp.Picked += OnPicked;
            levelUp.Skipped += OnSkipped;
            if (chests != null) chests.ChestOpened += OnChest;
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
        }

        private void OnAirMove() { if (step == Step.AirMoves) done = true; }
        private void OnPicked(LevelUpOption option) { if (step == Step.LevelUp) done = true; }
        private void OnSkipped() { if (step == Step.LevelUp) done = true; }
        private void OnChest(Vector3 position, Hookfall.Combat.Rarity rarity) { if (step == Step.Chest) done = true; }

        // ---------------------------------------------------------------- the steps

        private void Enter(Step next)
        {
            step = next;
            timer = 0f;
            done = false;
            HUD.TutorialMarker = null;
            if (beam != null) Destroy(beam);
            int i = (int)step;
            if (step == Step.Done)
            {
                root.SetActive(false);
                Highlight(null);
                // From here it is a real run: the Warden can die again, and the next run starts without the tutorial.
                IslandGenerator islands = FindAnyObjectByType<IslandGenerator>();
                stats.SetAbyssKillHeight(islands != null ? islands.AbyssKillHeight : -70f);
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
                case Step.LevelUp:
                    xp.AddXP(xp.XPToNextLevel - xp.CurrentXP + 0.5f);
                    break;
                case Step.Chest:
                    if (chests != null)
                    {
                        if (chests.Chests.Count == 0) chests.SpawnNow();
                        wallet.Add(chests.CurrentCost);
                    }
                    break;
                case Step.Boss:
                    StageDirector stage = StageDirector.Instance;
                    if (stage != null) wallet.Add(Mathf.Max(0, stage.GoldTarget - stage.GoldProgress) + 5);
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
                    // The island being held cracks and breaks; the hook lets go on its own (Island).
                    if (target != null) HUD.TutorialMarker = target.Top;
                    if (target != null && target.Broken) Next();
                    break;
                case Step.Fly:
                    // The swing often ends back on the tower when the island breaks: then point at a whole island to hook.
                    bool standing = !player.IsAirborne && !hook.IsOut;
                    if (standing && (target == null || target.Broken)) target = FirstIsland(player.transform.position);
                    HUD.TutorialMarker = standing && target != null ? target.Top : (Vector3?)null;
                    timer = player.IsAirborne && !hook.IsOut ? timer + dt : 0f;
                    if (timer >= 1f) Next();
                    break;
                case Step.Weapons:
                    if (gm != null && gm.Kills - killsAtStart >= killsToShow) Next();
                    break;
                case Step.AirMoves:
                    if (done) Next();
                    break;
                case Step.Land:
                    timer = player.IsAirborne ? 0f : timer + dt;
                    if (timer >= 1.2f) Next();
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
                case Step.Boss:
                    HUD.TutorialMarker = Altars.BossAltar;
                    if (StageDirector.Instance == null || StageDirector.Instance.Boss != null) Next();
                    break;
                case Step.Fight:
                    timer += dt;
                    if (timer >= bossTalkTime || StageDirector.Instance == null || StageDirector.Instance.Boss == null) Next();
                    break;
                case Step.End:
                    timer += dt;
                    if (timer >= lastWordTime) Next();
                    break;
            }
        }

        /// <summary>The tutorial is for watching: the Warden is kept alive, and a fall brings him back to the tower.</summary>
        private void KeepSafe()
        {
            if (stats.CurrentHealth < stats.MaxHealth * 0.3f) stats.Heal(stats.MaxHealth);
            if (player.Body.position.y > start.y - 120f) return;
            hook.Release();
            player.Body.position = start;
            player.transform.position = start;
            player.Body.linearVelocity = Vector3.zero;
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
            line.text = Loc.F(Lines[i], name);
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
