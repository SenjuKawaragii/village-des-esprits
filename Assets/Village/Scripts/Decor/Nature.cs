using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Plus;
using Village.Realms;

namespace Village.Decor
{
    /// <summary>
    /// Un monde plus agréable à parcourir :
    /// - au lancement, la forêt autour du village est éclaircie (moins d'arbres, de rochers et de buissons, toujours les mêmes) ;
    /// - dans les biomes, des prairies fleuries et, de temps en temps, une curiosité à découvrir
    ///   (campement abandonné, petit sanctuaire, banc avec vue, cercle de fées, vieux puits, statue oubliée, charrette renversée).
    /// Chaque curiosité donne quelque chose une fois par jour.
    /// </summary>
    public class Nature : MonoBehaviour
    {
        static PlusState S => P.S;

        void Start() => Thin();

        // ------------------------------------------------------------------ Moins d'arbres et de rochers

        /// <summary>Ce qui reste, sur 100 (le choix dépend de la place : il est le même à chaque partie et chez les amis en coop).</summary>
        const int KeepTrees = 45, KeepRocks = 45, KeepBushes = 40;

        static bool Keep(Vector2 p, int percent) => Mathf.Abs(P.Hash($"nature_{Mathf.RoundToInt(p.x * 10f)}_{Mathf.RoundToInt(p.y * 10f)}")) % 100 < percent;

        static void Thin()
        {
            foreach (var h in Harvestable.All.ToArray())
            {
                if (h == null || h.ownColor) continue; // ce qui pousse dans les biomes est déjà réglé
                string n = h.gameObject.name;
                int keep = n.StartsWith("Arbre") ? KeepTrees : n.StartsWith("Rocher") ? KeepRocks : 100;
                if (keep < 100 && !Keep(h.transform.position, keep)) Destroy(h.gameObject);
            }
            foreach (var sr in FindObjectsByType<SpriteRenderer>())
                if (sr != null && sr.name.StartsWith("Buisson") && sr.GetComponentInParent<Harvestable>() == null && !Keep(sr.transform.position, KeepBushes))
                    Destroy(sr.gameObject);
        }

        // ------------------------------------------------------------------ Prairies et curiosités (appelé par Biomes pour chaque carré)

        /// <summary>Les paysages où l'herbe pousse assez pour des fleurs.</summary>
        static bool Green(Paysage l) => l == Paysage.Erables || l == Paysage.Prairie || l == Paysage.Cerisiers || l == Paysage.Jungle || l == Paysage.Taiga
            || l == Paysage.Bambous || l == Paysage.Savane || l == Paysage.Champignons || l == Paysage.Marais || l == Paysage.Cote;

        static bool Free(Vector2 p, float r)
        {
            if (Mathf.Abs(p.x) > BigMap.Half - 6f || Mathf.Abs(p.y) > BigMap.Half - 6f) return false;
            if (Mathf.Abs(p.x) < BiomeMap.Inner + 3f && Mathf.Abs(p.y) < BiomeMap.Inner + 3f) return false;
            if (BiomeMap.OnRoad(p, 2.8f) || BiomeMap.Cleared(p, 2f) || Hamlets.Near(p, 22f)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (BiomeMap.Blocked(q) || BiomeMap.GroundAt(q) == Ground.Mouvant) return false;
            }
            return !BiomeMap.Blocked(p);
        }

