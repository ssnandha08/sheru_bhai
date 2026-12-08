using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Empire
{
    /// <summary>
    /// Gang member roster (section 10): recruit named members with skills/outfit/
    /// personality, assign jobs (Defence/Driver/Recruiter), loyalty, perks.
    /// Members appear as colour-tinted followers when assigned to Defence at the Fortress.
    /// </summary>
    public sealed class GangSystem : MonoBehaviour, ISaveContributor
    {
        public static GangSystem Instance { get; private set; }

        public class Member
        {
            public string id;
            public string name;
            public string skill;       // Muscle | Wheels | Tech | Charm
            public string personality; // e.g. "Jokes during heists"
            public string job = "Idle";
            public int loyalty = 50;
            public int skillLevel = 1;
        }

        public readonly List<Member> Roster = new List<Member>(20);
        public int GangSizeBonus => Roster.Count(m => m.job == "Defence") * 2; // fortress defence power (section 10)

        private readonly List<GameObject> _followers = new List<GameObject>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[GangSystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GangSystem>();
        }

        private void Awake()
        {
            Instance = this;
            SaveRegistry.Register(this);
            if (Roster.Count == 0) SeedStarterCrew();
        }

        private void OnDestroy()
        {
            SaveRegistry.Unregister("gang");
        }

        private void SeedStarterCrew()
        {
            // Starter crew of 4 (section 10 examples: skills, outfit, personality).
            Add(new Member { id = "guddu", name = "Guddu the Muscle", skill = "Muscle",
                personality = "Counts to three, always." });
            Add(new Member { id = "pinky2", name = "Pinky's Cousin Pinku", skill = "Tech",
                personality = "Hacktivists family tree." });
            Add(new Member { id = "chotu", name = "Chotu the Wheelman", skill = "Wheels",
                personality = "Drifts even in dreams." });
            Add(new Member { id = "kaju", name = "Kaju the Charmer", skill = "Charm",
                personality = "Talks anyone into anything." });
        }

        public bool Add(Member m)
        {
            if (m == null || Roster.Find(x => x.id == m.id) != null) return false;
            Roster.Add(m);
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"RECRUITED: {m.name}", Duration = 2.5f });
            return true;
        }

        public bool Assign(string memberId, string job)
        {
            var m = Roster.Find(x => x.id == memberId);
            if (m == null) return false;
            m.job = job;
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"{m.name} → {job}", Duration = 1.8f });
            RefreshFollowers();
            return true;
        }

        public void Train(string memberId)
        {
            var m = Roster.Find(x => x.id == memberId);
            if (m == null || m.skillLevel >= 5) return;
            m.skillLevel++;
            m.loyalty = Mathf.Min(100, m.loyalty + 5);
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"{m.name} trained to lv {m.skillLevel}", Duration = 2f });
        }

        /// <summary>Defence members materialise as followers near their territory/fortress (section 10).</summary>
        private void RefreshFollowers()
        {
            foreach (var f in _followers) if (f != null) Destroy(f);
            _followers.Clear();

            int defenders = 0;
            foreach (var m in Roster)
            {
                if (m.job != "Defence" || defenders >= 4) continue;
                defenders++;

                var go = new GameObject($"Gang_{m.id}");
                var focus = FocusTarget.Current;
                go.transform.position = (focus != null ? focus.position : Vector3.zero) +
                                        new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.55f, 0.9f, 0.4f);
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.35f, 0.35f, 0.4f); // gang grey-black coats
                body.GetComponent<Renderer>().sharedMaterial = mat;
                _followers.Add(go);
            }
        }

        private void Update()
        {
            // Followers loosely trail the player (section 10 gang members follow).
            var focus = FocusTarget.Current;
            if (focus == null) return;
            for (int i = 0; i < _followers.Count; i++)
            {
                var f = _followers[i];
                if (f == null) continue;
                Vector3 want = focus.position + focus.right * ((i % 2 == 0 ? -1f : 1f) * 1.8f) - focus.forward * 2.2f;
                f.transform.position = Vector3.Lerp(f.transform.position,
                    new Vector3(want.x, f.transform.position.y, want.z), 3f * Time.deltaTime);
                Vector3 to = focus.position - f.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.1f)
                    f.transform.rotation = Quaternion.Slerp(f.transform.rotation,
                        Quaternion.LookRotation(to), 5f * Time.deltaTime);
            }
        }

        // --- save ---
        string ISaveContributor.Id => "gang";
        public void Write(SaveData data)
        {
            data.gangMembers.Clear();
            foreach (var m in Roster)
                data.gangMembers.Add(new GangSaveState
                { memberId = m.id, job = m.job, loyalty = m.loyalty, skillLevel = m.skillLevel });
        }

        public void Read(SaveData data)
        {
            if (data.gangMembers == null || data.gangMembers.Count == 0) return;
            foreach (var s in data.gangMembers)
            {
                var m = Roster.Find(x => x.id == s.memberId);
                if (m == null) continue;
                m.job = s.job;
                m.loyalty = s.loyalty;
                m.skillLevel = s.skillLevel;
            }
            RefreshFollowers();
        }
    }
}
