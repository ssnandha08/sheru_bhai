using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sheru.Missions;

namespace Sheru.UI
{
    /// <summary>
    /// In-game smartphone UI (section 14): Map, Missions, Contacts, Garage, Vehicles,
    /// Outfits, Gang, Empire, Photos, Music, Shop, Settings, Achievements — 13 tiles.
    /// Built at runtime from procedural sprites; sub-panels wire to live systems.
    /// Also hosts incoming phone calls (Answer / Ignore, section 6).
    /// Opened by the HUD "☎" button or M key (gamepad: dpad down long-press later).
    /// </summary>
    public sealed class PhoneMenu : MonoBehaviour
    {
        public static PhoneMenu Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private GameObject _homePanel, _callPanel;
        private RectTransform _content;
        private TextMeshProUGUI _title, _callText;
        private string _pendingCallMission = "";

        private static readonly (string id, string label)[] Tiles =
        {
            ("map", "MAP"), ("missions", "MISSIONS"), ("contacts", "CONTACTS"),
            ("garage", "GARAGE"), ("vehicles", "VEHICLES"), ("outfits", "OUTFITS"),
            ("gang", "GANG"), ("empire", "EMPIRE"), ("photos", "PHOTOS"),
            ("music", "MUSIC"), ("shop", "SHOP"), ("settings", "SETTINGS"),
            ("achievements", "AWARDS"),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[PhoneMenu]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PhoneMenu>();
        }

        private void Awake()
        {
            BuildHome();
            BuildCallPanel();
            EventBus.Subscribe<PhoneCallEvent>(OnCall);
        }

        private void OnDestroy() => EventBus.Unsubscribe<PhoneCallEvent>(OnCall);

        private void Update()
        {
            // Editor convenience: P key (Input System keyboard — legacy Input is disabled).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame) Toggle();
        }

        // ------------------------------------------------------------ calls (section 6)

        private void OnCall(PhoneCallEvent e)
        {
            if (IsOpen) return;
            _pendingCallMission = e.MissionId;
            var npc = NPCData.Get(e.NpcId);
            _callText.text = $"<b>{npc.displayName}</b> is calling...\n<i>\"{npc.greetingLine}\"</i>";
            _callPanel.SetActive(true);
            if (ServiceLocator.TryGet<GameManager>(out var gm)) gm.SetState(GameState.Cutscene);
        }

        public void AnswerCall()
        {
            _callPanel.SetActive(false);
            ResumeFromCall();
            EventBus.Publish(new DialogueRequestEvent
            { NpcId = FindGiverOf(_pendingCallMission), MissionId = _pendingCallMission });
        }

        public void IgnoreCall()
        {
            _callPanel.SetActive(false);
            ResumeFromCall();
        }

        private void ResumeFromCall()
        {
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State == GameState.Cutscene)
                gm.SetState(GameState.Playing);
        }

        private static string FindGiverOf(string missionId)
        {
            var m = MissionData.Get(missionId);
            return m != null ? m.giverNpcId : "";
        }

        // ------------------------------------------------------------ open/close

        public void Toggle() => IsOpen ? Close() : Open();

        public void Open()
        {
            _homePanel.SetActive(true);
            IsOpen = true;
            if (ServiceLocator.TryGet<GameManager>(out var gm)) gm.Pause();
        }

