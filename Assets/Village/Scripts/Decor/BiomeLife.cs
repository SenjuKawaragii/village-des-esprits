using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;

namespace Village.Decor
{
    /// <summary>
    /// Ce qui rend les biomes vivants et un peu dangereux :
    /// - le froid (neiges, désert la nuit) et la chaleur (désert le jour, cendres) : idée 3 ;
    /// - les tempêtes : blizzard, tempête de sable, pluie de cendres (idée 4) ;
    /// - la glace où l'on glisse (idée 6), les lianes pour passer les rivières de la jungle (idée 7) ;
    /// - les sables mouvants qui mènent à une salle cachée (idée 8, voir Plus/ZonesSand) ;
    /// - les champignons rebondissants, et les cercles de champignons géants avec un panier au milieu (idée 9) ;
    /// - les coffres des îles du large (avec la barque, idée 5).
    /// Rien n'est enregistré sauf les trouvailles du jour (biomeFinds).
    /// </summary>
    public class BiomeLife : MonoBehaviour
    {
        static BiomeLife instance;

        // ------------------------------------------------------------------ Tempêtes

        static readonly float[] stormUntil = new float[8], stormNext = new float[8];
        static readonly Biome[] Stormy = { Biome.Neiges, Biome.Desert, Biome.Cendres };
        static readonly string[] StormStart =
        {
            "Le vent se lève… Un blizzard arrive ! Mets-toi à l'abri (village du biome, campement, brasero).",
            "Le ciel jaunit… Une tempête de sable ! Elle souffle de l'est : avancer contre le vent est difficile.",
            "Le volcan gronde… Une pluie de cendres tombe ! Il fait encore plus chaud.",
        };

        /// <summary>Une tempête souffle dans ce biome.</summary>
        public static bool Storm(Biome b) => b >= 0 && (int)b < 8 && Time.time < stormUntil[(int)b];

        SpriteRenderer veil;
        float veilAlpha;
        Color veilColor = Color.clear;

        // ------------------------------------------------------------------ Froid et chaleur

        /// <summary>De 0 à 100 : à 100, on perd un quart de cœur toutes les six secondes.</summary>
        public static float Exposure;
        static bool needCold, needHot, warned;
        static float warmUntil, coolUntil, nextDrain;
        SpriteRenderer badge;

        // ------------------------------------------------------------------ Glace, sable, sauts

        float lastSlide, iceToast, sink, sinkToast;
        static bool jumping;
        public static bool Jumping => jumping;

        /// <summary>Nouvelle partie ou chargement : rien ne passe d'une partie à l'autre (froid, tempêtes).</summary>
        public static void ResetAll()
        {
            Exposure = 0f;
            warned = false;
            warmUntil = coolUntil = nextDrain = 0f;
            for (int i = 0; i < 8; i++) { stormUntil[i] = 0f; stormNext[i] = Time.time + Random.Range(60f, 200f); }
        }

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Start()
        {
            for (int i = 0; i < 8; i++) stormNext[i] = Time.time + Random.Range(60f, 200f);
            BuildIslands();
        }

        void Update()
        {
            if (!P.Started) return;
            var p = P.Player;
            if (p == null) return;
            Vector2 me = p.transform.position;
            Biome here = P.Outside ? Biomes.Here : Biome.Village;

            Storms(here, p);
            Temperature(here, me, p);
            Ice(me, p);
            Sand(me, p);
            Islands(me);
        }

        // ------------------------------------------------------------------ 4. Tempêtes