        /// <summary>Des fleurs et peut-être une curiosité dans ce carré. Renvoie les endroits où rien d'autre ne doit pousser.</summary>
        public static List<(Vector2 c, float r)> Dress(Vector2 o, int cx, int cy, Transform root)
        {
            var keep = new List<(Vector2, float)>();
            var rnd = new System.Random(cx * 31337 + cy * 7331 + 5);
            const float Cell = 20f;

            // Une prairie fleurie (un peu plus d'une fois sur quatre), parfois un grand champ
            var m = new Vector2(o.x + 4f + (float)rnd.NextDouble() * (Cell - 8f), o.y + 4f + (float)rnd.NextDouble() * (Cell - 8f));
            double roll = rnd.NextDouble();
            var look = BiomeMap.PaysageAt(m);
            if (roll < 0.3 && Green(look) && Free(m, 2f))
            {
                bool big = roll < 0.05;
                float rx = big ? 5.5f : 3.4f, ry = big ? 3.8f : 2.4f;
                int n = big ? 46 : 18;
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.283f, k = Mathf.Sqrt((float)rnd.NextDouble());
                    var p = m + new Vector2(Mathf.Cos(a) * rx * k, Mathf.Sin(a) * ry * k);
                    if (BiomeMap.Blocked(p)) continue;
                    var s = look == Paysage.Champignons && i % 3 == 0 ? BiomeArt.SmallMushrooms(i % 3)
                        : look == Paysage.Marais && i % 3 == 0 ? VillageArt.Reeds(i % 6)
                        : VillageArt.Wildflowers((cx + cy + i) % 6);
                    P.Game.CreateSprite("Fleurs des champs", s, p, root);
                }
                keep.Add((m, Mathf.Max(rx, ry) + 0.6f));
                Wildlife.Meadow(m); // les papillons aiment les fleurs
            }

            // Une curiosité (rare : environ un carré sur quinze)
            var c = new Vector2(o.x + 5f + (float)rnd.NextDouble() * (Cell - 10f), o.y + 5f + (float)rnd.NextDouble() * (Cell - 10f));
            int kind = rnd.Next(Kinds.Length);
            if (rnd.NextDouble() < 0.065 && Vector2.Distance(c, m) > 7f && Free(c, 3f))
            {
                Curio(kind, c, cx * 1000 + cy, BiomeMap.PaysageAt(c), root);
                keep.Add((c, 3.6f));
            }
            return keep;
        }

        static readonly string[] Kinds = { "Campement abandonné", "Petit sanctuaire", "Banc avec vue", "Cercle de fées", "Vieux puits", "Statue oubliée", "Charrette renversée" };

        static GameObject Thing(string name, Sprite s, Vector2 p, Transform root, float solid = 0f)
        {
            if (s == null) return null;
            var go = P.Game.CreateSprite(name, s, p, root).gameObject;
            if (solid > 0f) P.Solid(go, solid, 0.4f);
            return go;
        }

