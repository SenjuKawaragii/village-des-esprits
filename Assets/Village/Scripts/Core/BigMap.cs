using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>Un grand lieu des nouvelles terres, tout autour de l'ancien village.</summary>
    public class Land
    {
        public string name, text;
        public Vector2 center;
        public float radius;   // la place gardée libre, et la distance de découverte
        public Vector2 arrive; // où mène la flèche, depuis le centre (qui peut être dans l'eau ou sous un arbre)
        public ItemId gift;
        public int count;
    }

    /// <summary>Un bâtiment des nouvelles terres, et qui y habite (voir Realms/SideQuests ; null = personne).</summary>
    public class LandHouse
    {
        public BuildingId id;
        public Vector2 at;     // le milieu du bas
        public int style;
        public bool smoke = true;
        public string look;    // un autre dessin que celui du bâtiment : refuge, tente, epave, forge, lanterne (Decor/GreatLantern)
        public string who, name, text;
        public int litFrom;    // lanterne : allumée à partir de cette quête de l'histoire ; et « lit », ce qu'on lit alors
        public string lit;
    }

    /// <summary>
    /// Agrandit le village au lancement : la scène fait 80 × 80 cases, ses terres 120 × 120, et la carte entière 680 × 680.
    /// Au-delà des terres, ce sont les huit biomes (Decor/BiomeMap et Decor/Biomes).
    /// Rien ne bouge dans l'ancienne partie (les sauvegardes restent bonnes) : on recule les bords, on prolonge l'herbe,
    /// et on plante des arbres, des rochers et des buissons, toujours aux mêmes places (important pour la coop).
    /// Le décor des lieux est dans Decor/Lands.
    /// </summary>
    public static class BigMap
    {
        public const float Half = 340f;
        /// <summary>Les terres du village s'arrêtent là ; ensuite, les biomes.</summary>
        const float Ring = 60f;
        /// <summary>À partir de ce numéro, les lieux de « Lands » sont dans les biomes (un par biome, dans le même ordre).</summary>
        public const int FirstFar = 8;

        public static readonly RectInt Lake = new RectInt(38, 40, 16, 9);

        public static readonly Land[] Lands =
        {
            new Land { name = "Grand lac", center = new Vector2(46f, 44f), radius = 11f, arrive = new Vector2(1.5f, -7.5f), gift = ItemId.Poisson, count = 3, text = "L'eau s'étend si loin qu'on dirait le ciel posé par terre. Ici, on peut pêcher tranquille." },
            new Land { name = "Bambouseraie", center = new Vector2(-46f, 45f), radius = 10f, gift = ItemId.Bois, count = 20, text = "Les bambous craquent doucement. Au milieu, une petite clairière garde le silence." },
            new Land { name = "Verger des cerisiers", center = new Vector2(46f, -45f), radius = 11f, arrive = new Vector2(0f, -2.6f), gift = ItemId.GraineLune, count = 3, text = "Quelqu'un a planté ces arbres en rangs, il y a longtemps. Ils fleurissent encore, sans personne pour les voir." },
            new Land { name = "Cercle des gardiens", center = new Vector2(-46f, -47f), radius = 9f, arrive = new Vector2(0f, -2f), gift = ItemId.Cristal, count = 2, text = "Des statues forment un cercle. Elles regardent toutes au centre, comme si elles attendaient quelqu'un." },
            new Land { name = "Source chaude cachée", center = new Vector2(-51f, -10f), radius = 8f, arrive = new Vector2(0f, -3.2f), gift = ItemId.FleurDeLune, count = 1, text = "De la vapeur monte entre les arbres. L'eau est parfaite : un bain ici soigne tout." },
            new Land { name = "Grand champ de fleurs", center = new Vector2(-8f, 51f), radius = 10f, arrive = new Vector2(0f, -2.5f), gift = ItemId.GraineRadis, count = 8, text = "Des fleurs à perte de vue. Le vent y fait des vagues." },
            new Land { name = "Camp des voyageurs", center = new Vector2(8f, -50f), radius = 8f, arrive = new Vector2(0f, 0.8f), gift = ItemId.Onigiri, count = 4, text = "Un banc, des caisses, un chariot. Les voyageurs s'arrêtent ici avant d'entrer au village." },
            new Land { name = "Clairière des torii", center = new Vector2(51f, -2f), radius = 9f, arrive = new Vector2(0f, -1.4f), gift = ItemId.Pierre, count = 20, text = "Des portes rouges se suivent, l'une derrière l'autre. Elles ne mènent nulle part… enfin, on ne voit pas où." },
            // Un grand lieu par biome (toujours à la fin : la sauvegarde garde les numéros)
            new Land { name = "Port des mouettes", center = Decor.BiomeMap.Centers[0], radius = 11f, gift = ItemId.Perle, count = 2, text = "Une épave dort sur le sable, et quelqu'un en a fait sa maison. Les mouettes donnent leur avis sur tout." },
            new Land { name = "Sanctuaire des érables", center = Decor.BiomeMap.Centers[1], radius = 11f, gift = ItemId.Papier, count = 6, text = "Ici, c'est toujours l'automne. Les feuilles tombent, et il en reste toujours autant." },
            new Land { name = "Refuge des neiges", center = Decor.BiomeMap.Centers[2], radius = 11f, gift = ItemId.Fourrure, count = 2, text = "Deux chalets se tiennent chaud. Une bouilloire siffle quelque part." },
            new Land { name = "Hameau des champignons", center = Decor.BiomeMap.Centers[3], radius = 11f, gift = ItemId.GraineLune, count = 5, text = "Les champignons sont plus grands que les maisons. La nuit, ils s'allument." },
            new Land { name = "Cabanes du marais", center = Decor.BiomeMap.Centers[4], radius = 11f, gift = ItemId.Minerai, count = 4, text = "Ça glougloute, ça clapote, ça coasse. Quelqu'un vit ici, et il a l'air ravi." },
            new Land { name = "Temple de la jungle", center = Decor.BiomeMap.Centers[5], radius = 11f, gift = ItemId.FleurDeLune, count = 2, text = "Un temple oublié, presque avalé par les feuilles. Une exploratrice y a planté sa tente." },
            new Land { name = "Oasis", center = Decor.BiomeMap.Centers[6], radius = 11f, gift = ItemId.MineraiOr, count = 2, text = "De l'eau ! De la vraie ! Trois tentes, un peu d'ombre, et le silence du désert." },
            new Land { name = "Camp des cendres", center = Decor.BiomeMap.Centers[7], radius = 11f, gift = ItemId.Charbon, count = 8, text = "Une vieille forge gronde encore, toute seule, au milieu de la cendre chaude." },
        };

        public static readonly LandHouse[] Houses =
        {
            new LandHouse { id = BuildingId.MaisonBois, at = new Vector2(40f, 33f), who = "daichi", name = "Cabane du pêcheur" },
            new LandHouse { id = BuildingId.Auberge, at = new Vector2(52f, 33f), who = "shizu", name = "Auberge du lac" },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(-41f, 34f), who = "takeo", name = "Atelier du bambou" },
            new LandHouse { id = BuildingId.MaisonOrange, at = new Vector2(43f, -36f), who = "haruko", name = "Maison du verger" },
            new LandHouse { id = BuildingId.Etal, at = new Vector2(48f, -36f), who = "haruko", name = "Étal du verger", smoke = false },
            new LandHouse { id = BuildingId.Pagode, at = new Vector2(-46f, -38.6f), name = "Pagode des gardiens", smoke = false, text = "La porte est fermée depuis cent ans. Quelqu'un balaie quand même les marches." },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(-54.5f, -41f), who = "seiran", name = "Ermitage" },
            new LandHouse { id = BuildingId.GrandeMaison, at = new Vector2(-51f, -18.4f), who = "kinu", name = "Maison des bains" },
            new LandHouse { id = BuildingId.MaisonRouge, at = new Vector2(-16f, 42.4f), who = "hanae", name = "Maison des fleurs" },
            new LandHouse { id = BuildingId.Etal, at = new Vector2(-1f, 42.4f), who = "hanae", name = "Étal de fleurs", smoke = false },
            new LandHouse { id = BuildingId.Echoppe, at = new Vector2(1f, -46f), who = "ran", name = "Cuisine du camp" },
            new LandHouse { id = BuildingId.GrandeMaison, at = new Vector2(15.5f, -46f), who = "bunta", name = "Comptoir du camp" },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(45f, 1f), who = "itsuki", name = "Maison du gardien des portes" },
            new LandHouse { id = BuildingId.Pagode, at = new Vector2(51f, 7f), name = "Pagode rouge", smoke = false, text = "Tout en haut, une cloche. Elle ne sonne que quand personne n'écoute." },
            // Les biomes
            new LandHouse { id = BuildingId.MaisonBois, look = "epave", at = new Vector2(112f, 8f), who = "minato", name = "L'épave habitée", smoke = false },
            new LandHouse { id = BuildingId.Etal, at = new Vector2(100f, 9f), who = "minato", name = "Étal de la plage", smoke = false },
            new LandHouse { id = BuildingId.Pagode, at = new Vector2(94f, 105f), name = "Pagode des érables", smoke = false, text = "Une feuille rouge est coincée dans la porte. Elle y est depuis toujours." },
            new LandHouse { id = BuildingId.MaisonRouge, at = new Vector2(106f, 104f), who = "kaede", name = "Maison de Kaede" },
            new LandHouse { id = BuildingId.MaisonBois, look = "refuge", at = new Vector2(-6f, 114f), who = "yukio", name = "Chalet de Yukio" },
            new LandHouse { id = BuildingId.MaisonBois, look = "refuge", at = new Vector2(6f, 115f), name = "Chalet des voyageurs", text = "Des lits, une cheminée, et un mot : « Laissez les chaussettes dehors. »" },
            new LandHouse { id = BuildingId.MaisonOrange, at = new Vector2(-106f, 104f), who = "kinoko", name = "Maison de Kinoko" },
            new LandHouse { id = BuildingId.Etal, at = new Vector2(-94f, 105f), who = "kinoko", name = "Étal à champignons", smoke = false },
            new LandHouse { id = BuildingId.MaisonBois, at = new Vector2(-116f, 9f), who = "numa", name = "Cabane de Numa" },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(-104f, 10f), name = "Maison aux grenouilles", text = "Coâ. … Coâ ? … COÂ. La réunion a l'air importante." },
            new LandHouse { id = BuildingId.Pagode, at = new Vector2(-106f, -95f), name = "Temple oublié", smoke = false, text = "Les lianes ont fermé la porte à clé. Elles ne savent plus où elles ont mis la clé." },
            new LandHouse { id = BuildingId.MaisonBois, look = "tente", at = new Vector2(-94f, -96f), who = "rei", name = "Tente de Rei", smoke = false },
            new LandHouse { id = BuildingId.MaisonBois, look = "tente", at = new Vector2(-2f, -108f), who = "sunao", name = "Grande tente", smoke = false },
            new LandHouse { id = BuildingId.Etal, at = new Vector2(11f, -107f), who = "sunao", name = "Étal de l'oasis", smoke = false },
            new LandHouse { id = BuildingId.MaisonBois, look = "forge", at = new Vector2(106f, -95f), who = "enji", name = "Vieille forge", smoke = false },
            new LandHouse { id = BuildingId.MaisonBois, look = "tente", at = new Vector2(93f, -96f), name = "Tente noircie", smoke = false, text = "Elle a brûlé trois fois. Elle a gagné les trois fois." },
            // Les villages de la grande histoire (Story/SagaVillages) : Kazeno, dans la prairie du sud
            new LandHouse { id = BuildingId.Moulin, at = new Vector2(-18f, -166f), who = "goemon", name = "Moulin de Goemon", smoke = false },
            new LandHouse { id = BuildingId.MaisonBois, at = new Vector2(-9f, -170f), who = "fuku", name = "Maison de Fuku" },
            new LandHouse { id = BuildingId.MaisonRouge, at = new Vector2(-2f, -164f), who = "haru", name = "Maison de Haru" },
            new LandHouse { id = BuildingId.MaisonOrange, at = new Vector2(-16f, -176f), who = "sui", name = "Maison de Sui" },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(11f, -170f), who = "yasuke", name = "Bergerie de Yasuke" },
            new LandHouse { id = BuildingId.Moulin, at = new Vector2(-24f, -182f), name = "Vieux moulin", smoke = false, text = "Ses ailes ne tournent plus. Le vent passe à côté, comme s'il ne le reconnaissait pas." },
            new LandHouse { id = BuildingId.LanternePierre, look = "lanterne", at = new Vector2(-2f, -184f), name = "Grande lanterne de Kazeno", smoke = false, litFrom = Story.StoryVillages.LitKazeno,
                text = "Éteinte. Sur la pierre, un nom a été gratté jusqu'à disparaître.", lit = "Elle brille. Sur la pierre, en lettres neuves : « Haru, gardienne du vent ». Le vent tourne autour, content." },
            // Takemura, dans les bambous de l'ouest
            new LandHouse { id = BuildingId.GrandeMaison, at = new Vector2(-240f, 36f), who = "seijun", name = "École de calligraphie" },
            new LandHouse { id = BuildingId.MaisonPierre, at = new Vector2(-246f, 30f), who = "kaya", name = "Maison de Kaya" },
            new LandHouse { id = BuildingId.MaisonBois, at = new Vector2(-236f, 28f), who = "tsuru", name = "Maison de Tsuru" },
            new LandHouse { id = BuildingId.MaisonOrange, at = new Vector2(-244f, 42f), who = "bunzo", name = "Papeterie de Bunzō" },
            new LandHouse { id = BuildingId.Pagode, at = new Vector2(-222f, 34f), name = "Temple des mots", smoke = false, text = "Sur les murs, des milliers de mots peints. La moitié sont devenus des taches d'encre qui tremblent." },
            new LandHouse { id = BuildingId.LanternePierre, look = "lanterne", at = new Vector2(-232f, 24f), name = "Grande lanterne de Takemura", smoke = false, litFrom = Story.StoryVillages.LitTakemura,
                text = "Éteinte. Quelqu'un a écrit un nom dessus à l'encre. L'encre a coulé.", lit = "Elle brille. Le nom est peint, d'une main sûre : « Seijun, gardien des mots »." },
            // Sakurazaka, sous les cerisiers du nord-est
            new LandHouse { id = BuildingId.GrandeMaison, at = new Vector2(148f, 138f), who = "ennosuke", name = "Théâtre des pétales" },
            new LandHouse { id = BuildingId.MaisonRouge, at = new Vector2(156f, 144f), who = "sakuya", name = "Maison de Sakuya" },
            new LandHouse { id = BuildingId.Echoppe, at = new Vector2(146f, 132f), who = "mochi", name = "Échoppe à mochi" },
            new LandHouse { id = BuildingId.Auberge, at = new Vector2(148f, 126f), name = "Auberge de la veille", text = "Les chambres sont prêtes depuis mille ans. Les draps sentent encore la fleur de cerisier." },
            new LandHouse { id = BuildingId.MaisonOrange, at = new Vector2(160f, 140f), who = "koume", name = "Maison de Koume" },
            new LandHouse { id = BuildingId.LanternePierre, look = "lanterne", at = new Vector2(160f, 148f), name = "Grande lanterne de Sakurazaka", smoke = false, litFrom = Story.StoryVillages.LitSakurazaka,
                text = "Éteinte. Des pétales sont collés sur le nom, comme pour le cacher.", lit = "Elle brille. Sous les pétales : « Sakuya, gardienne des fêtes »." },
        };

        /// <summary>Appelé par VillageGame, avant que les autres scripts ne démarrent.</summary>
        public static void Grow(VillageGame game)
        {
            float old = game.mapHalfSize;
            if (old >= Half) return;
            game.mapHalfSize = Half;

            // Les murs invisibles reculent
            Wall("Mur Nord", new Vector2(0f, Half + 0.5f), new Vector2(Half * 2f + 2f, 1f));
            Wall("Mur Sud", new Vector2(0f, -Half - 0.5f), new Vector2(Half * 2f + 2f, 1f));
            Wall("Mur Est", new Vector2(Half + 0.5f, 0f), new Vector2(1f, Half * 2f + 2f));
            Wall("Mur Ouest", new Vector2(-Half - 0.5f, 0f), new Vector2(1f, Half * 2f + 2f));
            var cam = Object.FindAnyObjectByType<CameraFollow2D>();
            if (cam != null) cam.bounds = new Rect(-Half, -Half, Half * 2f, Half * 2f);

            // L'herbe : la même grande image, répétée tout autour (la caméra ne montre jamais ce qui dépasse)
            var ground = GameObject.Find("Sol (herbe)");
            if (ground != null)
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        if (x == 0 && y == 0) continue;
                        Copy(ground, new Vector3(x * old * 2f, y * old * 2f, 0f));
                    }

            // Ce qui pousse : des copies de ce qui est déjà dans la scène
            var trees = new List<GameObject>(); var rocks = new List<GameObject>(); var bigs = new List<GameObject>(); var bushes = new List<GameObject>();
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                string n = sr.gameObject.name;
                var list = n == "Grand arbre" ? bigs : n == "Buisson" ? bushes : sr.TryGetComponent<Harvestable>(out var h) ? h.drop == ItemId.Bois ? trees : rocks : null;
                list?.Add(sr.gameObject);
            }
            var rnd = new System.Random(2026);
            var used = new List<Vector2> { new Vector2(-37f, 6f), new Vector2(-39f, 6f) }; // l'entrée de la forêt profonde reste dégagée
            foreach (var t in bigs) used.Add(t.transform.position);
            Scatter(bigs, 34, 5f, rnd, used, old);
            Scatter(trees, 220, 1.9f, rnd, used, old);
            Scatter(rocks, 95, 2.1f, rnd, used, old);
            Scatter(bushes, 150, 1f, rnd, used, old);
        }

        static void Wall(string name, Vector2 pos, Vector2 size)
        {
            var go = GameObject.Find(name);
            if (go == null) { go = new GameObject(name); go.AddComponent<BoxCollider2D>(); }
            go.transform.position = pos;
            if (go.TryGetComponent<BoxCollider2D>(out var box)) box.size = size;
        }

        static void Copy(GameObject model, Vector3 pos)
        {
            var go = Object.Instantiate(model, pos, Quaternion.identity, model.transform.parent);
            go.name = model.name; // les saisons retrouvent le décor par son nom
        }

        static void Scatter(List<GameObject> models, int count, float spacing, System.Random rnd, List<Vector2> used, float old)
        {
            if (models.Count == 0) return;
            models.Sort((a, b) =>
            {
                Vector3 p = a.transform.position, q = b.transform.position;
                return p.x != q.x ? p.x.CompareTo(q.x) : p.y.CompareTo(q.y);
            });
            for (int made = 0, tries = 0; made < count && tries < count * 60; tries++)
            {
                var p = new Vector2(Mathf.Round(((float)rnd.NextDouble() * 2f - 1f) * (Ring - 2f)), Mathf.Round(((float)rnd.NextDouble() * 2f - 1f) * (Ring - 2f)));
                int pick = rnd.Next(models.Count);
                if (Mathf.Abs(p.x) < old && Mathf.Abs(p.y) < old) continue; // l'ancien village ne change pas
                if (!Free(p, spacing, used)) continue;
                used.Add(p);
                Copy(models[pick], p);
                made++;
            }
        }

        static bool Free(Vector2 p, float spacing, List<Vector2> used)
        {
            foreach (var l in Lands) if (Vector2.Distance(p, l.center) < l.radius) return false;
            foreach (var h in Houses) if (Vector2.Distance(p, h.at) < 4.2f) return false; // devant et derrière les maisons
            if (p.x > 36f && p.x < 55f && p.y > 28.5f && p.y < 34f) return false; // la rive sud du lac
            foreach (var u in used) if (Vector2.Distance(p, u) < spacing) return false;
            return true;
        }
    }
}
