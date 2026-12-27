using System.Collections.Generic;
using Naraya.NPC;
using Naraya.Player;
using Naraya.World;
using UnityEngine;

namespace Naraya.AI
{
    /// <summary>
    /// Spawns and manages all NPCs across Naraya's 5 districts with distance-based simulation.
    /// </summary>
    public class NpcManager : MonoBehaviour
    {
        public static NpcManager Instance { get; private set; }
        public readonly List<NpcAgent> AllNpcs = new List<NpcAgent>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SpawnCityNpcs()
        {
            // Mission & Shop NPCs (stationary, always clearly discoverable)
            SpawnNpc("pak_hendra", "Pak Hendra", NpcCategory.MissionCharacter, NpcPersonality.Friendly,
                new Vector3(-7f, 0f, -11f), 140f, new Color(0.58f, 0.34f, 0.22f), new Color(0.22f, 0.22f, 0.24f),
                null, true,
                new[]
                {
                    "Welcome back to Naraya, kid. City moves fast—keep your head up.",
                    "Grab an Es Kopi from the warung if you're running low on energy.",
                    "When you're ready for honest work, check the Industrial yard east of here."
                }, "shop_warung");

            SpawnNpc("wardrobe_mira", "Mira", NpcCategory.Shopkeeper, NpcPersonality.Friendly,
                new Vector3(11f, 0f, -24f), 220f, new Color(0.86f, 0.84f, 0.78f), new Color(0.20f, 0.24f, 0.32f),
                null, true,
                new[]
                {
                    "Looking to switch up your style? We got fresh streetwear right here.",
                    "Classic jacket, hoodie, flannel, or jersey—pick whatever fits your vibe."
                }, "wardrobe");

            SpawnNpc("mechanic_budi", "Budi", NpcCategory.Worker, NpcPersonality.Relaxed,
                new Vector3(48f, 0f, 12f), 270f, new Color(0.22f, 0.36f, 0.48f), new Color(0.18f, 0.19f, 0.22f),
                null, true,
                new[]
                {
                    "Need your ride patched up or a fresh repair kit? I got you covered.",
                    "Pickups and Angkot vans take a beating, so keep an eye on that smoke."
                }, "garage");

            SpawnNpc("foreman_darma", "Darma", NpcCategory.MissionCharacter, NpcPersonality.Busy,
                new Vector3(64f, 0f, 38f), 180f, new Color(0.86f, 0.64f, 0.18f), new Color(0.20f, 0.22f, 0.24f),
                null, true,
                new[]
                {
                    "Good timing! Those crates need to reach the Coastal Harbor dock.",
                    "Take the Pickup Truck or City Van outside—just keep it in one piece."
                });

            // Roaming pedestrians, students, workers, security
            SpawnNpc("ped_dt_1", "Sinta", NpcCategory.Pedestrian, NpcPersonality.Friendly,
                new Vector3(-11f, 0f, 4f), 0f, new Color(0.76f, 0.32f, 0.30f), new Color(0.20f, 0.22f, 0.28f),
                new List<Vector3> { new Vector3(-11f, 0f, -26f), new Vector3(-11f, 0f, 24f), new Vector3(11f, 0f, 24f), new Vector3(11f, 0f, -26f) },
                false, new[] { "Downtown gets packed around sunset!", "Watch out for the scooters near the crossing." });

            SpawnNpc("ped_dt_2", "Agus", NpcCategory.Security, NpcPersonality.Cautious,
                new Vector3(14f, 0f, 6f), 180f, new Color(0.18f, 0.24f, 0.36f), new Color(0.14f, 0.16f, 0.22f),
                new List<Vector3> { new Vector3(14f, 0f, 18f), new Vector3(14f, 0f, -6f) },
                false, new[] { "Everything's quiet around the plaza today." });

            SpawnNpc("ped_res_1", "Dewi", NpcCategory.Pedestrian, NpcPersonality.Relaxed,
                new Vector3(-56f, 0f, 8f), 90f, new Color(0.32f, 0.62f, 0.44f), new Color(0.24f, 0.24f, 0.26f),
                new List<Vector3> { new Vector3(-56f, 0f, -18f), new Vector3(-56f, 0f, 26f), new Vector3(-76f, 0f, 26f), new Vector3(-76f, 0f, -18f) },
                false, new[] { "These narrow alleys stay cool even at noon." });

            SpawnNpc("ped_res_2", "Tono", NpcCategory.Worker, NpcPersonality.Busy,
                new Vector3(-42f, 0f, -10f), 0f, new Color(0.62f, 0.54f, 0.42f), new Color(0.20f, 0.22f, 0.24f),
                new List<Vector3> { new Vector3(-42f, 0f, -28f), new Vector3(-42f, 0f, 18f) },
                false, new[] { "Headed back to the warehouse after lunch." });

            SpawnNpc("ped_sub_1", "Nadia", NpcCategory.Student, NpcPersonality.Friendly,
                new Vector3(-16f, 0f, 70f), 90f, new Color(0.88f, 0.88f, 0.90f), new Color(0.22f, 0.28f, 0.44f),
                new List<Vector3> { new Vector3(-28f, 0f, 68f), new Vector3(16f, 0f, 68f), new Vector3(16f, 0f, 86f), new Vector3(-28f, 0f, 86f) },
                false, new[] { "The park fountain is the best spot to chill after class." });

            SpawnNpc("ped_sub_2", "Fajar", NpcCategory.Student, NpcPersonality.Relaxed,
                new Vector3(18f, 0f, 72f), 270f, new Color(0.88f, 0.88f, 0.90f), new Color(0.22f, 0.28f, 0.44f),
                new List<Vector3> { new Vector3(22f, 0f, 64f), new Vector3(-18f, 0f, 64f) },
                false, new[] { "Have you tried riding down to the Coastal Road yet?" });

            SpawnNpc("ped_cst_1", "Pak Jaka", NpcCategory.Worker, NpcPersonality.Relaxed,
                new Vector3(-8f, 0f, -88f), 90f, new Color(0.28f, 0.50f, 0.62f), new Color(0.32f, 0.28f, 0.22f),
                new List<Vector3> { new Vector3(-26f, 0f, -88f), new Vector3(26f, 0f, -88f) },
                false, new[] { "Fresh breeze coming off the harbor today.", "Boats are tied up along the east pier." });

            SpawnNpc("ped_ind_1", "Rudi", NpcCategory.Worker, NpcPersonality.Busy,
                new Vector3(58f, 0f, 24f), 0f, new Color(0.76f, 0.44f, 0.18f), new Color(0.18f, 0.20f, 0.24f),
                new List<Vector3> { new Vector3(58f, 0f, -12f), new Vector3(58f, 0f, 36f) },
                false, new[] { "Forklift lane's busy—keep clear of the loading bay." });
        }

        private void SpawnNpc(string id, string name, NpcCategory cat, NpcPersonality pers, Vector3 pos, float rotY,
            Color shirt, Color pants, List<Vector3> waypoints, bool stationary, string[] dialogue, string actionTag = "")
        {
            GameObject go = new GameObject($"NPC_{id}");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            NpcAgent agent = go.AddComponent<NpcAgent>();
            agent.Initialize(id, name, cat, pers, shirt, pants, waypoints, stationary, dialogue, actionTag);
            AllNpcs.Add(agent);
        }

        private void Update()
        {
            Transform focus = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (focus == null) return;

            float maxDist = GraphicsSettingsManager.Instance != null
                ? GraphicsSettingsManager.Instance.GetNpcSimulationDistance()
                : 80f;

            Vector3 pPos = focus.position;
            float dt = Time.deltaTime;
            for (int i = 0; i < AllNpcs.Count; i++)
            {
                NpcAgent npc = AllNpcs[i];
                if (npc == null) continue;
                float dist = Vector3.Distance(pPos, npc.transform.position);
                npc.Simulate(dt, dist, maxDist);
            }
        }
    }
}