        void Storms(Biome here, Player.PlayerInteractor p)
        {
            for (int k = 0; k < Stormy.Length; k++)
            {
                int b = (int)Stormy[k];
                if (Time.time < stormUntil[b] || Time.time < stormNext[b]) continue;
                stormNext[b] = Time.time + Random.Range(150f, 300f);
                if (Random.value > 0.45f) continue;
                stormUntil[b] = Time.time + Random.Range(60f, 100f);
                if (here == Stormy[k]) { P.Toast(StormStart[k], 5f); AudioManager.Play(Sfx.Drum); }
            }

            // Le voile de couleur sur l'écran
            var cam = Camera.main;
            if (veil == null && cam != null)
            {
                var tex = Texture2D.whiteTexture;
                veil = P.Game.CreateSprite("Voile de tempête", Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width), cam.transform.position, transform, 470, false);
                veil.transform.localScale = new Vector3(80f, 50f, 1f);
            }
            if (veil == null) return;
            bool storm = Storm(here);
            veilAlpha = Mathf.MoveTowards(veilAlpha, storm ? 1f : 0f, Time.deltaTime * 0.4f);
            if (storm) veilColor = here == Biome.Neiges ? new Color(0.85f, 0.92f, 1f, 0.32f) : here == Biome.Desert ? new Color(0.85f, 0.65f, 0.35f, 0.38f) : new Color(0.35f, 0.28f, 0.28f, 0.3f);
            veil.color = new Color(veilColor.r, veilColor.g, veilColor.b, veilColor.a * veilAlpha);
            veil.enabled = veilAlpha > 0.01f;
            if (cam != null) veil.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            // Contre le vent (il souffle de l'est vers l'ouest), on avance moins vite
            if (storm && here != Biome.Cendres && !Sheltered(p.transform.position, here) && p.Motor.MoveInput.x > 0.3f) p.Motor.Slow(0.3f);
        }

        // ------------------------------------------------------------------ 3. Froid et chaleur

        /// <summary>À l'abri : au village du biome, au campement, ou près d'un brasero ou d'un feu de camp construit.</summary>
        static bool Sheltered(Vector2 me, Biome b)
        {
            if (b >= 0 && Vector2.Distance(me, BiomeMap.Centers[(int)b]) < 14f) return true;
            if (Camp.Near(me, 4f)) return true;
            var build = BuildMode.Instance;
            if (build == null) return false;
            var cell = VillageGame.Cell(me);
            for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                {
                    var pb = build.At(cell + new Vector2Int(x, y));
                    if (pb != null && (pb.id == BuildingId.Brasero || pb.id == BuildingId.FeuDeCamp)) return true;
                }
            return false;
        }

        void Temperature(Biome here, Vector2 me, Player.PlayerInteractor p)
        {
            float h = LifeManager.Hour;
            bool night = h >= 20f || h < 6f;
            needCold = here == Biome.Neiges || (here == Biome.Desert && night);
            needHot = (here == Biome.Desert && !night) || here == Biome.Cendres;
            bool safe = Sheltered(me, here)
                || (needCold && Time.time < warmUntil)
                || (needHot && (Time.time < coolUntil || BiomeMap.Wet(me)));

            if ((needCold || needHot) && !safe && !VillageGame.UIBlocking)
            {
                float rate = 100f / 80f * (Storm(here) ? 2f : 1f);
                if (needCold && p.Inventory != null && p.Inventory.Count(ItemId.Fourrure) > 0) rate *= 0.5f; // une fourrure dans le sac tient chaud
                rate *= Arsenal.ClimateFactor(needCold); // armure de fourrure ou de soie
                safe = rate <= 0f;
                if (!safe) Exposure = Mathf.Min(100f, Exposure + rate * Time.deltaTime);
            }
            if ((!needCold && !needHot) || safe || VillageGame.UIBlocking) Exposure = Mathf.Max(0f, Exposure - 25f * Time.deltaTime);

            if (Exposure >= 50f && !warned)
            {
                warned = true;
                P.Toast(needCold
                    ? "Brrr… Tu as froid ! Mange une soupe ou un ragoût, approche-toi d'un feu, ou pose ton campement. (Une fourrure ou l'armure de fourrure aide.)"
                    : "Ouf… Tu as trop chaud ! Mange un sushi, un onigiri ou un dango, va près de l'eau, repose-toi au campement, ou porte l'armure de soie.", 6f);
            }
            if (Exposure < 30f) warned = false;

            if (Exposure >= 100f && Time.time > nextDrain)
            {
                nextDrain = Time.time + 6f;
                p.GetComponent<PlayerHealth>()?.Drain(1, 2);
            }

            // Le petit signe au-dessus de la tête
            if (badge == null)
            {
                badge = P.Game.CreateSprite("Froid ou chaud", BiomeLifeArt.Temp(true), p.transform.position, p.transform, 450, false);
                badge.transform.localPosition = new Vector3(0f, 2f, 0f);
            }
            bool show = Exposure > 50f;
            badge.enabled = show && (Exposure < 100f || Mathf.Repeat(Time.time, 0.6f) < 0.4f);
            if (show) badge.sprite = BiomeLifeArt.Temp(needCold || !needHot);
        }

