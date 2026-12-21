using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// Les quatre grandes cités du monde, entourées de remparts (voir Notes/La guerre des cités.md) :
    /// Tetsugane, la forteresse de fer (cendres) ; Hoshizuna, la cité des sables et des étoiles (désert) ;
    /// Midoriya, la cité de l'arbre géant (jungle) ; Shirotaki, la citadelle des neiges (taïga).
    /// Chacune a deux grandes portes, des tours d'angle, une avenue pavée, un marché, une auberge, une échoppe, une armurerie,
    /// une caserne, son monument (où l'on rencontre le seigneur), des habitants et des gardes.
    /// Elles changent avec la guerre (War.Stage) : étendards, camps, maisons brûlées, puis la fête quand la paix revient.
    /// On ne les construit que quand on approche (elles sont grandes). Les cités découvertes : PlusState.citiesFound (un bit chacune).
    /// </summary>
    public class Cities : MonoBehaviour
    {
        static PlusState S => P.S;

        public static readonly string[] Names = { "Tetsugane", "Hoshizuna", "Midoriya", "Shirotaki" };
        public static readonly string[] Titles = { "la forteresse de fer", "la cité des sables et des étoiles", "la cité de l'arbre géant", "la citadelle des neiges" };
        public static readonly Vector2[] Centers = { new Vector2(216f, -180f), new Vector2(84f, -216f), new Vector2(-78f, -216f), new Vector2(-222f, 222f) };
        static readonly string[] Lords = { "le seigneur Gōtetsu", "le grand astronome Hoshino", "la gardienne Kodama", "la dame Shirayuki" };

        /// <summary>La moitié de la cité, remparts compris (en cases).</summary>
        public const float HalfW = 26f, HalfH = 20f;

        static readonly string[] Welcome =
        {
            "Des murs noirs, des cheminées qui crachent, et le bruit des marteaux partout. Ici, même les chats portent une armure.",
            "Des arches de sable, un dôme bleu, et une lunette pointée vers le ciel. La nuit, toute la ville lève la tête.",
            "La cité est construite sous un arbre si grand qu'il fait sa propre pluie. Des maisons pendent à ses branches.",
            "Un château blanc, des toits bleus couverts de neige, et des gens qui te saluent en soufflant de la buée.",
        };
        static readonly string[][] People =
        {
            new[] { "Kurogane", "Tetsuya", "Hagane", "Sumi", "Kōki", "Rin" },
            new[] { "Hoshi", "Suna", "Kaito", "Mira", "Subaru", "Aya" },
            new[] { "Kiko", "Midori", "Ha", "Shinrin", "Tsuta", "Moe" },
            new[] { "Yuki", "Kōri", "Shimo", "Fuyu", "Sayuki", "Tōma" },
        };
        static readonly string[][] Local =
        {
            new[] { "« Tu n'as pas d'armure ? Ici, c'est comme sortir sans chaussures. »", "« Mon père forge, mon grand-père forgeait, et mon chat dort sur l'enclume. »" },
            new[] { "« Cette nuit, une étoile filante est tombée derrière les dunes. Il paraît qu'on peut la miner. »", "« Ici, on lit l'avenir dans les étoiles. Le mien dit : « mange un gâteau ». »" },
            new[] { "« Ne marche pas sur les racines, elles sont chatouilleuses. »", "« L'arbre a mille ans. Il se souvient de tout. Il ne parle juste pas très vite. »" },
            new[] { "« Couvre-toi les oreilles ! Ici, le vent les prend pour des glaçons. »", "« La dame Shirayuki a battu un ours au bras de fer. L'ours est resté pour le thé. »" },
        };

        public static bool Found(int i) => S != null && (S.citiesFound & (1 << i)) != 0;

        /// <summary>Dans une cité (remparts compris) ou tout près.</summary>
        public static bool Inside(Vector2 p, float extra = 0f)
        {
            foreach (var c in Centers) if (Mathf.Abs(p.x - c.x) < HalfW + extra && Mathf.Abs(p.y - c.y) < HalfH + extra) return true;
            return false;
        }

        /// <summary>La cité la plus proche (-1 = aucune à moins de « range »).</summary>
        public static int Nearest(Vector2 p, float range)
        {
            int best = -1;
            float bd = range;
            for (int i = 0; i < Centers.Length; i++) { float d = Vector2.Distance(p, Centers[i]); if (d < bd) { bd = d; best = i; } }
            return best;
        }

        static Vector2 At(int i, float x, float y) => Centers[i] + new Vector2(x, y);

        readonly Transform[] roots = new Transform[4];
        readonly int[] builtStage = { -1, -1, -1, -1 };
        readonly List<RealmNpc>[] walkers = new List<RealmNpc>[4];
        float next;

        // ------------------------------------------------------------------ Construire et défaire

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            if (!P.Started || P.Player == null) return;
            Vector2 me = P.Player.transform.position;
            bool outside = P.Outside;
            int stage = War.Stage;
            for (int i = 0; i < Centers.Length; i++)
            {
                float d = Vector2.Distance(me, Centers[i]);
                bool want = outside ? d < 75f : roots[i] != null && d < 110f; // garder la cité si on entre dans une maison tout près
                if (want && (roots[i] == null || builtStage[i] != stage)) Build(i, stage);
                else if (!want && roots[i] != null && d > 95f) Tear(i);
                if (outside && d < 24f && !Found(i) && !VillageGame.UIBlocking) Arrive(i);

                // Les habitants sortent le jour (et pas quand la cité est assiégée)
                bool live = roots[i] != null && outside && d < 45f && PackArt.Has && LifeManager.Hour >= 6f && LifeManager.Hour < 21f;
                var list = walkers[i] ??= new List<RealmNpc>();
                if (live && list.Count == 0) for (int k = 0; k < People[i].Length; k++) list.Add(Walker(i, k));
                else if (!live && list.Count > 0) { foreach (var n in list) if (n != null) Destroy(n.gameObject); list.Clear(); }
            }
        }

        void Tear(int i)
        {
            if (roots[i] != null) Destroy(roots[i].gameObject);
            roots[i] = null;
            builtStage[i] = -1;
            if (walkers[i] != null) { foreach (var n in walkers[i]) if (n != null) Destroy(n.gameObject); walkers[i].Clear(); }
        }

        void Build(int i, int stage)
        {
            Tear(i);
            var root = new GameObject("Cité : " + Names[i]).transform;
            root.SetParent(transform, false);
            roots[i] = root;
            builtStage[i] = stage;

            Ground(i, root);
            Walls(i, root, stage);
            Center(i, root);
            Districts(i, root, stage);
            Guards(i, root, stage);
            WarLook(i, root, stage);
        }

        // ------------------------------------------------------------------ Le sol pavé

        void Ground(int i, Transform root)
        {
            Pave(i, root, -2, -20, 4, 18);   // l'avenue du sud
            Pave(i, root, -2, 7, 4, 13);     // l'avenue du nord, derrière le monument
            Pave(i, root, -25, -11, 50, 3);  // la rue qui traverse
            Pave(i, root, -12, -3, 24, 11);  // la place
        }

        void Pave(int i, Transform root, int x, int y, int w, int h)
        {
            var sr = P.Game.CreateSprite("Pavés", CityArt.Paving(i, w, h), At(i, x, y), root, -90);
            sr.spriteSortPoint = SpriteSortPoint.Center;
        }

        // ------------------------------------------------------------------ Les remparts

        void Walls(int i, Transform root, int stage)
        {
            var front = CityArt.Rampart(i);
            var side = CityArt.RampartSide(i);
            for (float x = -24f; x <= 24f; x += 2f)
            {
                if (Mathf.Abs(x) < 4f) continue; // les portes
                P.Game.CreateSprite("Rempart", front, At(i, x, HalfH), root);
                P.Game.CreateSprite("Rempart", front, At(i, x, -HalfH), root);
            }
            for (float y = -HalfH + 1f; y < HalfH - 1f; y += 2f)
            {
                P.Game.CreateSprite("Rempart", side, At(i, -HalfW, y), root);
                P.Game.CreateSprite("Rempart", side, At(i, HalfW, y), root);
            }
            foreach (var (x, y) in new[] { (-HalfW, -HalfH), (HalfW, -HalfH), (-HalfW, HalfH), (HalfW, HalfH) })
            {
                var t = P.Game.CreateSprite("Tour d'angle", CityArt.Tower(i), At(i, x, y - 0.6f), root);
                P.Solid(t.gameObject, 2.8f, 1.6f);
                Farming.NightLight.Create(t.transform, new Vector3(0f, 2.3f, 0f), new Color(1f, 0.75f, 0.4f), 2.6f, 0.8f);
            }
            // Les murs pleins (un seul grand bloc par côté, en laissant le passage des portes)
            Block(root, At(i, -14.75f, HalfH + 0.4f), new Vector2(21.5f, 1f));
            Block(root, At(i, 14.75f, HalfH + 0.4f), new Vector2(21.5f, 1f));
            Block(root, At(i, -14.75f, -HalfH + 0.4f), new Vector2(21.5f, 1f));
            Block(root, At(i, 14.75f, -HalfH + 0.4f), new Vector2(21.5f, 1f));
            Block(root, At(i, -HalfW, 0f), new Vector2(1f, HalfH * 2f));
            Block(root, At(i, HalfW, 0f), new Vector2(1f, HalfH * 2f));

            bool shut = i == 0 && War.GatesShut;
            foreach (float y in new[] { -HalfH, HalfH })
            {
                var g = P.Game.CreateSprite(shut ? "Grande porte (fermée)" : "Grande porte", CityArt.Gate(i, !shut), At(i, 0f, y - 0.2f), root);
                Block(g.transform, At(i, -2.4f, y + 0.4f), new Vector2(1.4f, 1f));
                Block(g.transform, At(i, 2.4f, y + 0.4f), new Vector2(1.4f, 1f));
                if (shut)
                {
                    Block(g.transform, At(i, 0f, y + 0.4f), new Vector2(3.6f, 1f));
                    P.Prop(g.gameObject, p => "Frapper à la grande porte", p =>
                    {
                        P.Say("Un garde, derrière la porte", War.Stage >= 2
                            ? "« Par ordre du seigneur Gōtetsu, Tetsugane est fermée. Les amis des yokai ne passent pas. Et ton renard a une tête d'ami des yokai. »"
                            : "« Fermé ! Le seigneur prépare quelque chose de grand. Repasse… plus tard. Beaucoup plus tard. »", 5f);
                        return true;
                    }, 2.5f);
                }
                foreach (float x in new[] { -2.2f, 2.2f })
                {
                    var lamp = P.Game.CreateSprite("Lanterne de la porte", VillageArt.StoneLantern(), At(i, x * 2f, y - (y < 0 ? 1.2f : -0.2f)), root);
                    Farming.NightLight.Create(lamp.transform, new Vector3(0f, 0.9f, 0f), new Color(1f, 0.78f, 0.45f), 3f, 0.9f);
                }
            }
        }

        static void Block(Transform parent, Vector2 at, Vector2 size)
        {
            var go = new GameObject("Mur");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.AddComponent<BoxCollider2D>().size = size;
        }

        // ------------------------------------------------------------------ La place et le monument

        void Center(int i, Transform root)
        {
            var mark = P.Game.CreateSprite(Names[i], CityArt.Landmark(i), At(i, 0f, 8f), root);
            P.Solid(mark.gameObject, i == 2 ? 3.5f : 6.4f, 1.4f);
            VillageDecor.AddShadow(mark.transform, 7, 0.2f);
            P.Prop(mark.gameObject, p => i == 2 ? "Entrer dans l'arbre-sanctuaire" : $"Demander audience : {Lords[i]}", p => { Lord(i); return true; }, 3.6f);
            var glow = i == 0 ? new Color(1f, 0.5f, 0.25f) : i == 1 ? new Color(0.55f, 0.75f, 1f) : i == 2 ? new Color(1f, 0.8f, 0.4f) : new Color(1f, 0.85f, 0.55f);
            Farming.NightLight.Create(mark.transform, new Vector3(0f, 2f, 0f), glow, 6f, 1f);
            if (i == 0) foreach (float x in new[] { -3f, 3f }) mark.gameObject.AddComponent<ChimneySmoke>().from = new Vector2(x, 4.6f);

            // Le marché sur la place
            string[] stalls = { "Étal des grillades", "Étal du pays", "Étal des douceurs", "Étal du voyageur" };
            var spots = new[] { (-8.5f, -1f), (-8.5f, 3.5f), (8.5f, -1f), (8.5f, 3.5f) };
            for (int k = 0; k < 4; k++)
            {
                int kk = k;
                var info = BuildingDatabase.Get(BuildingId.Etal);
                var sr = P.Game.CreateSprite(stalls[k], BuildingFactory.SpriteFor(info, 0), At(i, spots[k].Item1, spots[k].Item2), root);
                P.Solid(sr.gameObject, 2.6f, 0.6f);
                P.Prop(sr.gameObject, p => "Regarder : " + stalls[kk].ToLower(), p => { Stall(i, kk); return true; });
            }
            foreach (var (x, y) in new[] { (-4f, -2f), (4f, -2f), (-4f, 5.5f), (4f, 5.5f) })
            {
                var lamp = P.Game.CreateSprite("Lanterne de pierre", VillageArt.StoneLantern(), At(i, x, y), root);
                P.Solid(lamp.gameObject, 0.6f, 0.4f);
                Farming.NightLight.Create(lamp.transform, new Vector3(0f, 0.9f, 0f), new Color(1f, 0.78f, 0.45f), 3f, 0.9f);
            }
            var board = PackArt.Load("Decor/Tableau");
            if (board != null)
            {
                var b = P.Game.CreateSprite("Panneau de la cité", board, At(i, -5.5f, -4.5f), root);
                P.Solid(b.gameObject, 0.7f, 0.4f);
                P.Prop(b.gameObject, p => "Lire le panneau de la cité", p => { Board(i); return true; });
            }
            var well = GameArt.Building(BuildingId.Puits);
            if (well != null)
            {
                var w = P.Game.CreateSprite("Puits de la cité", well, At(i, 5.5f, -4.5f), root);
                P.Solid(w.gameObject, 1.6f, 0.5f);
                P.Prop(w.gameObject, p => "Boire au puits", p => { p.GetComponent<PlayerHealth>()?.Heal(4); AudioManager.Play(Sfx.Water); P.Toast("L'eau est fraîche (+1 cœur).", 2.5f); return true; });
            }
        }

        // ------------------------------------------------------------------ Les quartiers

        static readonly (float x, float y)[] HouseSpots =
        {
            (-22f, -16f), (-16f, -16f), (-10f, -16f), (10f, -16f), (16f, -16f), (22f, -16f),
            (-22f, -6.5f), (-16f, -6.5f), (-10f, -6.5f), (10f, -6.5f), (16f, -6.5f), (22f, -6.5f),
            (-22f, 3f), (-16f, 3f), (16f, 3f), (22f, 3f),
            (-22f, 12f), (-16f, 12f), (-10f, 12f), (10f, 12f), (16f, 12f), (22f, 12f),
        };

        void Districts(int i, Transform root, int stage)
        {
            for (int k = 0; k < HouseSpots.Length; k++)
            {
                var (x, y) = HouseSpots[k];
                if (k == 2) { House(i, root, BuildingId.Auberge, x, y, "Auberge", () => Inn(i)); continue; }
                if (k == 3) { House(i, root, BuildingId.Echoppe, x, y, "Échoppe", () => Shop(i)); continue; }
                if (k == 8) { Armory(i, root, x, y); continue; }
                if (k == 9) { House(i, root, BuildingId.GrandeMaison, x, y, "Caserne", () => Barracks(i)); continue; }
                // Midoriya pendant la guerre : des maisons brûlées par les forges de fer
                if (i == 2 && stage >= 2 && stage < 5 && (k == 18 || k == 20 || k == 13))
                {
                    var b = P.Game.CreateSprite("Maison brûlée", CityArt.Burnt(), At(i, x, y), root);
                    P.Solid(b.gameObject, 2.6f, 0.6f);
                    P.Prop(b.gameObject, p => "Regarder la maison brûlée", p => { P.Say("Une maison de Midoriya", stage >= 4 ? "« Les soldats de fer ont pris le bois des poutres pour leurs fourneaux. Tout le reste a brûlé. » Un petit pot de fleurs a survécu, sur le seuil." : "Il ne reste que les poutres. Sur le seuil, quelqu'un a laissé un petit pot de fleurs, pour dire « on reviendra ».", 5f); return true; }, 1.5f);
                    continue;
                }
                House(i, root, HomeOf(i, k), x, y, "Maison", null);
            }

            // Ce qu'il y a dans les rues, selon la cité
            for (int k = 0; k < 10; k++)
            {
                float x = (k % 2 == 0 ? -1f : 1f) * (5f + (k / 2) * 4.2f), y = k % 4 < 2 ? -13f : -8f;
                Sprite s = i == 0 ? (k % 3 == 0 ? VillageArt.WoodPile() : VillageArt.Crates())
                    : i == 1 ? (k % 3 == 0 ? VillageArt.Crates() : PackArt.Load("Decor/Tonneau"))
                    : i == 2 ? VillageArt.Bamboo(k % 4)
                    : (k % 2 == 0 ? VillageArt.WoodPile() : VillageArt.StoneLantern());
                if (s == null) continue;
                var go = P.Game.CreateSprite("Décor de la cité", s, At(i, x, y), root);
                P.Solid(go.gameObject, 1f, 0.4f);
            }
            if (i == 2 || i == 1) for (int k = 0; k < 8; k++) P.Game.CreateSprite("Massif de fleurs", VillageArt.FlowerBed(k % 3), At(i, -20f + k * 5.6f, 8.2f), root);
        }

        static BuildingId HomeOf(int i, int k)
        {
            switch (i)
            {
                case 0: return k % 3 == 0 ? BuildingId.GrandeMaison : BuildingId.MaisonPierre;
                case 1: return k % 2 == 0 ? BuildingId.MaisonOrange : BuildingId.MaisonPierre;
                case 2: return k % 3 == 0 ? BuildingId.MaisonRouge : BuildingId.MaisonBois;
                default: return k % 2 == 0 ? BuildingId.MaisonBois : BuildingId.MaisonPierre;
            }
        }

        static readonly Color[] Tints = { new Color(0.72f, 0.7f, 0.76f), new Color(1f, 0.96f, 0.88f), new Color(0.9f, 1f, 0.88f), new Color(0.94f, 0.97f, 1f) };

        void House(int i, Transform root, BuildingId id, float x, float y, string label, System.Action use)
        {
            var info = BuildingDatabase.Get(id);
            if (info == null) return;
            Sprite look = null;
            if (use == null && i == 3 && id == BuildingId.MaisonBois) look = RealmArt.Cabin(false);
            if (use == null && i == 1 && id == BuildingId.MaisonOrange && (int)(x + y) % 3 == 0) look = VolcanoArt.Tent();
            var sr = P.Game.CreateSprite($"{label} de {Names[i]}", look ?? BuildingFactory.SpriteFor(info, 0), At(i, x, y), root);
            if (look == null) sr.color = Tints[i];
            var go = sr.gameObject;
            P.Solid(go, info.size.x - 0.25f, Mathf.Max(0.5f, info.size.y - 0.4f));
            VillageDecor.AddShadow(go.transform, info.size.x, 0.2f);
            var warm = new Color(1f, 0.78f, 0.45f);
            Farming.NightLight.Create(go.transform, new Vector3(-0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
            Farming.NightLight.Create(go.transform, new Vector3(0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
            if (look == null && (i == 0 || i == 3)) go.AddComponent<ChimneySmoke>().from = new Vector2(info.size.x * 0.22f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.7f : 2.5f);
            if (use != null) P.Prop(go, p => label == "Auberge" ? "Entrer à l'auberge" : label == "Échoppe" ? "Entrer dans l'échoppe" : "Entrer dans la caserne", p => { use(); return true; });
            else P.Prop(go, p => "Frapper à la porte", p => { Knock(i, x, y); return true; });
        }

        void Armory(int i, Transform root, float x, float y)
        {
            var sr = P.Game.CreateSprite("Armurerie de " + Names[i], GameArt.Building(BuildingId.Forge), At(i, x, y), root);
            P.Solid(sr.gameObject, 2.6f, 1.2f);
            sr.gameObject.AddComponent<ChimneySmoke>().from = new Vector2(0.47f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.1f : 3f);
            Farming.NightLight.Create(sr.transform, new Vector3(0.45f, 1.1f, 0f), new Color(1f, 0.55f, 0.25f), 2.6f, 1f);
            P.Prop(sr.gameObject, p => "Entrer dans l'armurerie", p => { Armory(i); return true; });
        }

        static void Knock(int i, float x, float y)
        {
            string who = People[i][Mathf.Abs((int)(x * 3 + y)) % People[i].Length];
            string[] answers =
            {
                $"{who} entrouvre la porte : {Local[i][Mathf.Abs((int)x) % 2]}",
                $"{who}, tout bas : {War.Rumor(P.Hash(who + LifeManager.Day))}",
                "Personne ne répond. Derrière la porte, quelqu'un chante faux en faisant la vaisselle.",
            };
            P.Say("Maison de " + Names[i], answers[Mathf.Abs(P.Hash(who + LifeManager.Day + x)) % answers.Length], 5f);
        }

        // ------------------------------------------------------------------ Les gardes et les habitants

        void Guards(int i, Transform root, int stage)
        {
            var sheet = SideQuests.Sheet("Samurai");
            var tint = i == 0 ? new Color(0.75f, 0.7f, 0.72f) : i == 3 ? new Color(0.85f, 0.92f, 1f) : Color.white;
            foreach (var (x, y) in new[] { (-4.5f, -HalfH - 1.2f), (4.5f, -HalfH - 1.2f), (-4.5f, HalfH - 1.5f), (4.5f, HalfH - 1.5f) })
            {
                var at = At(i, x, y);
                var n = RealmNpc.Create("Garde", sheet, tint, at, root, 0f);
                n.from = n.to = at;
                n.hint = () => "Parler au garde";
                n.talk = () => P.Say($"Garde de {Names[i]}", GuardLine(i), 5f);
            }
        }

        static string GuardLine(int i)
        {
            int s = War.Stage;
            if (s >= 5) return i == 0 ? "« Bienvenue à Tetsugane ! Oui, bienvenue. Je m'entraîne à le dire. Le seigneur dit qu'il faut sourire, maintenant. »" : "« La paix ! Je garde la porte quand même. On ne sait jamais : des fois, il y a des gâteaux à protéger. »";
            if (i == 0) return s == 0 ? "« Tetsugane, la cité du fer. Ne touche à rien, tout est chaud. »" : "« Circule. Le seigneur Gōtetsu n'aime pas les curieux. Ni les renards. Surtout les renards. »";
            if (s >= 3) return i == 1 ? "« Ils sont à l'est de nos murs, avec leurs canons. Si tu sais te battre, la caserne a besoin de toi. »" : "« Shirotaki ne tombera pas. Ni Hoshizuna. Ni personne. La dame Shirayuki l'a dit, et elle tient toujours parole. »";
            if (s >= 1) return "« On a doublé la garde. Paraît que Tetsugane fabrique des canons à la chaîne. Des canons ! Pour quoi faire, des canons ? »";
            return $"« Bienvenue à {Names[i]}, voyageur ! Le marché est sur la place, l'auberge à gauche, et les ennuis… nulle part, j'espère. »";
        }

        RealmNpc Walker(int i, int k)
        {
            string name = People[i][k];
            var start = At(i, k % 2 == 0 ? -1f : 1f, -16f + k * 3f);
            var n = RealmNpc.Create(name, SideQuests.Sheet(name), Color.white, start, transform, 0f);
            bool street = k % 2 == 0;
            n.from = street ? At(i, -20f + k * 2f, -10f) : At(i, k % 3 == 0 ? -1f : 1f, -17f);
            n.to = street ? At(i, 4f + k * 3f, -10f) : At(i, (k - 3) * 3f, 1f);
            n.hint = () => $"Parler à {name}";
            n.talk = () => P.Say($"{name}, de {Names[i]}", (P.Hash(name + LifeManager.Day) & 1) == 0 ? War.Rumor(P.Hash(name + k + LifeManager.Day)) : Local[i][k % 2], 5f);
            return n;
        }

        // ------------------------------------------------------------------ La guerre se voit

        void WarLook(int i, Transform root, int stage)
        {
            bool fight = stage >= 1 && stage < 5;
            if (stage >= 5)
            {
                // La paix : des guirlandes sur l'avenue, les deux étendards côte à côte
                for (int k = 0; k < 6; k++) P.Game.CreateSprite("Guirlande de fête", VillageArt.Garland(4), At(i, k % 2 == 0 ? -3.2f : 1.2f, -18f + (k / 2) * 5f), root);
                foreach (float x in new[] { -6f, 6f }) foreach (int side in new[] { 0, 1 }) P.Game.CreateSprite("Étendard", CityArt.Banner(side), At(i, x + side * 0.9f, -18.5f), root);
                return;
            }
            if (!fight) return;
            if (i == 0)
            {
                // Tetsugane s'arme : étendards rouges sur l'avenue, canons et tentes devant la porte
                for (int k = 0; k < 6; k++) P.Game.CreateSprite("Étendard de Tetsugane", CityArt.Banner(0), At(i, k % 2 == 0 ? -2.6f : 2.6f, -17f + (k / 2) * 5f), root);
                foreach (float x in new[] { -6.5f, 6.5f }) { var c = P.Game.CreateSprite("Canon", CityArt.Cannon(), At(i, x, -HalfH - 2.4f), root); P.Solid(c.gameObject, 2f, 0.6f); }
                if (stage >= 2) for (int k = 0; k < 6; k++) Tent(root, 0, At(i, -16f + k * 6.4f, -HalfH - 7f - (k % 2) * 2.5f));
                if (stage >= 2) foreach (float x in new[] { -11f, 11f }) Barricade(root, At(i, x, -HalfH - 3.2f));
            }
            else if (i == 1 && stage >= 3)
            {
                // Hoshizuna assiégée : le camp de fer à l'est, hors des murs
                for (int k = 0; k < 5; k++) Tent(root, 0, At(i, HalfW + 6f + (k % 2) * 4f, -12f + k * 6f));
                for (int k = 0; k < 4; k++) { var c = P.Game.CreateSprite("Canon", CityArt.Cannon(), At(i, HalfW + 3.2f, -9f + k * 6f), root); P.Solid(c.gameObject, 2f, 0.6f); c.flipX = true; }
                for (int k = 0; k < 6; k++) P.Game.CreateSprite("Étendard de Tetsugane", CityArt.Banner(0), At(i, HalfW + 11.5f, -14f + k * 5.6f), root);
                foreach (float x in new[] { -9f, 9f }) Barricade(root, At(i, x, -HalfH - 2.5f));
            }
            else if (i == 2 && stage >= 2)
            {
                // Midoriya accueille les familles
                for (int k = 0; k < 4; k++) Tent(root, 1, At(i, -21f + k * 4.5f, -1.5f));
            }
            else if (i == 3 && stage >= 2)
            {
                // Shirotaki rassemble les défenseurs : l'étendard bleu, des tentes à l'entraînement
                for (int k = 0; k < 6; k++) P.Game.CreateSprite("Étendard bleu", CityArt.Banner(1), At(i, k % 2 == 0 ? -2.6f : 2.6f, -17f + (k / 2) * 5f), root);
                for (int k = 0; k < 5; k++) Tent(root, 1, At(i, -14f + k * 7f, -HalfH - 6.5f - (k % 2) * 2f));
                foreach (float x in new[] { -8f, 8f }) Barricade(root, At(i, x, -HalfH - 2.8f));
            }
        }

        static void Tent(Transform root, int side, Vector2 at)
        {
            var t = P.Game.CreateSprite("Tente de soldats", CityArt.WarTent(side), at, root);
            P.Solid(t.gameObject, 2.2f, 0.6f);
            if (side == 0) P.Prop(t.gameObject, p => "Regarder la tente", p => { P.Say("Une tente de Tetsugane", "Des cartes du pays, des rangées de lanternes noires bien rangées dans des caisses, et une étiquette : « pour les fourneaux ».", 5f); return true; }, 1.4f);
        }

        static void Barricade(Transform root, Vector2 at)
        {
            var b = P.Game.CreateSprite("Barricade", CityArt.Barricade(), at, root);
            P.Solid(b.gameObject, 2.4f, 0.5f);
        }

        // ------------------------------------------------------------------ Arriver

        static void Arrive(int i)
        {
            S.citiesFound |= 1 << i;
            int n = 0;
            for (int k = 0; k < Centers.Length; k++) if (Found(k)) n++;
            Skills.AddXp(50);
            P.Inv.AddCoins(100);
            P.Say($"{Names[i]}, {Titles[i]}", $"{Welcome[i]}\n<size=20>Grande cité découverte ({n}/{Centers.Length}) : +100 pièces, +50 expérience. Elle apparaît sur la carte.</size>", 7f);
            AudioManager.Play(Sfx.Spirit);
            if (n == Centers.Length) { P.Give(ItemId.Diamant, 2); P.Toast("Tu as vu les quatre grandes cités ! +2 diamants", 5f); }
        }

        // ------------------------------------------------------------------ Le seigneur

        static void NewDay()
        {
            if (S.cityDay == LifeManager.Day) return;
            S.cityDay = LifeManager.Day;
            S.cityDone = 0;
        }

        static readonly (ItemId item, int n, int coins)[][] Requests =
        {
            new[] { (ItemId.Charbon, 10, 160), (ItemId.Minerai, 10, 170), (ItemId.Lingot, 4, 200) },
            new[] { (ItemId.Cristal, 2, 220), (ItemId.Papier, 8, 140), (ItemId.Onigiri, 6, 150) },
            new[] { (ItemId.Radis, 8, 130), (ItemId.Poisson, 6, 150), (ItemId.Planche, 12, 160) },
            new[] { (ItemId.Bois, 30, 150), (ItemId.Fourrure, 3, 190), (ItemId.Soupe, 4, 150) },
        };

        static string LordLine(int i)
        {
            int s = War.Stage;
            switch (i)
            {
                case 0:
                    if (s >= 5) return "Gōtetsu|« Mes fourneaux sont froids. C'est la première fois que j'entends le silence, ici. Il est… beau. Merci, petit. Et merci, renard. »";
                    if (s >= 4) return "Gōtetsu|« Tu es entré dans ma cité. Alors écoute : les yokai ont mangé ce pays. Je ne laisserai pas recommencer. »";
                    return "Un intendant|« Le seigneur ne reçoit personne. Il est occupé. Avec quoi ? Ça ne te regarde pas. Avec des canons. Ça ne te regarde toujours pas. »";
                case 1:
                    if (s >= 5) return "Hoshino|« Les étoiles sont revenues à leur place. Enfin, elles n'étaient jamais parties : c'est nous qui avions arrêté de les regarder. »";
                    if (s >= 3) return "Hoshino|« Ils sont à nos portes. Mes lunettes voient les étoiles à mille lieues, et je ne vois pas comment on va s'en sortir. Aide-nous. »";
                    return "Hoshino|« Bienvenue à l'observatoire ! J'ai vu une étoile bouger, cette nuit, du côté de Tetsugane. Une étoile rouge. Ça ne me plaît pas. »";
                case 2:
                    if (s >= 5) return "Kodama|« L'arbre a fait une nouvelle branche. Juste au-dessus de la maison brûlée. Il se souvient, tu vois. Et il répare. »";
                    if (s >= 2) return "Kodama|« Les forges de fer ont faim de bois. Elles coupent nos arbres, et l'arbre-sanctuaire pleure de la sève. Les familles arrivent ici, tu les as vues. »";
                    return "Kodama|« Chut… Écoute. L'arbre respire. Il dit que tu as l'air gentil. Il se trompe rarement. »";
                default:
                    if (s >= 5) return "Shirayuki|« Mon étendard bleu dort au fond d'un coffre. Je souhaite qu'il n'en sorte jamais. Viens boire le thé, guerrier. »";
                    if (s >= 2) return "Shirayuki|« Le fer veut tout. Shirotaki ne donnera rien. Tous ceux qui veulent défendre leur village sont les bienvenus ici. »";
                    return "Shirayuki|« Une visiteuse ! Ou un visiteur. Peu importe : ici, tout le monde a droit à une couverture et à un bol de soupe. »";
            }
        }

        static void Lord(int i)
        {
            NewDay();
            var e = new List<ShopUI.Entry>();
            string line = LordLine(i);
            int bar = line.IndexOf('|');
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("lieu"), label = () => $"<b>{line.Substring(0, bar)}</b>\n<size=19>{line.Substring(bar + 1)}</size>", onClick = () => { } });
            var (item, n, coins) = Requests[i][Mathf.Abs(P.Hash($"cite_{i}_{LifeManager.Day}")) % Requests[i].Length];
            bool open = !(i == 0 && War.GatesShut);
            if (open)
                e.Add(new ShopUI.Entry
                {
                    icon = ItemDatabase.Icon(item),
                    label = () => (S.cityDone & (1 << i)) != 0
                        ? "<b>La cité te remercie pour aujourd'hui</b>\n<size=19>Une autre demande demain.</size>"
                        : $"<b>Apporter {n} {ItemDatabase.Name(item)}</b>  (tu en as {P.Inv.Count(item)})\n<size=19>Récompense : {coins} pièces</size>",
                    onClick = () =>
                    {
                        NewDay();
                        if ((S.cityDone & (1 << i)) != 0) return;
                        if (P.Inv.Count(item) < n) { P.Toast($"Il te manque {n - P.Inv.Count(item)} {ItemDatabase.Name(item)}.", 3f); return; }
                        P.Inv.Remove(item, n);
                        P.Inv.AddCoins(coins);
                        S.cityDone |= 1 << i;
                        var b = BiomeMap.At(Centers[i]);
                        if (b != Biome.Village) Fame.Gain((int)b, 8);
                        AudioManager.Play(Sfx.Coin);
                        P.Toast($"{Names[i]} te remercie : +{coins} pièces", 3.5f);
                    },
                });
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("direction"), label = () => $"<b>La guerre</b>\n<size=19>{War.Status}</size>", onClick = () => { } });
            ShopUI.Instance?.Open($"{Names[i]} : {Lords[i]}", e);
        }

        // ------------------------------------------------------------------ Les boutiques

        static ShopUI.Entry Buy(ItemId item, int n, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"<b>{n} {ItemDatabase.Name(item)}</b> : {price} pièces\n<size=19>Tu en as {P.Inv.Count(item)}</size>",
            onClick = () =>
            {
                if (!P.Inv.SpendCoins(price)) { P.Toast($"Il faut {price} pièces.", 2.5f); return; }
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
                P.Toast($"+{n} {ItemDatabase.Name(item)}", 2f);
            },
        };

        static void Shop(int i)
        {
            var e = new List<ShopUI.Entry> { Buy(ItemId.Talisman, 1, 25), Buy(ItemId.Planche, 8, 45), Buy(ItemId.Papier, 4, 35) };
            switch (i)
            {
                case 0: e.Add(Buy(ItemId.Lingot, 2, 90)); e.Add(Buy(ItemId.Charbon, 6, 60)); e.Add(Buy(ItemId.PierreFeu, 1, 110)); break;
                case 1: e.Add(Buy(ItemId.MineraiOr, 2, 100)); e.Add(Buy(ItemId.Cristal, 1, 110)); e.Add(Buy(ItemId.FerCeleste, 1, 140)); break;
                case 2: e.Add(Buy(ItemId.FleurDeLune, 1, 75)); e.Add(Buy(ItemId.Bois, 20, 50)); e.Add(Buy(ItemId.GraineLune, 3, 40)); break;
                default: e.Add(Buy(ItemId.Fourrure, 2, 65)); e.Add(Buy(ItemId.GlaceEternelle, 1, 85)); e.Add(Buy(ItemId.Soupe, 2, 30)); break;
            }
            if (War.Peace && i == 0) e.Add(Buy(ItemId.LingotOr, 1, 260)); // la paix ouvre les meilleurs stocks
            ShopUI.Instance?.Open($"Échoppe de {Names[i]}", e);
        }

        static void Stall(int i, int k)
        {
            List<ShopUI.Entry> e;
            switch (k)
            {
                case 0: e = new List<ShopUI.Entry> { Buy(ItemId.Onigiri, 2, 20), Buy(ItemId.Ragout, 1, 30) }; break;
                case 1: e = new List<ShopUI.Entry> { i == 0 ? Buy(ItemId.Minerai, 4, 50) : i == 1 ? Buy(ItemId.Perle, 1, 80) : i == 2 ? Buy(ItemId.FleurDeLune, 1, 70) : Buy(ItemId.GlaceEternelle, 1, 80) }; break;
                case 2: e = new List<ShopUI.Entry> { Buy(ItemId.Dango, 2, 24), Buy(ItemId.Sushi, 1, 35) }; break;
                default: e = new List<ShopUI.Entry> { Buy(ItemId.Soupe, 1, 18), Buy(ItemId.Talisman, 2, 45) }; break;
            }
            ShopUI.Instance?.Open($"{Names[i]} : le marché", e);
        }

        static void Armory(int i)
        {
            var e = new List<ShopUI.Entry> { Buy(ItemId.Lingot, 3, 120), Buy(ItemId.Charbon, 8, 70), Buy(ItemId.Talisman, 3, 65) };
            if (i == 0 || War.Peace) e.Add(Buy(ItemId.LingotOr, 1, 280));
            if (i == 3) e.Add(Buy(ItemId.Fourrure, 4, 120));
            e.Add(new ShopUI.Entry { icon = UIArt.Icon("fabriquer"), label = () => "<b>La forge</b>\n<size=19>Pour forger, rien ne vaut la forge de Genzo, au village.</size>", onClick = () => { } });
            ShopUI.Instance?.Open($"Armurerie de {Names[i]}", e);
        }

        static void Inn(int i)
        {
            var e = new List<ShopUI.Entry>
            {
                new ShopUI.Entry
                {
                    icon = UIArt.Icon("lune"),
                    label = () => "<b>Se reposer : 30 pièces</b>\n<size=19>Tous tes cœurs, et trois minutes de protection</size>",
                    onClick = () =>
                    {
                        if (!P.Inv.SpendCoins(30)) { P.Toast("Il faut 30 pièces.", 2.5f); return; }
                        var hp = P.Player != null ? P.Player.GetComponent<PlayerHealth>() : null;
                        if (hp != null) { hp.Heal(hp.MaxQuarters); hp.Protect(180f); }
                        ShopUI.Instance?.Close();
                        P.Say($"Auberge de {Names[i]}", "Une grande chambre, un bain chaud, et un repas de trois plats. Tu repars en pleine forme !", 5f);
                    },
                },
            };
            ShopUI.Instance?.Open($"Auberge de {Names[i]}", e);
        }

        static void Barracks(int i)
        {
            var e = new List<ShopUI.Entry>
            {
                new ShopUI.Entry { icon = MapArt.Icon("direction"), label = () => $"<b>Où en est la guerre</b>\n<size=19>{War.Status}</size>", onClick = () => { } },
                new ShopUI.Entry
                {
                    icon = UIArt.Icon("piece"),
                    label = () => $"<b>Invasions repoussées : {S.invasionsWon}</b>\n<size=19>{(War.Fighting ? "Quand une invasion arrive, une flèche t'y mène. Chaque victoire compte." : War.Peace ? "Plus d'invasions : la paix est revenue." : "Pas encore d'invasion. Mais on s'entraîne, au cas où.")}</size>",
                    onClick = () => { },
                },
            };
            // Une récompense toutes les trois invasions repoussées
            int earned = S.invasionsWon / 3, taken = S.warMedals;
            if (earned > taken)
                e.Add(new ShopUI.Entry
                {
                    icon = ItemDatabase.Icon(ItemId.Diamant),
                    label = () => S.warMedals < S.invasionsWon / 3 ? "<b>Recevoir une médaille du courage</b>\n<size=19>1 diamant et 150 pièces</size>" : "<b>Médaille reçue !</b>",
                    onClick = () =>
                    {
                        if (S.warMedals >= S.invasionsWon / 3) return;
                        S.warMedals++;
                        P.Give(ItemId.Diamant, 1);
                        P.Inv.AddCoins(150);
                        AudioManager.Play(Sfx.Coin);
                        P.Toast("Une médaille du courage ! +1 diamant, +150 pièces", 3.5f);
                    },
                });
            ShopUI.Instance?.Open($"Caserne de {Names[i]}", e);
        }

        // ------------------------------------------------------------------ Le panneau

        static void Board(int here)
        {
            var e = new List<ShopUI.Entry>();
            Vector2 me = P.Player != null ? (Vector2)P.Player.transform.position : Centers[here];
            for (int k = 0; k < Centers.Length; k++)
            {
                int i = k;
                bool known = Found(i);
                e.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("lieu"),
                    label = () => known
                        ? $"<b>{Names[i]}, {Titles[i]}</b>{(i == here ? "  <color=#ffd870>(tu es ici)</color>" : "")}\n<size=18>À {Mathf.RoundToInt(Vector2.Distance(me, Centers[i]))} pas</size>"
                        : "<b>? ? ?</b>\n<size=18>Une grande cité pas encore découverte</size>",
                    onClick = () =>
                    {
                        if (!known || i == here) return;
                        ShopUI.Instance?.Close();
                        MapUI.Flag = Centers[i];
                        P.Toast($"Suis la flèche : {Names[i]}.", 3.5f);
                    },
                });
            }
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("direction"), label = () => $"<b>Nouvelles du pays</b>\n<size=19>{War.Rumor(P.Hash("panneau" + here + LifeManager.Day))}</size>", onClick = () => { } });
            ShopUI.Instance?.Open("Les grandes cités", e);
        }
    }
}
