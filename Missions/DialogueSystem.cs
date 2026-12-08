using System.Collections;
using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sheru.Missions
{
    /// <summary>
    /// Dialogue UI (section 6): portrait, typed text, EN/Hinglish toggle, choices
    /// (Accept / Decline / Tell me more). Built at runtime — zero assets.
    /// Lines are generated from mission/NPC data with slots so proc-gen works too.
    /// </summary>
    public sealed class DialogueSystem : MonoBehaviour
    {
        public static DialogueSystem Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private GameObject _panel;
        private TextMeshProUGUI _nameLabel, _textLabel;
        private Image _portrait;
        private RectTransform _choicesRow;
        private bool _hinglish;
        private Coroutine _typeRoutine;
        private string _fullText;
        private System.Action _onAccepted, _onDeclined;

        private static readonly string[] MoreLines =
        {
            "Bas itna hi? Aur suno...",
            "Okay okay, detail mein — dhyan se suno.",
            "Ruko, ek aur baat hai important."
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[DialogueSystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DialogueSystem>();
        }

        private void Awake()
        {
            BuildUi();
            EventBus.Subscribe<DialogueRequestEvent>(OnDialogueRequest);
        }

        private void OnDestroy() => EventBus.Unsubscribe<DialogueRequestEvent>(OnDialogueRequest);

        private void OnDialogueRequest(DialogueRequestEvent e) => OpenForNpc(e.NpcId, e.MissionId);

        // ------------------------------------------------------------ public API

        public void OpenForNpc(string npcId, string missionId)
        {
            var npc = NPCData.Get(npcId);
            MissionData mission = string.IsNullOrEmpty(missionId) ? null : MissionData.Get(missionId);

            _portrait.color = npc.portraitColor;
            _nameLabel.text = npc.displayName;

            string body = mission != null ? BriefFor(mission, npc) : ChatFor(npc);
            ShowBody(body);

            // Choices (section 6).
            ClearChoices();
            if (mission != null)
            {
                AddChoice("Accept", () => { Close(); MissionManager.Instance?.Activate(mission.id); });
                AddChoice("Decline", () => { Close(); _onDeclined?.Invoke(); });
                AddChoice("Tell me more", () => ShowBody(MoreFor(mission, npc)));
            }
            else
            {
                AddChoice("Bye!", Close);
            }

            _onAccepted = mission != null ? () => MissionManager.Instance?.Activate(mission.id) : null;

            _panel.SetActive(true);
            IsOpen = true;
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State == GameState.Playing) gm.SetState(GameState.Cutscene);
        }

        public void Close()
        {
            if (_typeRoutine != null) { StopCoroutine(_typeRoutine); _typeRoutine = null; }
            _panel.SetActive(false);
            IsOpen = false;
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State == GameState.Cutscene)
                gm.SetState(GameState.Playing);
        }

        /// <summary>Language toggle (section 14: EN + Hinglish shipped first).</summary>
        public void ToggleLanguage()
        {
            _hinglish = !_hinglish;
            // Re-show last body if open.
            if (IsOpen && _nameLabel != null)
                ShowBody(_hinglish ? _fullText.Replace("[en]", "[hi]") : _fullText);
        }

        // ------------------------------------------------------------ content (slots, section 12/17)

        private string BriefFor(MissionData m, NPCData npc)
        {
            string header = _hinglish ? npc.greetingLine + "\n\n" : npc.greetingLine + "\n\n";
            string body = _hinglish ? HinglishBrief(m) : m.description;
            return header + body;
        }

        private string MoreFor(MissionData m, NPCData npc)
        {
            string hint = _hinglish ? $"Tip: {m.hint}" : m.hint;
            string reward = $"Rewards: {m.rewards.lionCoins} Lion Coins, {m.rewards.xp} XP";
            return $"{hint}\n{reward}";
        }

        private string ChatFor(NPCData npc)
        {
            return _hinglish ? npc.greetingLine : npc.tagline;
        }

        private static string HinglishBrief(MissionData m)
        {
            // Slot-based Hinglish (section 14 language tables expand this later).
            return m.id switch
            {
                "mama_biryani_run" =>
                    "Paanch garam biryani dabbe Old Bazaar mein deliver karne hain — " +
                    "char minute mein, warna thandi ho jayegi! Rickshaw lo aur raste mein " +
                    "rival gang ko chakma do. Aakhri customer... surprise hai.",
                "rao_disguise_contact" =>
                    "Chief Rao wahi customer tha! Unse chai stall par milo aur syndicate " +
                    "ki meeting ka photo khicho. Bina heat ke, samajhdari se.",
                _ => m.description
            };
        }

        // ------------------------------------------------------------ typing effect

        private void ShowBody(string body)
        {
            _fullText = body;
            if (_typeRoutine != null) StopCoroutine(_typeRoutine);
            _typeRoutine = StartCoroutine(TypeText(body));
        }

        private IEnumerator TypeText(string body)
        {
            _textLabel.text = "";
            int i = 0;
            while (i < body.Length)
            {
                // Fast-forward on tap (section 6 typed text).
                int chunk = 2;
                i = Mathf.Min(body.Length, i + chunk);
                _textLabel.text = body.Substring(0, i);
                if (MergedInput.Current.Attack || MergedInput.Current.Interact)
                { _textLabel.text = body; yield break; }
                yield return new WaitForSecondsRealtime(0.018f);
            }
            _typeRoutine = null;
        }

        // ------------------------------------------------------------ runtime UI

        private void BuildUi()
        {
            _panel = new GameObject("DialoguePanel", typeof(RectTransform));
            var rt = (RectTransform)_panel.transform;
            rt.SetParent(null);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(1400f, 340f);
            _panel.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_panel);

            var bgImg = _panel.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.05f, 0.08f, 0.93f);
            bgImg.raycastTarget = true;

            // Portrait block
            var pRt = MakeChild(rt, "Portrait", new Vector2(-560f, 60f), new Vector2(200f, 200f));
            _portrait = pRt.gameObject.AddComponent<Image>();
            _portrait.color = Color.white;

            // Name
            var nRt = MakeChild(rt, "Name", new Vector2(-320f, 140f), new Vector2(600f, 50f));
            _nameLabel = nRt.gameObject.AddComponent<TextMeshProUGUI>();
            _nameLabel.fontSize = 36f;
            _nameLabel.alignment = TextAlignmentOptions.TopLeft;

            // Body text
            var bRt = MakeChild(rt, "Body", new Vector2(-320f, -10f), new Vector2(860f, 220f));
            _textLabel = bRt.gameObject.AddComponent<TextMeshProUGUI>();
            _textLabel.fontSize = 26f;
            _textLabel.alignment = TextAlignmentOptions.TopLeft;
            _textLabel.enableWordWrapping = true;

            // Language toggle
            var langBtn = MakeButton(rt, "Lang", new Vector2(640f, 130f), new Vector2(130f, 54f), "EN/हिं");
            langBtn.onClick.AddListener(ToggleLanguage);

            // Choices row
            var cRt = MakeChild(rt, "Choices", new Vector2(240f, -130f), new Vector2(900f, 70f));
            _choicesRow = cRt;
            var layout = cRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static RectTransform MakeChild(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Button MakeButton(RectTransform parent, string name, Vector2 pos, Vector2 size, string label)
        {
            var rt = MakeChild(parent, name, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.92f);
            var btn = rt.gameObject.AddComponent<Button>();
            var t = MakeChild(rt, "L", Vector2.zero, size);
            var tmp = t.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;
            return btn;
        }

        private void ClearChoices()
        {
            for (int i = _choicesRow.childCount - 1; i >= 0; i--)
                Destroy(_choicesRow.GetChild(i).gameObject);
        }

        private void AddChoice(string label, System.Action onClick)
        {
            var rt = MakeChild(_choicesRow, label, Vector2.zero, new Vector2(240f, 62f));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = MakeChild(rt, "L", Vector2.zero, new Vector2(240f, 62f));
            var tmp = t.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;
        }
    }
}