        /// <summary>Ce plat aiderait maintenant (on peut le manger même avec tous ses cœurs).</summary>
        public static bool WantsFood(ItemId item)
        {
            if (needCold && Exposure > 10f && (item == ItemId.Soupe || item == ItemId.Ragout)) return true;
            if (needHot && Exposure > 10f && (item == ItemId.Sushi || item == ItemId.Onigiri || item == ItemId.Dango)) return true;
            return false;
        }

        /// <summary>Après un repas : les plats chauds réchauffent, les plats froids rafraîchissent (quatre minutes).</summary>
        public static void Ate(ItemId item)
        {
            if (item == ItemId.Soupe || item == ItemId.Ragout)
            {
                warmUntil = Time.time + 240f;
                if (needCold) { Exposure = Mathf.Max(0f, Exposure - 50f); P.Toast("Ça réchauffe ! Tu n'auras plus froid pendant un moment."); }
            }
            else if (item == ItemId.Sushi || item == ItemId.Onigiri || item == ItemId.Dango)
            {
                coolUntil = Time.time + 240f;
                if (needHot) { Exposure = Mathf.Max(0f, Exposure - 50f); P.Toast("Ça rafraîchit ! Tu n'auras plus trop chaud pendant un moment."); }
            }
        }

        // ------------------------------------------------------------------ 6. La glace

        void Ice(Vector2 me, Player.PlayerInteractor p)
        {
            bool ice = P.Outside && !jumping && !Boat.Riding && BiomeMap.GroundAt(me) == Ground.Glace;
            float slide = ice ? 0.6f : 0f;
            if (slide == lastSlide) return;
            lastSlide = slide;
            p.Motor.slide = slide;
            if (ice && Time.time > iceToast) { iceToast = Time.time + 90f; P.Toast("Ça glisse ! Sur la glace, on met du temps à s'arrêter."); }
        }

        // ------------------------------------------------------------------ 8. Les sables mouvants

        void Sand(Vector2 me, Player.PlayerInteractor p)
        {
            var ground = P.Outside && !jumping && !Boat.Riding ? BiomeMap.GroundAt(me) : Ground.Herbe;
            if (ground == Ground.Hautfond) p.Motor.Slow(0.15f); // dans l'eau peu profonde (gués, mangrove), on avance moins vite
            bool inSand = ground == Ground.Mouvant;
            if (!inSand) { sink = Mathf.Max(0f, sink - Time.deltaTime * 2f); return; }
            p.Motor.Slow(0.2f);
            sink += Time.deltaTime;
            if (sink > 0.3f && Time.time > sinkToast) { sinkToast = Time.time + 20f; P.Toast("Des sables mouvants ! Tu t'enfonces…"); }
            if (sink < 2.5f) return;
            sink = 0f;
            Vector2 back = SolidGround(me);
            int key = Mathf.Abs(Mathf.FloorToInt(me.x / 8f) * 7919 + Mathf.FloorToInt(me.y / 8f) * 104729) % 10000;
            if (Network.NetSession.Active || Zones.Instance == null)
            {
                // En coop, pas de salle cachée : on se dégage tout seul
                P.Teleport(back);
                P.Toast("Tu te dégages du sable de justesse !");
                return;
            }
            CombatFx.Shake(0.3f);
            Zones.EnterSand(key, back);
        }

