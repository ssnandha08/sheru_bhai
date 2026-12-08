using UnityEngine;
using UnityEngine.UI;

namespace Sheru.UI
{
    /// <summary>
    /// Zero-asset uGUI factory: procedural circle/rounded sprites + panel/text/button builders.
    /// The whole HUD is built from this at runtime, so no prefab or sprite assets are required
    /// (assets, when wanted, can later replace these visuals without touching layout code).
    /// </summary>
    public static class UiFactory
    {
        private static Sprite _circle;
        private static Sprite _rounded;
        private static Sprite _white;

        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                _circle = MakeCircle(128, 0.5f, Color.white);
                return _circle;
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                _rounded = MakeRoundedRect(64, 18, Color.white);
                return _rounded;
            }
        }

        public static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                return _white;
            }
        }

        // ------------------------------------------------------------ builders

        public static RectTransform Panel(Transform parent, string name, Color color, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static RectTransform CircleImage(Transform parent, string name, Color color, Vector2 anchoredPos, float diameter)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(diameter, diameter);
            var img = go.GetComponent<Image>();
            img.sprite = Circle;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string content,
            Vector2 anchoredPos, Vector2 size, float fontSize, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            tmp.color = Color.white;
            return tmp;
        }

        /// <summary>Button with label. onDown/onUp are edge callbacks (pointer down/up).</summary>
        public static TouchButton Button(Transform parent, string name, string label,
            Vector2 anchoredPos, float diameter, Color color,
            System.Action onDown = null, System.Action onUp = null, float fontSize = 20f)
        {
            var rt = CircleImage(parent, name, color, anchoredPos, diameter);
            var btn = rt.gameObject.AddComponent<TouchButton>();
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;

            // Label child (only if label provided)
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(rt, "Label", label, Vector2.zero, new Vector2(diameter, diameter), fontSize);
                t.transform.SetAsLastSibling();
            }

            btn.onDown = onDown;
            btn.onUp = onUp;
            return btn;
        }

        // ------------------------------------------------------------ sprites

        /// <summary>AA circle sprite (alpha only, tintable).</summary>
        public static Sprite MakeCircle(int size, float radiusNormalized, Color tint)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = (size - 1) * 0.5f;
            float r = c * radiusNormalized;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(r - d + 0.5f); // 1px AA edge
                pixels[y * size + x] = new Color32((byte)(tint.r * 255), (byte)(tint.g * 255), (byte)(tint.b * 255), (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Rounded-rect 9-slice sprite.</summary>
        public static Sprite MakeRoundedRect(int size, int radius, Color tint)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance to rounded-rect interior
                float rx = radius;
                float dx = Mathf.Max(Mathf.Abs(x - (size - 1) * 0.5f) - ((size - 1) * 0.5f - rx), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - (size - 1) * 0.5f) - ((size - 1) * 0.5f - rx), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - rx;
                float a = Mathf.Clamp01(-d + 0.5f);
                pixels[y * size + x] = new Color32((byte)(tint.r * 255), (byte)(tint.g * 255), (byte)(tint.b * 255), (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            // 9-slice borders so scaling keeps corners crisp
            float b = radius + 4f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
        }
    }
}