        static void Curio(int kind, Vector2 c, int key, Paysage look, Transform root)
        {
            GameObject main = null;
            var warm = new Color(1f, 0.75f, 0.45f);
            switch (kind)
            {
                case 0: // un campement abandonné : une tente, un feu éteint, des caisses
                    main = Thing(Kinds[kind], VolcanoArt.Tent(), c + new Vector2(-1f, 0.6f), root, 2.2f);
                    Thing("Feu éteint", BiomeLifeArt.Campfire(), c + new Vector2(1.4f, -0.6f), root, 0.6f);
                    Thing("Caisses", VillageArt.Crates(), c + new Vector2(2.2f, 0.9f), root, 1.4f);
                    break;
                case 1: // un petit sanctuaire : un jizo entre deux lanternes
                    main = Thing(Kinds[kind], VillageArt.Jizo(), c, root, 0.6f);
                    foreach (float x in new[] { -1.4f, 1.4f })
                    {
                        var lamp = Thing("Lanterne de pierre", VillageArt.StoneLantern(), c + new Vector2(x, -0.2f), root, 0.6f);
                        if (lamp != null) Farming.NightLight.Create(lamp.transform, new Vector3(0f, 0.9f, 0f), warm, 2.6f, 0.9f);
                    }
                    break;
                case 2: // un banc pour regarder le paysage
                    main = Thing(Kinds[kind], VillageArt.TeaBench(), c, root, 2.2f);
                    break;
                case 3: // un cercle de champignons : la nuit, il brille
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Thing("Champignon des fées", BiomeArt.SmallMushrooms(i % 3), c + new Vector2(Mathf.Cos(a) * 1.8f, Mathf.Sin(a) * 1.3f), root);
                    }
                    main = new GameObject(Kinds[kind]);
                    main.transform.SetParent(root, false);
                    main.transform.position = c;
                    Farming.NightLight.Create(main.transform, Vector3.zero, new Color(0.75f, 0.55f, 1f), 3.4f, 1f);
                    break;
                case 4: // un vieux puits, où l'on jette une pièce
                    main = Thing(Kinds[kind], GameArt.Building(BuildingId.Puits), c, root, 1.6f);
                    break;
                case 5: // une statue oubliée, couverte de mousse
                    string[] statues = { "StatueGrenouille", "StatueBouddha", "StatueGardien" };
                    main = Thing(Kinds[kind], PackArt.Load("Decor/" + statues[key % 3]), c, root, 1f);
                    break;
                default: // une charrette renversée
                    main = Thing(Kinds[kind], PackArt.Load("Decor/Charrette"), c, root, 1.8f);
                    Thing("Tonneau", PackArt.Load("Decor/Tonneau"), c + new Vector2(1.8f, -0.5f), root, 0.7f);
                    Thing("Bois empilé", VillageArt.WoodPile(), c + new Vector2(-1.9f, -0.4f), root, 1.4f);
                    break;
            }
            if (main == null) return;
            P.Prop(main, p => Hint(kind, key), p => { Use(kind, key, look, p); return true; }, kind == 3 ? 1.4f : 0f);
        }

        // ------------------------------------------------------------------ Une fois par jour

        static bool Done(int key) { NewDay(); return S.curioDone.Contains(key); }

        static void NewDay()
        {
            if (S.curioDay == Life.LifeManager.Day) return;
            S.curioDay = Life.LifeManager.Day;
            S.curioDone.Clear();
        }

        static string Hint(int kind, int key)
        {
            if (Done(key)) return kind == 2 ? "S'asseoir un moment" : $"Regarder : {Kinds[kind]}";
            switch (kind)
            {
                case 0: return "Fouiller le campement abandonné";
                case 1: return "Prier au petit sanctuaire";
                case 2: return "S'asseoir et regarder le paysage";
                case 3: return "Entrer dans le cercle de fées";
                case 4: return "Jeter une pièce dans le puits (5 pièces)";
                case 5: return "Nettoyer la statue oubliée";
                default: return "Fouiller la charrette renversée";
            }
        }

        static readonly (ItemId item, int n)[] CampLoot = { (ItemId.Onigiri, 2), (ItemId.Talisman, 2), (ItemId.Papier, 3), (ItemId.Dango, 2), (ItemId.Encens, 1), (ItemId.Fumigene, 1) };
        static readonly (ItemId item, int n)[] FairyGifts = { (ItemId.GraineLune, 3), (ItemId.FleurDeLune, 1), (ItemId.Cristal, 1), (ItemId.ElixirLune, 1) };
        static readonly string[] StatueWords =
        {
            "Sous la mousse, des mots : « J'ai gardé ce chemin. Garde-le à ton tour. »",
            "La statue sourit un peu plus qu'avant. C'est sûrement la lumière.",
            "Gravé dans la pierre : « Ici, un voyageur s'est reposé et a trouvé la route belle. »",
        };

        static void Use(int kind, int key, Paysage look, Player.PlayerInteractor p)
        {
            if (kind == 2) // le banc : toujours, on peut s'asseoir
            {
                var hp = p.GetComponent<PlayerHealth>();
                bool rest = !Done(key);
                if (rest) { S.curioDone.Add(key); hp?.Heal(4); }
                P.Say(Kinds[kind], (rest ? "Tu reprends ton souffle (+1 cœur). " : "") + View(look), 5f);
                return;
            }
            if (Done(key)) { P.Toast(kind == 3 ? "Le cercle se repose. Reviens demain." : "Il n'y a plus rien ici aujourd'hui. Reviens demain.", 3f); return; }
            int seed = Mathf.Abs(P.Hash($"curio_{key}_{Life.LifeManager.Day}"));
            switch (kind)
            {
                case 0:
                {
                    var (item, n) = CampLoot[seed % CampLoot.Length];
                    int coins = 15 + seed / 7 % 20;
                    P.Give(item, n);
                    P.Inv.AddCoins(coins);
                    P.Toast($"Quelqu'un a oublié ses affaires : +{n} {ItemDatabase.Name(item)}, +{coins} pièces", 4f);
                    break;
                }
                case 1:
                {
                    var hp = p.GetComponent<PlayerHealth>();
                    if (hp != null) { hp.Heal(hp.MaxQuarters); hp.Protect(60f); }
                    P.Say(Kinds[kind], "Tu joins les mains. Le jizo a l'air content. Tous tes cœurs reviennent, et tu te sens protégé pendant une minute.", 5f);
                    break;
                }
                case 3:
                {
                    if (Life.LifeManager.Hour >= 6f && Life.LifeManager.Hour < 19f) { P.Toast("Rien ne se passe… Les fées ne dansent que la nuit.", 3f); return; }
                    var (item, n) = FairyGifts[seed % FairyGifts.Length];
                    P.Give(item, n);
                    Sparkles.Burst(p.transform.position, new[] { new Color(0.8f, 0.6f, 1f), Color.white }, 18, 2f, 1f, -1f, 0.1f);
                    P.Toast($"Des rires tout petits, des lumières qui tournent… +{n} {ItemDatabase.Name(item)}", 4f);
                    break;
                }
                case 4:
                {
                    if (!P.Inv.SpendCoins(5)) { P.Toast("Il faut 5 pièces.", 2.5f); return; }
                    AudioManager.Play(Sfx.Water);
                    if (seed % 4 == 0) { P.Inv.AddCoins(40); P.Toast("Plouf… puis un éclat doré remonte ! +40 pièces", 4f); }
                    else if (seed % 4 == 1) { var hp = p.GetComponent<PlayerHealth>(); hp?.Heal(8); P.Toast("Plouf. Tu fais un vœu, et tu te sens mieux (+2 cœurs).", 4f); }
                    else P.Toast("Plouf. On entend l'eau, tout au fond. Ton vœu est parti.", 3.5f);
                    break;
                }
                case 5:
                    Skills.AddXp(15);
                    P.Say(Kinds[kind], StatueWords[seed % StatueWords.Length] + "  (+15 expérience)", 5f);
                    break;
                default:
                {
                    int wood = 4 + seed % 5, planks = 1 + seed / 5 % 3;
                    P.Give(ItemId.Bois, wood);
                    P.Give(ItemId.Planche, planks);
                    P.Toast($"Dans la charrette : +{wood} bois, +{planks} planches", 3.5f);
                    break;
                }
            }
            S.curioDone.Add(key);
            AudioManager.Play(Sfx.Pickup);
        }

        static string View(Paysage l)
        {
            switch (l)
            {
                case Paysage.Cote: return "Les vagues vont et viennent. Une mouette se pose, te regarde, et repart.";
                case Paysage.Neiges: case Paysage.Glacier: return "Tout est blanc et silencieux. Ton souffle fait de petits nuages.";
                case Paysage.Desert: case Paysage.Canyon: return "Le sable brille jusqu'à l'horizon. Au loin, l'air tremble.";
                case Paysage.Cerisiers: return "Des pétales roses tombent sur le banc. Tu restes un peu.";
                case Paysage.Erables: return "Les feuilles rouges tournent dans le vent. C'est toujours l'automne ici.";
                case Paysage.Jungle: case Paysage.Mangrove: return "Des oiseaux crient, des feuilles bougent. La jungle respire.";
                case Paysage.Montagnes: return "D'ici, on voit loin : des forêts, des rivières, et peut-être ton village.";
                default: return "Le vent passe dans l'herbe. Le monde est grand, et il est beau.";
            }
        }
    }
}