        public void Close()
        {
            _homePanel.SetActive(false);
            IsOpen = false;
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State == GameState.Paused) gm.Resume();
        }

        // ------------------------------------------------------------ home grid

        private void BuildHome()
        {
            _homePanel = new GameObject("PhoneHome", typeof(RectTransform));
            DontDestroyOnLoad(_homePanel);
            var rt = (RectTransform)_homePanel.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-24f, 0f);
            rt.sizeDelta = new Vector2(520f, 940f);
            _homePanel.SetActive(false);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.08f, 0.1f, 0.96f);

            _title = MakeText(rt, "Title", "SHERU PHONE", new Vector2(0f, 430f), 34f);

            // Grid of tiles (2 columns).
            var gridGo = new GameObject("Grid", typeof(RectTransform));
            gridGo.transform.SetParent(rt, false);
            var gridRt = (RectTransform)gridGo.transform;
            gridRt.anchorMin = new Vector2(0f, 0f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.offsetMin = new Vector2(16f, 70f);
            gridRt.offsetMax = new Vector2(-16f, -30f);
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(230f, 110f);
            grid.spacing = new Vector2(12f, 12f);
            grid.childAlignment = TextAnchor.UpperCenter;

            foreach (var (id, label) in Tiles)
            {
                var tileRt = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
                tileRt.SetParent(gridRt, false);
                var img = tileRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.16f, 0.18f, 0.22f, 1f);
                var btn = tileRt.gameObject.AddComponent<Button>();
                string tileId = id;
                btn.onClick.AddListener(() => OpenTile(tileId));
                var t = MakeText(tileRt, "L", label, Vector2.zero, 24f);
                t.transform.SetParent(tileRt, false);
            }

            // Close button
            var closeRt = MakeButton(rt, "Close", new Vector2(0f, -430f), new Vector2(480f, 56f), "CLOSE", Close);

            // Phone-call button (quick open)
            _content = gridRt;
        }

        // ------------------------------------------------------------ tile routing

        private void OpenTile(string id)
        {
            switch (id)
            {
                case "map":
                    Close();
                    World.MapController.Instance?.Open();
                    break;
                case "missions":
                    ShowMissionLog();
                    break;
                case "contacts":
                    ShowContacts();
                    break;
                case "garage":
                case "vehicles":
                    ShowGarage();
                    break;
                case "outfits":
                    ShowOutfits();
                    break;
                case "shop":
                    ShowShop();
                    break;
                case "settings":
                    ShowSettings();
                    break;
                case "gang":
                    ShowGang();
                    break;
                case "music":
                    Audio.RadioSystem.Instance?.Cycle(); // radio: ON → 5 stations → OFF
                    break;
                case "empire":
                    ShowEmpire();
                    break;
                case "photos":
                case "achievements":
                    // Wired in Steps 13/18 — acknowledge tap for now.
                    EventBus.Publish(new ToastRequestedEvent { MessageKey = $"{id.ToUpper()} — coming online soon", Duration = 1.6f });
                    break;
            }
        }

        private void ShowTitle(string t) => _title.text = t;

        private void ClearTiles()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
                Destroy(_content.GetChild(i).gameObject);
        }

        private void ShowBackButton(System.Action back)
        {
            // Reuse the CLOSE tile position at the bottom of the grid.
            var backRt = new GameObject("BACK", typeof(RectTransform)).GetComponent<RectTransform>();
            backRt.SetParent(_content, false);
            var img = backRt.gameObject.AddComponent<Image>();
            img.color = new Color(0.35f, 0.2f, 0.2f, 1f);
            var btn = backRt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => back?.Invoke());
            var t = MakeText(backRt, "L", "← BACK", Vector2.zero, 24f);
            t.transform.SetParent(backRt, false);
        }

        // --- Missions (section 6 mission log) ---
        private void ShowMissionLog()
        {
            ShowTitle("MISSION LOG");
            ClearTiles();
            var mm = MissionManager.Instance;

            void Row(string missionId, MissionState st)
            {
                var m = MissionData.Get(missionId);
                if (m == null) return;
                var rowRt = new GameObject(m.title, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = st switch
                {
                    MissionState.Active => new Color(0.3f, 0.35f, 0.15f),
                    MissionState.Available => new Color(0.15f, 0.22f, 0.3f),
                    MissionState.Completed => new Color(0.15f, 0.28f, 0.18f),
                    MissionState.Failed => new Color(0.32f, 0.16f, 0.16f),
                    _ => new Color(0.14f, 0.14f, 0.16f)
                };
                var label = MakeText(rowRt, "T", $"{st} · {m.title}", Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.rectTransform.offsetMin = new Vector2(12f, 0f);

                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (st == MissionState.Active) mm?.Pin(missionId);
                    else if (st == MissionState.Failed) mm?.Retry(missionId);
                    else if (st == MissionState.Available)
                    {
                        Close();
                        EventBus.Publish(new DialogueRequestEvent { NpcId = m.giverNpcId, MissionId = missionId });
                    }
                });
            }

            // Grouped listing: active → available → failed → completed (cap 14 rows).
            int shown = 0;
            foreach (var m in MissionData.All)
            {
                if (shown >= 14) break;
                var st = mm != null ? mm.GetState(m.id) : MissionState.Locked;
                if (st == MissionState.Active || st == MissionState.Available || st == MissionState.Failed)
                { Row(m.id, st); shown++; }
            }
            foreach (var m in MissionData.All)
            {
                if (shown >= 14) break;
                if (mm != null && mm.GetState(m.id) == MissionState.Completed) { Row(m.id, MissionState.Completed); shown++; }
            }
            if (shown == 0)
            {
                var t = MakeText(_content, "Empty", "No missions yet — find a yellow '!' on the map.", Vector2.zero, 22f);
                t.transform.SetParent(_content, false);
            }
            ShowBackButton(RebuildHome);
        }

        private void ShowContacts()
        {
            ShowTitle("CONTACTS");
            ClearTiles();
            int shown = 0;
            foreach (var npc in NPCData.All)
            {
                if (shown >= 12) break;
                var rowRt = new GameObject(npc.displayName, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.15f, 0.16f, 0.2f);
                int lvl = (int)RelationshipService.Instance.GetLevel(npc.id);
                int pts = RelationshipService.Instance.GetPoints(npc.id);
                var label = MakeText(rowRt, "T", $"{npc.displayName}  ·  {((RelationshipLevel)lvl)} ({pts} pts)", Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                shown++;
            }
            ShowBackButton(RebuildHome);
        }

        private void ShowGarage()
        {
            ShowTitle("GARAGE · VEHICLES");
            ClearTiles();
            int shown = 0;
            foreach (var id in Vehicles.Garage.Instance.Owned)
            {
                if (shown >= 12) break;
                var v = VehicleData.Get(id);
                var rowRt = new GameObject(v.displayName, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.15f, 0.18f, 0.16f);
                var label = MakeText(rowRt, "T", $"{v.displayName} · {v.EffectiveTopSpeed:0} kph", Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                var btn = rowRt.gameObject.AddComponent<Button>();
                string vid = id;
                btn.onClick.AddListener(() =>
                {
                    var focus = FocusTarget.Current;
                    if (focus == null) return;
                    Vehicles.Garage.Instance.Summon(vid, focus.position, focus.forward);
                    Close();
                });
                shown++;
            }
            ShowBackButton(RebuildHome);
        }

        private void ShowOutfits()
        {
            ShowTitle("OUTFITS");
            ClearTiles();
            // Preset slots (section 4: unlimited free presets).
            var list = AvatarCreatorPresets();
            foreach (var name in list)
            {
                var rowRt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.2f, 0.15f, 0.22f);
                var label = MakeText(rowRt, "T", name, Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
            }
            var hint = MakeText(_content, "Hint", "Avatar Creator panel arrives with the avatar system UI pass.\nPresets save via AvatarCreator (unlimited & free).", Vector2.zero, 20f);
            hint.transform.SetParent(_content, false);
            ShowBackButton(RebuildHome);
        }

        private static List<string> AvatarCreatorPresets()
        {
            // Names only — AvatarCreator owns the data.
            var names = new List<string>();
            var serialized = PlayerPrefs.GetString("sheru.avatarPresets", "");
            if (!string.IsNullOrEmpty(serialized))
            {
                // Cheap parse: count entries by marker.
                int count = System.Text.RegularExpressions.Regex.Matches(serialized, "\"name\"").Count;
                for (int i = 0; i < count; i++) names.Add($"Preset {i + 1}");
            }
            if (names.Count == 0) names.Add("(no presets yet)");
            return names;
        }

        private void ShowShop()
        {
            ShowTitle("SHOP · ALL FREE ∞");
            ClearTiles();
            int shown = 0;
            foreach (var kv in VehicleData.Catalog)
            {
                if (shown >= 12) break;
                if (Vehicles.Garage.Instance.Owns(kv.Key)) continue;
                var rowRt = new GameObject(kv.Value.displayName, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.16f, 0.2f, 0.15f);
                var label = MakeText(rowRt, "T", $"BUY  {kv.Value.displayName}", Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                var btn = rowRt.gameObject.AddComponent<Button>();
                string vid = kv.Key;
                btn.onClick.AddListener(() => { Vehicles.Garage.Instance.Buy(vid); ShowShop(); });
                shown++;
            }
            ShowBackButton(RebuildHome);
        }

        // --- Gang roster (section 10) ---
        private void ShowGang()
        {
            ShowTitle("GANG CREW");
            ClearTiles();
            var gang = Empire.GangSystem.Instance;
            if (gang != null)
            {
                int shown = 0;
                foreach (var m in gang.Roster)
                {
                    if (shown >= 10) break;
                    var rowRt = new GameObject(m.name, typeof(RectTransform)).GetComponent<RectTransform>();
                    rowRt.SetParent(_content, false);
                    var img = rowRt.gameObject.AddComponent<Image>();
                    img.color = new Color(0.17f, 0.16f, 0.19f);
                    var label = MakeText(rowRt, "T", $"{m.name} · {m.skill} lv{m.skillLevel} · {m.job}", Vector2.zero, 18f);
                    label.transform.SetParent(rowRt, false);
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    var btn = rowRt.gameObject.AddComponent<Button>();
                    string mid = m.id;
                    // Tap cycles job: Idle → Defence → Driver → Recruiter.
                    btn.onClick.AddListener(() =>
                    {
                        string next = m.job switch
                        {
                            "Idle" => "Defence", "Defence" => "Driver",
                            "Driver" => "Recruiter", _ => "Idle"
                        };
                        gang.Assign(mid, next);
                        ShowGang();
                    });
                    shown++;
                }
                var perk = MakeText(_content, "Perk", $"Defence perk: +{gang.GangSizeBonus} fortress power\nTap a member to rotate their job.", Vector2.zero, 20f);
                perk.transform.SetParent(_content, false);
            }
            ShowBackButton(RebuildHome);
        }

        // --- Empire / Fortress (section 10) ---
        private void ShowEmpire()
        {
            ShowTitle("EMPIRE · FORTRESS");
            ClearTiles();
            var emp = Empire.TerritorySystem.Instance;

            var stats = MakeText(_content, "Stats",
                emp != null ? $"Territories: {emp.OwnedCount}/{emp.Territories.Count}" : "",
                Vector2.zero, 24f);
            stats.transform.SetParent(_content, false);

            foreach (var id in Empire.TerritorySystem.FortressUpgradeIds)
            {
                var rowRt = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.2f, 0.18f, 0.14f);
                int lvl = emp != null ? emp.GetFortressLevel(id) : 0;
                var label = MakeText(rowRt, "T", $"{id.ToUpper()}  ·  lv {lvl}/5", Vector2.zero, 20f);
                label.transform.SetParent(rowRt, false);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                var btn = rowRt.gameObject.AddComponent<Button>();
                string uid = id;
                btn.onClick.AddListener(() => { emp?.UpgradeFortress(uid); ShowEmpire(); });
            }

            var lion = MakeText(_content, "Lion", "Simba Jr. — tap to feed 🦁", Vector2.zero, 22f);
            lion.transform.SetParent(_content, false);
            var lionBtn = lion.gameObject.AddComponent<Button>();
            lionBtn.onClick.AddListener(() =>
            {
                Empire.PetLion.Instance?.Feed();
                Empire.PetLion.Instance?.Train();
            });

            ShowBackButton(RebuildHome);
        }

        private void ShowSettings()
        {
            ShowTitle("SETTINGS");
            ClearTiles();

            if (!ServiceLocator.TryGet<ISettingsService>(out var svc)) { ShowBackButton(RebuildHome); return; }
            var s = svc.Data;

            void Toggle(string label, System.Func<bool> get, System.Action set)
            {
                var rowRt = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
                rowRt.SetParent(_content, false);
                var img = rowRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.15f, 0.17f, 0.2f);
                var t = MakeText(rowRt, "T", "", Vector2.zero, 20f);
                t.transform.SetParent(rowRt, false);
                t.alignment = TextAlignmentOptions.MidlineLeft;
                void Refresh() => t.text = $"{label}: {(get() ? "ON" : "OFF")}";
                Refresh();
                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { set(); svc.Save(); Refresh(); });
            }

            Toggle("Battery Saver", () => s.batterySaver, () => { s.batterySaver = !s.batterySaver; svc.ApplyFpsAndBattery(); });
            Toggle("FPS Counter", () => s.showFpsCounter, () => s.showFpsCounter = !s.showFpsCounter);
            Toggle("Realistic Money", () => s.realisticMoneyMode, () => s.realisticMoneyMode = !s.realisticMoneyMode);
            Toggle("Peaceful Mode (police off)", () => s.peacefulMode, () => s.peacefulMode = !s.peacefulMode);
            Toggle("Chaos Mode (hyper police)", () => s.chaosMode, () => s.chaosMode = !s.chaosMode);
            Toggle("Child-Safe Mode", () => s.childSafeMode, () => s.childSafeMode = !s.childSafeMode);
            Toggle("Reduce Motion", () => s.reduceMotion, () => s.reduceMotion = !s.reduceMotion);
            Toggle("Haptics", () => s.hapticsEnabled, () => s.hapticsEnabled = !s.hapticsEnabled);
            Toggle("Subtitles", () => s.subtitlesEnabled, () => s.subtitlesEnabled = !s.subtitlesEnabled);

            // Graphics preset row (cycles).
            var gRt = new GameObject("gfx", typeof(RectTransform)).GetComponent<RectTransform>();
            gRt.SetParent(_content, false);
            var gImg = gRt.gameObject.AddComponent<Image>();
            gImg.color = new Color(0.2f, 0.18f, 0.14f);
            var gt = MakeText(gRt, "T", "", Vector2.zero, 20f);
            gt.transform.SetParent(gRt, false);
            gt.alignment = TextAlignmentOptions.MidlineLeft;
            void RefreshGfx() => gt.text = $"Graphics: {(s.graphicsPreset < 0 ? "AUTO" : ((GraphicsPreset)s.graphicsPreset).ToString())}";
            RefreshGfx();
            var gBtn = gRt.gameObject.AddComponent<Button>();
            gBtn.onClick.AddListener(() =>
            {
                s.graphicsPreset = s.graphicsPreset >= 3 ? -1 : s.graphicsPreset + 1;
                svc.ApplyGraphicsPreset(s.graphicsPreset >= 0 ? (GraphicsPreset)s.graphicsPreset
                    : DeviceTierDetector.ToPreset(DeviceTierDetector.LastDetected), applyQuality: true);
                svc.Save();
                RefreshGfx();
            });

            ShowBackButton(RebuildHome);
        }

        private void RebuildHome()
        {
            ShowTitle("SHERU PHONE");
            ClearTiles();
            foreach (var (id, label) in Tiles)
            {
                var tileRt = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
                tileRt.SetParent(_content, false);
                var img = tileRt.gameObject.AddComponent<Image>();
                img.color = new Color(0.16f, 0.18f, 0.22f, 1f);
                var btn = tileRt.gameObject.AddComponent<Button>();
                string tileId = id;
                btn.onClick.AddListener(() => OpenTile(tileId));
                var t = MakeText(tileRt, "L", label, Vector2.zero, 24f);
                t.transform.SetParent(tileRt, false);
            }
        }

        // ------------------------------------------------------------ call panel

        private void BuildCallPanel()
        {
            _callPanel = new GameObject("CallPanel", typeof(RectTransform));
            DontDestroyOnLoad(_callPanel);
            var rt = (RectTransform)_callPanel.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(720f, 320f);
            _callPanel.SetActive(false);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.09f, 0.96f);

            var ring = MakeText(rt, "Ring", "☎ INCOMING CALL", new Vector2(0f, 110f), 34f);
            ring.color = new Color(0.4f, 1f, 0.5f);

            _callText = MakeText(rt, "Caller", "...", new Vector2(0f, 20f), 26f);
            _callText.enableWordWrapping = true;

            MakeButton(rt, "Answer", new Vector2(-140f, -100f), new Vector2(240f, 66f), "ANSWER", AnswerCall);
            MakeButton(rt, "Ignore", new Vector2(140f, -100f), new Vector2(240f, 66f), "IGNORE", IgnoreCall);
        }

        // ------------------------------------------------------------ helpers

        private static TextMeshProUGUI MakeText(Transform parent, string name, string content, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(480f, 60f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = MakeText(rt, "L", label, Vector2.zero, 26f);
            t.transform.SetParent(rt, false);
            t.color = Color.black;
            return btn;
        }
    }
}
