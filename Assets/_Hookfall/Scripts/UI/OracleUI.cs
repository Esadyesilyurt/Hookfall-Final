// Hookfall - the Heartstone's screen (course final, 2026-12-20): the Warden types a wish, waits while the stone
// "listens" (the model runs async, the world is paused, the screen keeps moving), then sees the bargain: the boon,
// the price, the stone's line and who answered (the local model or the old written words). Accept or refuse.
// AI disclosure: written with Claude (Anthropic) on 2026-12-20. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.AI;
using Hookfall.Core;
using Hookfall.Player;
using TMPro;
using UnityEngine;

namespace Hookfall.UI
{
    public class OracleUI : MonoBehaviour
    {
        private static readonly Color StoneColor = new Color(0.55f, 0.85f, 1f);

        public static OracleUI Instance { get; private set; }
        /// <summary>Raised when the screen closes; true once the stone has answered (the altar's prayer is used, accepted or not).</summary>
        public static event System.Action<bool> Closed;

        private GameObject root, askGroup, answerGroup;
        private TMP_InputField wishField;
        private TextMeshProUGUI status, boonText, priceText, lineText, sourceText;
        private OracleBargain bargain;
        private PlayerStats stats;
        private bool waiting;

        private void Awake()
        {
            Instance = this;
            Canvas canvas = UIFactory.Canvas(transform, "Oracle Canvas", 26);
            root = canvas.gameObject;
            UIFactory.Dim(canvas.transform, 0.7f);
            TextMeshProUGUI title = UIFactory.Title(UIFactory.Centre(canvas.transform, "Title", new Vector2(0f, 330f), new Vector2(1300f, 96f)),
                "Text", "THE HEARTSTONE", 64f, StoneColor, TextAlignmentOptions.Center, true, true);
            UIFactory.Stretch((RectTransform)title.transform);
            title.characterSpacing = 10f;

            // Asking: the wish field and its buttons.
            askGroup = UIFactory.Centre(canvas.transform, "Ask", new Vector2(0f, 40f), new Vector2(1100f, 420f)).gameObject;
            UIFactory.Text(UIFactory.Centre(askGroup.transform, "Hint", new Vector2(0f, 150f), new Vector2(1100f, 90f)),
                Loc.T("Speak a wish. The stone grants a boon, and names its price."), 28f, UITheme.TextMuted, TextAlignmentOptions.Center, true);
            RectTransform fieldSlot = UIFactory.Centre(askGroup.transform, "Field", new Vector2(0f, 40f), new Vector2(900f, 72f));
            wishField = UIFactory.InputField(fieldSlot, Loc.T("e.g. I am too slow, the wyverns catch me"), 900f, 72f, 80);
            UIFactory.Stretch((RectTransform)wishField.transform);   // no layout group here: fill the slot
            wishField.onSubmit.AddListener(_ => Pray());
            RectTransform bar = UIFactory.Centre(askGroup.transform, "Buttons", new Vector2(0f, -70f), new Vector2(800f, 66f));
            UIFactory.Row(bar, 30f, 0);
            UIFactory.Button(bar, "Pray", Pray, 330f, 64f, UITheme.ButtonPrimary);
            UIFactory.Button(bar, "Leave", Leave, 330f, 64f);
            status = UIFactory.Text(UIFactory.Centre(askGroup.transform, "Status", new Vector2(0f, -160f), new Vector2(1100f, 50f)),
                "", 30f, StoneColor, TextAlignmentOptions.Center, true);

            // The answer: boon, price, the stone's words, who spoke.
            answerGroup = UIFactory.Centre(canvas.transform, "Answer", new Vector2(0f, 0f), new Vector2(1200f, 520f)).gameObject;
            lineText = UIFactory.Text(UIFactory.Centre(answerGroup.transform, "Line", new Vector2(0f, 190f), new Vector2(1150f, 110f)),
                "", 32f, UITheme.Text, TextAlignmentOptions.Center, true);
            lineText.fontStyle = FontStyles.Italic;
            boonText = UIFactory.Text(UIFactory.Centre(answerGroup.transform, "Boon", new Vector2(0f, 80f), new Vector2(1100f, 56f)),
                "", 36f, UITheme.Heal, TextAlignmentOptions.Center, true);
            priceText = UIFactory.Text(UIFactory.Centre(answerGroup.transform, "Price", new Vector2(0f, 20f), new Vector2(1100f, 56f)),
                "", 32f, UITheme.Danger, TextAlignmentOptions.Center, true);
            sourceText = UIFactory.Text(UIFactory.Centre(answerGroup.transform, "Source", new Vector2(0f, -40f), new Vector2(1100f, 40f)),
                "", 22f, UITheme.TextMuted, TextAlignmentOptions.Center, true);
            RectTransform answerBar = UIFactory.Centre(answerGroup.transform, "Buttons", new Vector2(0f, -130f), new Vector2(800f, 66f));
            UIFactory.Row(answerBar, 30f, 0);
            UIFactory.Button(answerBar, "Accept", Accept, 330f, 64f, UITheme.ButtonPrimary);
            UIFactory.Button(answerBar, "Refuse", Leave, 330f, 64f, UITheme.ButtonDanger);

            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Pauses the game and opens the wish field. False if another screen is open.</summary>
        public bool Open(PlayerStats playerStats)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && !gm.OpenModal(RunState.Oracle)) return false;
            stats = playerStats;
            bargain = null;
            waiting = false;
            wishField.text = "";
            wishField.interactable = true;
            status.text = HeartstoneOracle.Instance != null && HeartstoneOracle.Instance.ModelReady ? ""
                : Loc.T("The stone is half asleep: old words will answer.");
            askGroup.SetActive(true);
            answerGroup.SetActive(false);
            root.SetActive(true);
            wishField.ActivateInputField();
            return true;
        }

