// Hookfall - one bargain of the Heartstone: a boon (a stat, 1 to 3 picks of it) for a price (a danger for a while).
// The model only proposes: Parse checks every field against the game's own lists and limits, and Fallback makes a
// bargain from the wish's keywords when there is no model, no reply in time or a reply that fails the checks.
// AI disclosure: written with Claude (Anthropic) on 2026-12-20. Prompts and changes are recorded in Docs/PromptLog.md.
using System;
using Hookfall.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hookfall.AI
{
    public class OracleBargain
    {
        public const int MaxPower = 3;
        public const int MaxLineLength = 160;

        public StatType Boon;
        public int Power;
        public OraclePrice Price;
        public string Line;
        /// <summary>True when the local model made it, false when the written fallback did.</summary>
        public bool FromModel;

        [Serializable]
        private class Reply { public string boon; public int power; public string price; public string line; }

        /// <summary>Reads the model's JSON. Null when anything is missing, unknown or out of range: the code decides.</summary>
        public static OracleBargain Parse(string json, PlayerStats stats)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            int start = json.IndexOf('{'), end = json.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            Reply reply;
            try { reply = JsonUtility.FromJson<Reply>(json.Substring(start, end - start + 1)); }
            catch (ArgumentException) { return null; }
            if (reply == null) return null;

            // Names must be the game's own, matched exactly (no numbers: Enum.TryParse would take "7").
            if (!IsName<StatType>(reply.boon, out StatType boon) || !IsName<OraclePrice>(reply.price, out OraclePrice price)) return null;
            if (stats != null && !stats.Offers(boon)) return null;
            string line = Clean(reply.line);
            if (line.Length < 4) return null;
            return new OracleBargain
            {
                Boon = boon,
                Power = Mathf.Clamp(reply.power, 1, MaxPower),
                Price = price,
                Line = line,
                FromModel = true
            };
        }

        private static bool IsName<T>(string value, out T result) where T : struct, Enum
        {
            result = default;
            return !string.IsNullOrEmpty(value) && Array.IndexOf(Enum.GetNames(typeof(T)), value) >= 0 && Enum.TryParse(value, out result);
        }

        /// <summary>One line of plain text: no rich-text tags, no line breaks, not too long.</summary>
        public static string Clean(string line)
        {
            if (string.IsNullOrEmpty(line)) return "";
            line = line.Replace('<', ' ').Replace('>', ' ').Replace('\n', ' ').Replace('\r', ' ').Trim();
            return line.Length > MaxLineLength ? line.Substring(0, MaxLineLength - 1).TrimEnd() + "…" : line;
        }

        private static readonly (string[] words, StatType stat)[] Keywords =
        {
            (new[] { "speed", "fast", "quick", "slow", "yavaş", "hız", "hiz", "hızlı", "çabuk" }, StatType.FlightSpeed),
            (new[] { "health", "heal", "life", "survive", "sağlık", "iyileş", "hayat" }, StatType.MaxHealth),
            (new[] { "armor", "armour", "defen", "zırh", "zirh", "savun" }, StatType.Armor),
            (new[] { "attack", "shoot", "saldır", "ateş" }, StatType.AttackSpeed),
            (new[] { "xp", "level", "grow", "seviye", "tecrübe", "deneyim" }, StatType.XPGain),
            (new[] { "luck", "lucky", "chest", "şans", "sandık" }, StatType.Luck),
            (new[] { "hook", "rope", "reach", "kanca", "menzil" }, StatType.HookRange),
            (new[] { "drain", "blood", "steal", "kan", "emme" }, StatType.Lifesteal),
            (new[] { "damage", "power", "strong", "kill", "hasar", "güç", "güçlü", "öldür" }, StatType.Damage),
        };

        private static readonly string[] Lines =
        {
            "The stone hums. What you ask is given; what it costs is already on the wind.",
            "Old words answer you, Warden. Take the gift, and mind the sky.",
            "The Heartstone keeps its bargains. So will the horde.",
            "Granted. Every gift from the deep sky casts a shadow."
        };

        private static readonly string[] LinesTurkish =
        {
            "Taş uğulduyor. İstediğin verildi; bedeli çoktan rüzgârda.",
            "Eski sözler cevap veriyor, Muhafız. Armağanı al, gökyüzüne dikkat et.",
            "Kalptaşı pazarlığını tutar. Sürü de tutacak.",
            "Verildi. Derin göğün her armağanı bir gölge düşürür."
        };

        /// <summary>The written bargain: the first keyword the wish holds picks the boon; the price is a random one.</summary>
        public static OracleBargain Fallback(string wish, PlayerStats stats)
        {
            string text = (wish ?? "").ToLowerInvariant();
            StatType boon = StatType.Damage;
            foreach ((string[] words, StatType stat) in Keywords)
            {
                if (Array.Exists(words, w => text.Contains(w))) { boon = stat; break; }
            }
            if (stats != null && !stats.Offers(boon)) boon = StatType.Damage;
            return new OracleBargain
            {
                Boon = boon,
                Power = 2,
                Price = (OraclePrice)Random.Range(0, Enum.GetValues(typeof(OraclePrice)).Length),
                Line = Hookfall.Core.Loc.Turkish ? LinesTurkish[Random.Range(0, LinesTurkish.Length)] : Lines[Random.Range(0, Lines.Length)],
                FromModel = false
            };
        }
    }
}