        /// <summary>Le sable dur le plus proche (pour ressortir de la salle cachée).</summary>
        static Vector2 SolidGround(Vector2 me)
        {
            for (float r = 1f; r <= 10f; r += 0.5f)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    Vector2 q = me + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    var g = BiomeMap.GroundAt(q);
                    if (g == Ground.Mouvant || BiomeMap.Solid(g) || BiomeMap.Blocked(q) || Blocked(q, 0.4f)) continue;
                    return q;
                }
            return me + new Vector2(0f, -3f);
        }

        static bool Blocked(Vector2 q, float radius)
        {
            foreach (var c in Physics2D.OverlapCircleAll(q, radius))
                if (c != null && !c.isTrigger && c.attachedRigidbody == null) return true;
            return false;
        }

        // ------------------------------------------------------------------ Les trouvailles du jour

        static void NewDayCheck()
        {
            if (P.S.biomeFindsDay == LifeManager.Day) return;
            P.S.biomeFindsDay = LifeManager.Day;
            P.S.biomeFinds.Clear();
        }

        public static bool Taken(int key) { NewDayCheck(); return P.S.biomeFinds.Contains(key); }

        /// <summary>Prend une trouvaille (vrai la première fois de la journée).</summary>
        public static bool TakeFind(int key)
        {
            if (Taken(key)) return false;
            P.S.biomeFinds.Add(key);
            Fame.Gain(key >= 30000 ? (int)Biome.Champignons : key >= 20000 ? (int)Biome.Cote : (int)Biome.Desert, 3);
            return true;
        }

        // ------------------------------------------------------------------ 5. Les îles du large

        readonly SpriteRenderer[] islandChests = new SpriteRenderer[3];
        int nearIsland = -1;

        void BuildIslands()
        {
            for (int i = 0; i < BiomeMap.Islands.Length; i++)
            {
                int k = i;
                Vector2 at = BiomeMap.Islands[i].c + new Vector2(0f, 0.3f);
                var chest = P.Game.CreateSprite("Coffre de l'île", JournalArt.SwordChest((i + 2) % 5, false), at, transform);
                P.Solid(chest.gameObject, 1.4f, 0.6f);
                islandChests[i] = chest;
                P.Prop(chest.gameObject, p => Taken(20000 + k) ? "Le coffre est vide (il se remplit chaque jour)" : "Ouvrir le coffre de l'île", p => OpenIsland(k, p));
            }
        }

        bool OpenIsland(int i, Player.PlayerInteractor p)
        {
            if (!TakeFind(20000 + i)) { P.Toast("Le coffre est vide : reviens demain !"); return true; }
            AudioManager.Play(Sfx.Coin);
            p.Inventory.AddCoins(60);
            P.Give(ItemId.Perle, 2);
            P.Give(ItemId.Corail, 2);
            bool diamond = Random.value < 0.15f;
            if (diamond) P.Give(ItemId.Diamant, 1);
            Skills.AddXp(10);
            Sparkles.Burst(islandChests[i].transform.position + new Vector3(0f, 0.8f, 0f), new[] { new Color(1f, 0.9f, 0.5f), Color.white }, 20, 4f, 0.8f);
            P.Toast($"{BiomeMap.IslandNames[i]} : +60 pièces, +2 perles, +2 coraux{(diamond ? ", +1 diamant !" : "")}", 4f);
            return true;
        }

        void Islands(Vector2 me)
        {
            int near = -1;
            for (int i = 0; i < BiomeMap.Islands.Length; i++)
                if (Vector2.Distance(me, BiomeMap.Islands[i].c) < BiomeMap.Islands[i].r + 1.5f) near = i;
            if (near >= 0 && near != nearIsland && P.Outside) P.Toast(BiomeMap.IslandNames[near], 3f);
            nearIsland = near;
        }

        // ------------------------------------------------------------------ 7 et 9. Lianes et champignons, posés avec les carrés de la carte

        /// <summary>
        /// Appelé par Biomes quand il construit un carré de 20 × 20 : ajoute les lianes ou les champignons,
        /// et rend la liste des endroits où les arbres ne doivent pas pousser.
        /// </summary>
        public static List<(Vector2 c, float r)> Furnish(Vector2 o, int cx, int cy, Transform root)
        {
            var keep = new List<(Vector2, float)>();
            var look = BiomeMap.PaysageAt(o + new Vector2(10f, 10f));
            var rnd = new System.Random(cx * 4241 + cy * 92821 + 5);
            if (look == Paysage.Jungle) Vines(o, rnd, root, keep);
            else if (look == Paysage.Champignons) Shrooms(o, cx, cy, rnd, root, keep);
            return keep;
        }

        static bool Land(Vector2 p)
        {
            var g = BiomeMap.GroundAt(p);
            return !BiomeMap.Solid(g) && g != Ground.Mouvant;
        }

        static void Vines(Vector2 o, System.Random rnd, Transform root, List<(Vector2, float)> keep)
        {
            var dirs = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            for (int t = 0; t < 40; t++)
            {
                var p = new Vector2(o.x + 2f + (float)rnd.NextDouble() * 16f, o.y + 2f + (float)rnd.NextDouble() * 16f);
                if (BiomeMap.At(p) != Biome.Jungle || !Land(p) || BiomeMap.Wet(p) || BiomeMap.OnRoad(p, 2f) || BiomeMap.Cleared(p)) continue;
                foreach (var d in dirs)
                {
                    if (BiomeMap.GroundAt(p + d * 1.2f) != Ground.Mer) continue;
                    // On traverse la rivière jusqu'à la terre d'en face
                    for (float k = 2f; k <= 8f; k += 0.5f)
                    {
                        Vector2 q = p + d * k;
                        if (!Land(q)) continue;
                        if (!Land(q + d * 1f) || BiomeMap.Wet(q + d * 0.6f) || BiomeMap.At(q) != Biome.Jungle) break;
                        Vector2 a = p - d * 0.4f, z = q + d * 0.8f;
                        Pole(a, z + d * 0.6f, root);
                        Pole(z, a - d * 0.6f, root);
                        keep.Add((a, 2f));
                        keep.Add((z, 2f));
                        return;
                    }
                }
            }
        }

        static void Pole(Vector2 at, Vector2 to, Transform root)
        {
            var sr = P.Game.CreateSprite("Liane", BiomeLifeArt.VinePole(), at, root);
            P.Solid(sr.gameObject, 0.6f, 0.4f);
            P.Prop(sr.gameObject, p => "S'élancer avec la liane", p => { Jump(to, 2.5f, 0.8f, null); return true; });
        }

        static void Shrooms(Vector2 o, int cx, int cy, System.Random rnd, Transform root, List<(Vector2, float)> keep)
        {
            // Un cercle de champignons géants, avec un panier au milieu : on y entre en rebondissant
            if (rnd.NextDouble() < 0.35)
            {
                Vector2 c = o + new Vector2(10f, 10f);
                bool ok = !BiomeMap.Cleared(c, 4f) && !BiomeMap.OnRoad(c, 7f) && Mathf.Abs(c.x) < BigMap.Half - 10f && Mathf.Abs(c.y) < BigMap.Half - 10f;
                for (int i = 0; i < 16 && ok; i++)
                {
                    float ang = i * Mathf.PI / 8f;
                    var q = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 3.4f;
                    if (BiomeMap.At(q) != Biome.Champignons || !Land(q)) ok = false;
                }
                if (ok && BuildMode.Instance != null)
                    for (int x = -5; x <= 5 && ok; x++) for (int y = -5; y <= 5 && ok; y++)
                        if (BuildMode.Instance.At(VillageGame.Cell(c + new Vector2(x, y))) != null) ok = false;
                if (ok) { Ring(c, cx, cy, root); keep.Add((c, 6.5f)); }
            }

            // Des champignons rebondissants un peu partout
            int n = 1 + rnd.Next(3);
            for (int t = 0; t < 12 && n > 0; t++)
            {
                var p = new Vector2(o.x + 1f + (float)rnd.NextDouble() * 18f, o.y + 1f + (float)rnd.NextDouble() * 18f);
                if (BiomeMap.At(p) != Biome.Champignons || !Land(p) || BiomeMap.OnRoad(p, 2f) || BiomeMap.Cleared(p)) continue;
                bool far = true;
                foreach (var (c, r) in keep) if (Vector2.Distance(p, c) < r + 1f) far = false;
                if (!far) continue;
                n--;
                Bouncer(p, null, root);
                keep.Add((p, 1.6f));
            }
        }

        static void Ring(Vector2 c, int cx, int cy, Transform root)
        {
            const float R = 3.4f;
            var fence = new GameObject("Cercle de champignons");
            fence.transform.SetParent(root, false);
            fence.transform.position = c;
            var pts = new Vector2[25];
            for (int i = 0; i <= 24; i++)
            {
                float ang = i * Mathf.PI * 2f / 24f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * R;
            }
            var edge = fence.AddComponent<EdgeCollider2D>();
            edge.points = pts;
            edge.edgeRadius = 0.35f;
            for (int i = 0; i < 16; i++)
            {
                float ang = i * Mathf.PI / 8f;
                var q = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * R;
                P.Game.CreateSprite("Champignon géant", BiomeLifeArt.GiantShroom(i), q + new Vector2(0f, -0.3f), fence.transform);
            }

            int key = 30000 + Mathf.Abs(cx * 100 + cy) % 10000;
            var basket = P.Game.CreateSprite("Panier", BiomeLifeArt.Basket(), c + new Vector2(-0.6f, 0.4f), fence.transform);
            P.Solid(basket.gameObject, 0.8f, 0.4f);
            P.Prop(basket.gameObject, p => Taken(key) ? "Le panier est vide (il se remplit chaque jour)" : "Fouiller le panier", p =>
            {
                if (!TakeFind(key)) { P.Toast("Le panier est vide : reviens demain !"); return true; }
                AudioManager.Play(Sfx.Pickup);
                p.Inventory.AddCoins(30);
                P.Give(ItemId.GraineLune, 2);
                P.Give(ItemId.FleurDeLune, 1);
                Skills.AddXp(8);
                P.Toast("Le panier du cueilleur : +30 pièces, +2 graines de lune, +1 fleur de lune", 4f);
                return true;
            });

            // Pour entrer et pour sortir : deux champignons rebondissants qui visent toujours le même endroit
            Bouncer(c + new Vector2(0f, -R - 2f), c + new Vector2(0.8f, -1f), root);
            Bouncer(c + new Vector2(1.2f, 1.2f), c + new Vector2(0f, R + 2.4f), root);
        }

        static void Bouncer(Vector2 at, Vector2? target, Transform root)
        {
            var sr = P.Game.CreateSprite("Champignon rebondissant", BiomeLifeArt.Bouncer(false), at, root);
            P.Solid(sr.gameObject, 1f, 0.4f);
            P.Prop(sr.gameObject, p => "Rebondir sur le champignon", p =>
            {
                Vector2 to = target ?? (Vector2)sr.transform.position + p.Motor.Facing * 6f;
                Jump(to, 3f, 0.8f, sr);
                return true;
            });
        }

        // ------------------------------------------------------------------ Les sauts

        /// <summary>Un grand saut par-dessus les obstacles (liane, champignon). On retombe toujours sur un endroit libre.</summary>
        public static void Jump(Vector2 to, float height, float time, SpriteRenderer pad)
        {
            if (instance == null || jumping || Boat.Riding || P.Player == null) return;
            instance.StartCoroutine(instance.JumpRoutine(P.Player, to, height, time, pad));
        }

        IEnumerator JumpRoutine(Player.PlayerInteractor p, Vector2 to, float height, float time, SpriteRenderer pad)
        {
            jumping = true;
            VillageGame.SetBlocking(this, true);
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }
            var visual = p.GetComponent<Character.CharacterVisual>();
            Transform body = visual != null && visual.target != null && visual.target.transform != p.transform ? visual.target.transform : null;
            Vector3 rest = body != null ? body.localPosition : Vector3.zero;
            if (pad != null) pad.sprite = BiomeLifeArt.Bouncer(true);
            AudioManager.Play(Sfx.Swing);

            Vector2 from = p.transform.position;
            to = Landing(to);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                if (p == null) break;
                float u = t / time;
                p.transform.position = Vector2.Lerp(from, to, u);
                if (body != null) body.localPosition = rest + new Vector3(0f, Mathf.Sin(u * Mathf.PI) * height, 0f);
                if (pad != null && u > 0.3f) pad.sprite = BiomeLifeArt.Bouncer(false);
                yield return null;
            }
            if (pad != null) pad.sprite = BiomeLifeArt.Bouncer(false);
            if (p != null)
            {
                if (body != null) body.localPosition = rest;
                p.transform.position = to;
                if (rb != null) { rb.simulated = true; rb.position = to; rb.linearVelocity = Vector2.zero; }
            }
            AudioManager.Play(Sfx.Stone);
            VillageGame.SetBlocking(this, false);
            jumping = false;
        }

        /// <summary>Un endroit libre près du point visé (ni eau, ni lave, ni arbre).</summary>
        static Vector2 Landing(Vector2 to)
        {
            if (Land(to) && !BiomeMap.Blocked(to) && !Blocked(to, 0.35f)) return to;
            for (float r = 0.5f; r <= 4f; r += 0.5f)
                for (int a = 0; a < 12; a++)
                {
                    float ang = a * Mathf.PI / 6f;
                    Vector2 q = to + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (Land(q) && !BiomeMap.Blocked(q) && !Blocked(q, 0.35f)) return q;
                }
            return P.Player != null ? (Vector2)P.Player.transform.position : to;
        }
    }
}