        private async void Pray()
        {
            if (waiting || bargain != null || HeartstoneOracle.Instance == null) return;
            waiting = true;
            wishField.interactable = false;
            bargain = await HeartstoneOracle.Instance.Ask(wishField.text);
            waiting = false;
            if (this == null || !root.activeSelf) return;   // left the run while the stone listened
            ShowAnswer();
        }

        private void Update()
        {
            if (!waiting) return;
            int dots = 1 + (int)(Time.unscaledTime * 3f) % 3;
            status.text = Loc.T("The Heartstone is listening") + new string('.', dots);
        }

        private void ShowAnswer()
        {
            askGroup.SetActive(false);
            answerGroup.SetActive(true);
            lineText.text = "\u201C" + bargain.Line + "\u201D";
            string pick = stats != null ? stats.PickText(bargain.Boon) : PlayerStats.NameOf(bargain.Boon);
            boonText.text = Loc.T("Boon") + ":  " + pick + (bargain.Power > 1 ? $"  ×{bargain.Power}" : "");
            priceText.text = Loc.T("Price") + ":  " + PriceText(bargain.Price, bargain.Power);
            sourceText.text = bargain.FromModel ? Loc.T("The local language model read your wish and your run.")
                : Loc.T("The stone was silent: the old written words answered.");
        }

        private static string PriceText(OraclePrice price, int power)
        {
            int seconds = Mathf.RoundToInt(HeartstoneOracle.Instance != null ? HeartstoneOracle.Instance.PriceSeconds(power) : 40f * power);
            switch (price)
            {
                case OraclePrice.Horde: return Loc.F("the horde swells for {0} s", seconds);
                case OraclePrice.Wyverns: return Loc.F("wyverns fill the sky for {0} s", seconds);
                case OraclePrice.Golems: return Loc.F("{0} golems rise on the islands", power);
                case OraclePrice.Elites: return Loc.T("an elite wave comes now");
                default: return Loc.F("enemies are tougher for {0} s", seconds);
            }
        }

        private void Accept()
        {
            if (bargain == null) return;
            HeartstoneOracle.Instance?.Apply(bargain);
            HUD.Announce(Loc.T("The Heartstone's bargain is sealed"), StoneColor);
            Close();
        }

        private void Leave()
        {
            if (waiting) return;
            Close();
        }

        private void Close()
        {
            bool answered = bargain != null;
            root.SetActive(false);
            bargain = null;
            GameManager.Instance?.CloseModal();
            Closed?.Invoke(answered);
        }
    }
}
