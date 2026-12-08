using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Player
{
    /// <summary>
    /// Avatar switching + procedural placeholder visuals (section 4).
    /// Builds capsule body + mane hair + coat colours from AvatarData at runtime;
    /// real character models replace the visual child without touching this logic.
    /// </summary>
    public sealed class AvatarSwitcher : MonoBehaviour
    {
        [SerializeField] private string currentAvatarId = "sheru";

        private AvatarData _stats;
        private Transform _visualRoot;
        private Renderer _bodyRenderer;
        private Renderer _hairRenderer;

        /// <summary>Active avatar stats (locomotion/combat multipliers).</summary>
        public AvatarData Stats => _stats ??= AvatarRegistry.Get(currentAvatarId);
        public string CurrentId => currentAvatarId;

        private void Awake() => EnsureVisuals();

        private void EnsureVisuals()
        {
            if (_visualRoot != null) return;

            var existing = transform.Find("AvatarVisual");
            if (existing != null) { _visualRoot = existing; CacheRenderers(); return; }

            var root = new GameObject("AvatarVisual");
            root.transform.SetParent(transform, false);

            // Body capsule
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.9f, 0.4f);
            _bodyRenderer = body.GetComponent<Renderer>();

            // Mane / hair sphere
            var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hair.name = "Mane";
            Destroy(hair.GetComponent<Collider>()); // cosmetic only
            hair.transform.SetParent(root.transform, false);
            hair.transform.localPosition = new Vector3(0f, 1.75f, -0.05f);
            hair.transform.localScale = new Vector3(0.55f, 0.5f, 0.55f);
            _hairRenderer = hair.GetComponent<Renderer>();

            // Coat block (torso)
            var coat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coat.name = "Coat";
            Destroy(coat.GetComponent<Collider>());
            coat.transform.SetParent(root.transform, false);
            coat.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            coat.transform.localScale = new Vector3(0.6f, 0.7f, 0.45f);
            var coatR = coat.GetComponent<Renderer>();

            _visualRoot = root.transform;
            ApplyTheme();
        }

        private void CacheRenderers()
        {
            _bodyRenderer = _visualRoot.Find("Body")?.GetComponent<Renderer>();
            _hairRenderer = _visualRoot.Find("Mane")?.GetComponent<Renderer>();
        }

        /// <summary>Switch avatar at Fortress / phone menu (section 4).</summary>
        public bool SwitchTo(string avatarId)
        {
            var next = AvatarRegistry.Get(avatarId);
            if (next == null || next.id == currentAvatarId) return false;

            currentAvatarId = next.id;
            _stats = next;
            ApplyTheme();

            EventBus.Publish(new AvatarChangedEvent { AvatarId = next.id });
            Debug.Log($"[SHERU] Avatar → {next.displayName}");
            return true;
        }

        private void ApplyTheme()
        {
            EnsureVisuals();
            var s = Stats;
            SetColor(_bodyRenderer, s.bodyColor);
            SetColor(_hairRenderer, s.hairColor);
        }

        private static void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            // Use material property block — no material instantiation, no leaks.
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c); // built-in pipeline fallback
            r.SetPropertyBlock(mpb);
        }

        /// <summary>Used by AvatarCreator (section 4) to re-theme after slider edits.</summary>
        public void OverrideTheme(Color body, Color hair)
        {
            EnsureVisuals();
            SetColor(_bodyRenderer, body);
            SetColor(_hairRenderer, hair);
        }
    }
}
