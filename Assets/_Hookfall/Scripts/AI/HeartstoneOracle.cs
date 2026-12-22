// Hookfall - the Heartstone oracle (course final, 2026-12-20): the game's one runtime AI feature. At the oracle altar
// on the tower top the Warden types a wish; a small language model running on the player's PC (LLMUnity, the GGUF
// file in StreamingAssets) reads the wish and the run so far and proposes a bargain as JSON: a boon and its price.
// The model proposes, the code decides (OracleBargain.Parse). With no model file, an error, a bad reply or no reply
// within the timeout, the written fallback answers instead, so the game never waits on the model. Every call is
// timed and logged with the process memory to oracle_metrics.csv in the persistent data folder (report, A7).
// 2026-12-22, bug fixes: the model leaves with the arena (LLMUnity kept it, and the altars, alive across scenes, one
// more copy each run); the code offers two prices a prayer (the model always took the first of the five); the memory
// is read from Windows (Mono reports 0).
// AI disclosure: written with Claude (Anthropic) on 2026-12-20. Prompts and changes are recorded in Docs/PromptLog.md.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Hookfall.Core;
using Hookfall.Enemies;
using Hookfall.Player;
using Hookfall.Progression;
using Hookfall.World;
using LLMUnity;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Hookfall.AI
{
    public class HeartstoneOracle : MonoBehaviour
    {
        [Tooltip("The GGUF model in StreamingAssets. Without it the oracle answers from the written fallback.")]
        [SerializeField] private string modelFile = "qwen2.5-1.5b-instruct-q4_k_m.gguf";
        [Tooltip("Model layers on the GPU; 0 runs on the CPU only, which every lab PC has.")]
        [SerializeField] private int gpuLayers = 0;
        [SerializeField] private int contextSize = 2048;
        [SerializeField] private int maxReplyTokens = 96;
        [Tooltip("Seconds to wait for the model before the fallback answers.")]
        [SerializeField] private float timeout = 15f;
        [Tooltip("Seconds a price lasts for each point of power.")]
        [SerializeField] private float priceSecondsPerPower = 40f;

        private const string SystemPrompt =
            "You are the Heartstone, an ancient oracle in a game where a Warden swings between sky islands and fights a horde. " +
            "The player makes a wish. You grant ONE boon and demand ONE price. A stronger power (1-3) needs a harsher price. " +
            "Choose the boon that best fits the wish and the run. " +
            "Boons: MaxHealth, Armor, Damage, AttackSpeed, WalkSpeed, FlightSpeed, HookRange, PickupRadius, Regen, XPGain, Luck, Lifesteal. " +
            "Prices: Horde (more small bats), Wyverns (more charging wyverns), Golems (stone golems rise now), " +
            "Elites (an elite wave comes now), Tougher (enemies get more health). Take one of the two prices the message offers. " +
            "If the player is hurt, prefer a price that is not too cruel. You remember earlier bargains of this run. " +
            "line: one short, mysterious sentence (at most 20 words) to the Warden, in the language the message asks for, saying the deal. " +
            "Reply with JSON only.";

        // Only these shapes can come out of the model (llama.cpp grammar); OracleBargain.Parse still checks everything.
        private const string Grammar =
            "root ::= \"{\\\"boon\\\": \\\"\" boon \"\\\", \\\"power\\\": \" power \", \\\"price\\\": \\\"\" price \"\\\", \\\"line\\\": \\\"\" line \"\\\"}\"\n" +
            "boon ::= \"MaxHealth\" | \"Armor\" | \"Damage\" | \"AttackSpeed\" | \"WalkSpeed\" | \"FlightSpeed\" | \"HookRange\" | \"PickupRadius\" | \"Regen\" | \"XPGain\" | \"Luck\" | \"Lifesteal\"\n" +
            "power ::= [1-3]\n" +
            "price ::= {0}\n" +
            "line ::= [^\"\\\\\\n]+\n";

        public static HeartstoneOracle Instance { get; private set; }
        /// <summary>True once the model is loaded and answering; false while loading, or for good without a model.</summary>
        public bool ModelReady { get; private set; }
        public bool Busy { get; private set; }

        private LLM llm;
        private LLMAgent agent;
        private PlayerStats stats;
        private XPSystem xp;
        private EnemyDirector enemies;

        public void Init(PlayerStats playerStats, EnemyDirector director)
        {
            stats = playerStats;
            xp = playerStats != null ? playerStats.GetComponent<XPSystem>() : null;
            enemies = director;
        }

        private void Awake()
        {
            Instance = this;
            // Batch-mode tests never load the model: they check the fallback path, and a 1 GB load would slow every run.
            if (Application.isBatchMode) return;
            string path = Path.Combine(Application.streamingAssetsPath, modelFile);
            if (!File.Exists(path))
            {
                Debug.Log($"Heartstone: no model at {path}; the written fallback answers.");
                return;
            }
            LoadModel();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private async void LoadModel()
        {
            long before = WorkingSetMB();
            var clock = Stopwatch.StartNew();
            try
            {
                var host = new GameObject("Heartstone LLM");
                host.transform.SetParent(transform, false);
                host.SetActive(false);   // set everything before the components wake
                llm = host.AddComponent<LLM>();
                llm.model = modelFile;
                llm.numThreads = -1;
                llm.numGPULayers = gpuLayers;
                llm.contextSize = contextSize;
                llm.dontDestroyOnLoad = false;   // it would keep our root, the Altars, in the next scene
                agent = host.AddComponent<LLMAgent>();
                agent.llm = llm;
                agent.systemPrompt = SystemPrompt;
                agent.numPredict = maxReplyTokens;
                agent.temperature = 0.7f;
                host.SetActive(true);
                await llm.WaitUntilReady();
                ModelReady = true;
                Log("load", clock.ElapsedMilliseconds, WorkingSetMB() - before, "");
            }
            catch (Exception e)
            {
                ModelReady = false;
                Debug.LogWarning($"Heartstone: the model did not load ({e.Message}); the written fallback answers.");
            }
        }

        /// <summary>Asks for a bargain. Always returns one: the model's, checked, or the fallback's.</summary>
        public async Task<OracleBargain> Ask(string wish)
        {
            wish = OracleBargain.Clean(wish);
            Busy = true;
            var clock = Stopwatch.StartNew();
            OracleBargain bargain = null;
            string reason = "no model";
            try
            {
                if (ModelReady && agent != null)
                {
                    string[] prices = TwoPrices();
                    agent.grammar = Grammar.Replace("{0}", $"\"{prices[0]}\" | \"{prices[1]}\"");
                    Task<string> chat = agent.Chat(Prompt(wish, prices));
                    Task first = await Task.WhenAny(chat, Task.Delay(TimeSpan.FromSeconds(timeout)));
                    if (first != chat)
                    {
                        reason = "timeout";
                        agent.CancelRequests();   // the next prayer must not queue behind this one
                    }
                    else
                    {
                        string reply = await chat;
                        bargain = OracleBargain.Parse(reply, stats);
                        if (bargain == null) reason = "rejected: " + OracleBargain.Clean(reply);
                    }
                }
            }
            catch (Exception e)
            {
                reason = "error: " + e.Message;
            }
            finally { Busy = false; }

            if (bargain == null) bargain = OracleBargain.Fallback(wish, stats);
            Log(bargain.FromModel ? "model" : "fallback", clock.ElapsedMilliseconds, WorkingSetMB(),
                bargain.FromModel ? $"{bargain.Boon} x{bargain.Power} / {bargain.Price}" : reason);
            return bargain;
        }

        private static string[] TwoPrices()
        {
            string[] all = Enum.GetNames(typeof(OraclePrice));
            int first = UnityEngine.Random.Range(0, all.Length);
            return new[] { all[first], all[(first + UnityEngine.Random.Range(1, all.Length)) % all.Length] };
        }

        /// <summary>What the model reads: the wish, a short summary of the run and the two prices on offer.</summary>
        private string Prompt(string wish, string[] prices)
        {
            GameManager gm = GameManager.Instance;
            string run = $"minute {(gm != null ? gm.RunTime / 60f : 0f):0.0}, " +
                         $"health {(stats != null ? stats.CurrentHealth : 0f):0}/{(stats != null ? stats.MaxHealth : 0f):0}, " +
                         $"level {(xp != null ? xp.Level : 1)}, kills {(gm != null ? gm.Kills : 0)}, " +
                         $"stage {(StageDirector.Instance != null ? StageDirector.Instance.Stage : 1)}";
            // The line follows the game's language, whatever language the wish is in.
            string language = Loc.Turkish ? "Turkish" : "English";
            return $"Wish: \"{(wish.Length > 0 ? wish : "(silence)")}\"\nRun: {run}\nPrices on offer: {prices[0]} or {prices[1]}.\nWrite the line in {language}.";
        }

        /// <summary>Grants the boon and starts the price.</summary>
        public void Apply(OracleBargain bargain)
        {
            if (bargain == null) return;
            if (stats != null) stats.Apply(bargain.Boon, bargain.Power);
            if (enemies != null) enemies.ApplyOraclePrice(bargain.Price, bargain.Power, PriceSeconds(bargain.Power));
        }

        public float PriceSeconds(int power) => priceSecondsPerPower * power;

        private static long WorkingSetMB()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var counters = new MemoryCounters { size = (uint)Marshal.SizeOf<MemoryCounters>() };
            if (K32GetProcessMemoryInfo(GetCurrentProcess(), ref counters, counters.size)) return (long)counters.workingSet / (1024 * 1024);
#endif
            return 0;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryCounters   // PROCESS_MEMORY_COUNTERS
        {
            public uint size, pageFaults;
            public UIntPtr peakWorkingSet, workingSet, peakPagedPool, pagedPool, peakNonPagedPool, nonPagedPool, pagefile, peakPagefile;
        }

        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] private static extern bool K32GetProcessMemoryInfo(IntPtr process, ref MemoryCounters counters, uint size);
#endif

        private static void Log(string kind, long ms, long memoryMB, string note)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss},{kind},{ms},{memoryMB},\"{note.Replace("\"", "'")}\"";
            Debug.Log("Heartstone metrics: " + line);
            try
            {
                string file = Path.Combine(Application.persistentDataPath, "oracle_metrics.csv");
                if (!File.Exists(file)) File.WriteAllText(file, "time,kind,ms,memory_mb,note\n");
                File.AppendAllText(file, line + "\n");
            }
            catch (IOException) { }
        }
    }
}
