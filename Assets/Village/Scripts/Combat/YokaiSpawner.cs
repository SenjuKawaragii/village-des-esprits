using System.Collections.Generic;
using UnityEngine;
using Village.Farming;
using Village.Network;
using Village.Player;
using Village.Save;
using Village.UI;

namespace Village.Combat
{
    /// <summary>
    /// Fait apparaître les yokai la nuit, un peu à l'écart des joueurs et loin des lanternes.
    /// Plus les jours passent, plus ils sont nombreux (kappa au 2e jour, tengu au 3e, oni de pierre au 5e).
    /// En coop, seul l'hôte en fait apparaître (un peu plus quand on est plusieurs) ; les invités voient ses yokai.
    /// </summary>
    public class YokaiSpawner : MonoBehaviour
    {
        public static YokaiSpawner Instance { get; private set; }

        public PlayerInteractor player;
        public int baseCount = 2;
        public int maxCount = 8;
        public float spawnEvery = 4f;

        Transform root;
        float timer;
        bool warned;

        void Awake() => Instance = this;
        void Start() => root = new GameObject("Yokai").transform;

        void Update()
        {
            var cycle = DayNightCycle.Instance;
            if (cycle == null || cycle.Darkness < 0.6f) return;
            WarnOnce();

            if (NetSession.IsClientOnly) return;
            bool started = SaveSystem.Instance == null || SaveSystem.Instance.GameStarted;
            if (player == null || !started || (VillageGame.UIBlocking && !NetSession.Active)) return;

            int alive = 0;
            foreach (var y in Yokai.All)
            {
                if (y == null || !y.Alive) continue;
                if (y.Lost) y.Fade(); // trop loin de tout le monde : il laisse la place
                else alive++;
            }

            int players = 1 + (NetSync.Instance != null ? NetSync.Instance.RemoteCount : 0);
            int wanted = Mathf.Min(maxCount + 2 * (players - 1), baseCount + cycle.Day / 2 + (players - 1)) + Life.LifeManager.YokaiSpawnerExtra + Plus.RedMoon.Extra;
            timer -= Time.deltaTime;
            if (alive >= wanted || timer > 0f) return;
            timer = spawnEvery / players * (Plus.RedMoon.Extra > 0 ? 0.5f : 1f);

            if (TryFindSpot(out var pos))
            {
                Create(Pick(cycle.Day, Decor.BiomeMap.At(pos)), pos);
            }
        }

        /// <summary>Qui sort cette nuit ? De nouvelles créatures arrivent au fil des jours.</summary>
        static YokaiKind Pick(int day, Decor.Biome biome)
        {
            // Chaque biome a ses habitués
            if (biome != Decor.Biome.Village && Random.value < 0.5f)
                switch (biome)
                {
                    case Decor.Biome.Cote: case Decor.Biome.Marais: return YokaiKind.Kappa;
                    case Decor.Biome.Jungle: case Decor.Biome.Neiges: return YokaiKind.Tengu;
                    case Decor.Biome.Cendres: return Random.value < 0.5f ? YokaiKind.Onibi : YokaiKind.Lanterne;
                    case Decor.Biome.Desert: return Random.value < 0.5f ? YokaiKind.Samourai : YokaiKind.Lanterne;
                    case Decor.Biome.Erables: return YokaiKind.Parapluie;
                }
            if (day >= 5 && Random.value < 0.12f)
            {
                bool one = false; // un seul oni à la fois
                foreach (var y in Yokai.All) if (y != null && y.Alive && y.kind == YokaiKind.Oni) one = true;
                if (!one) return YokaiKind.Oni;
            }
            switch (Random.Range(0, day >= 3 ? 5 : day >= 2 ? 4 : 3))
            {
                case 0: case 1: return YokaiKind.Parapluie;
                case 2: return YokaiKind.Lanterne;
                case 3: return YokaiKind.Kappa;
                default: return YokaiKind.Tengu;
            }
        }

        void WarnOnce()
        {
            if (warned || VillageGame.UIBlocking) return;
            bool started = SaveSystem.Instance == null || SaveSystem.Instance.GameStarted;
            if (!started) return;
            warned = true;
            HUD.Instance?.ShowDialogue("Kurama", "De drôles de créatures rôdent autour du village ! Ici, tu es à l'abri : elles n'osent pas entrer. Dehors, enchaîne trois coups de sabre (E ou clic). Un « ! » et du rouge au sol ? Écarte-toi avec Maj (Esquive). Et R pour ton coup spécial.", 9f);
        }

        bool TryFindSpot(out Vector2 pos)
        {
            var game = VillageGame.Instance;
            // Autour d'un joueur au hasard (celui d'ici ou un ami)
            var around = new List<Vector2> { player.transform.position };
            if (NetSync.Instance != null)
                foreach (var rp in NetSync.Instance.Remotes) if (rp != null) around.Add(rp.Position);
            Vector2 center = around[Random.Range(0, around.Count)];

            for (int i = 0; i < 12; i++)
            {
                pos = center + Random.insideUnitCircle.normalized * Random.Range(9f, 12f);
                if (!game.InsideMap(pos, 2f) || VillageZone.Contains(pos, 1.5f)) continue; // jamais dans le village
                if (Yokai.NearLantern(pos, 5f, out _)) continue;
                if (Physics2D.OverlapCircle(pos + new Vector2(0f, 0.2f), 0.45f) != null) continue;
                bool tooClose = false;
                foreach (var p in around) if (Vector2.Distance(p, pos) < 7f) tooClose = true;
                if (tooClose) continue;
                return true;
            }
            pos = default;
            return false;
        }

        /// <summary>Crée un yokai. puppet = copie pilotée par l'hôte (chez un invité).</summary>
        public Yokai Create(YokaiKind kind, Vector2 pos, int netId = 0, bool puppet = false)
        {
            if (root == null) root = new GameObject("Yokai").transform;
            var go = new GameObject(Yokai.NameOf(kind));
            go.transform.SetParent(root);
            go.transform.position = pos;

            var body = VillageGame.Instance.CreateSprite("Corps", null, pos, go.transform);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = kind == YokaiKind.Oni ? 8f : 2f;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = kind == YokaiKind.Oni ? new Vector2(1.5f, 0.6f) : new Vector2(0.65f, 0.35f);
            col.offset = new Vector2(0f, 0.18f);
            // zone touchable par le sabre, plus haute que les pieds
            var hitbox = go.AddComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.size = kind == YokaiKind.Oni ? new Vector2(1.9f, 1.8f) : kind >= YokaiKind.Parapluie ? new Vector2(1f, 1.3f) : new Vector2(0.8f, 0.9f);
            hitbox.offset = new Vector2(0f, hitbox.size.y / 2f);

            go.AddComponent<PlayerMotor>();
            var y = go.AddComponent<Yokai>();
            y.Setup(kind, body, netId, puppet);
            if (!puppet) Plus.NewGamePlus.Toughen(y); // plus solides en Nouvelle partie +
            return y;
        }
    }
}
