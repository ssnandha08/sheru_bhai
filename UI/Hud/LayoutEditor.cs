using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sheru.UI
{
    /// <summary>
    /// HUD layout editor (section 14): toggle edit mode → drag any registered control to move it;
    /// positions persist in PlayerPrefs; presets Default / LeftHanded / Compact / Large.
    /// </summary>
    public static class LayoutEditor
    {
        private const string PrefsKey = "sheru.hudLayout.v1";

        public static bool Editing { get; private set; }

        [Serializable] private class Entry { public string id; public float x, y; }
        [Serializable] private class Layout { public List<Entry> entries = new List<Entry>(); }

        private static Layout _current = new Layout();
        private static HudController _hud;

        public static void Toggle(HudController hud)
        {
            _hud = hud;
            if (Editing) { Save(hud); Editing = false; ClearDraggers(hud); hud.ShowToast("Layout saved", 1.5f); }
            else
            {
                Editing = true;
                AttachDraggers(hud);
                hud.ShowToast("EDIT MODE — drag controls, tap L to save", 4f);
            }
        }

        private static void AttachDraggers(HudController hud)
        {
            foreach (var (t, _) in hud.Movables)
            {
                if (t == null) continue;
                var img = t.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.raycastTarget = true;
                if (t.GetComponent<LayoutDragger>() == null) t.gameObject.AddComponent<LayoutDragger>();
            }
        }

        private static void ClearDraggers(HudController hud)
        {
            foreach (var (t, _) in hud.Movables)
                if (t != null)
                {
                    var d = t.GetComponent<LayoutDragger>();
                    if (d != null) UnityEngine.Object.Destroy(d);
                    // Restore raycast state of pure-visual panels
                    var img = t.GetComponent<UnityEngine.UI.Image>();
                    if (img != null && (t.name == "MissionTracker" || t.name == "Minimap")) img.raycastTarget = false;
                }
        }

        // ------------------------------------------------------------ persistence

        public static void Save(HudController hud)
        {
            _current.entries.Clear();
            foreach (var (t, id) in hud.Movables)
            {
                if (t == null) continue;
                var rt = (RectTransform)t;
                _current.entries.Add(new Entry { id = id, x = rt.anchoredPosition.x, y = rt.anchoredPosition.y });
            }
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_current));
            PlayerPrefs.Save();
        }

        public static void LoadPositions(HudController hud)
        {
            if (!PlayerPrefs.HasKey(PrefsKey)) return;
            try { _current = JsonUtility.FromJson<Layout>(PlayerPrefs.GetString(PrefsKey)) ?? new Layout(); }
            catch { _current = new Layout(); }

            foreach (var (t, id) in hud.Movables)
            {
                if (t == null) continue;
                var e = _current.entries.Find(x => x.id == id);
                if (e != null) ((RectTransform)t).anchoredPosition = new Vector2(e.x, e.y);
            }
        }

        // ------------------------------------------------------------ presets (section 14)

        public static void ApplyPresetByName(string preset)
        {
            switch (preset)
            {
                case "LeftHanded": ApplyMirror(true); break;
                case "Compact": ApplyScale(0.85f); break;
                case "Large": ApplyScale(1.2f); break;
                default: ApplyScale(1f); break; // Default
            }
        }

        /// <summary>Mirrors all movable controls horizontally (left-handed play).</summary>
        private static void ApplyMirror(bool mirror)
        {
            var hud = HudBuilder.Current;
            if (hud == null) return;
            foreach (var (t, _) in hud.Movables)
            {
                if (t == null) continue;
                var rt = (RectTransform)t;
                var p = rt.anchoredPosition;
                rt.anchoredPosition = mirror ? new Vector2(-p.x, p.y) : new Vector2(Mathf.Abs(p.x), p.y);
            }
        }

        private static void ApplyScale(float scale)
        {
            var hud = HudBuilder.Current;
            if (hud == null) return;
            foreach (var (t, _) in hud.Movables)
                if (t != null) t.localScale = Vector3.one * scale;
        }

        /// <summary>Saves preset name into settings (called from phone menu Settings, Step 8).</summary>
        public static void SetPreset(string preset)
        {
            if (Core.ServiceLocator.TryGet<Core.ISettingsService>(out var s))
            {
                s.Data.activeLayoutPreset = preset;
                s.Save();
            }
            ApplyPresetByName(preset);
        }
    }

    /// <summary>Runtime drag handler active only in layout-edit mode.</summary>
    public sealed class LayoutDragger : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _id = -1;
        private RectTransform _rt;
        private Vector2 _grabOffset;

        private void Awake() => _rt = (RectTransform)transform;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!LayoutEditor.Editing) return;
            _id = eventData.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)_rt.parent, eventData.position, eventData.pressEventCamera, out var local);
            _grabOffset = _rt.anchoredPosition - local;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!LayoutEditor.Editing || eventData.pointerId != _id) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)_rt.parent, eventData.position, eventData.pressEventCamera, out var local);
            _rt.anchoredPosition = local + _grabOffset;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _id) _id = -1;
        }
    }
}
