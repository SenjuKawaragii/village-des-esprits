using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Plus;
using Village.Realms;
using Village.Story;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// Les quartiers abandonnés du village de départ : autour des ruines du centre, ce qui reste des rues d'avant la tempête.
    /// - À l'ouest, la rue des artisans : six maisons vides et abîmées, un puits sec, un potager envahi d'herbes.
    /// - Au sud, passé la grande porte, l'ancien marché : des étals renversés, une échoppe fermée, des bannières déchirées.
    /// - Au nord-est, les anciennes rizières : des champs en friche, deux fermes vides, un moulin qui ne tourne plus.
    /// Personne n'y vit : pas de lumière, pas de fumée. On peut regarder chaque maison (un petit souvenir de ceux qui y vivaient).
    /// Tout s'efface tout seul là où le joueur construit (comme le décor de VillageDecor). Rien n'est sauvegardé.
    /// </summary>
    public class VillageQuarters : MonoBehaviour
    {
        class Piece { public GameObject go; public RectInt cells; }

        /// <summary>Les ruelles des quartiers (en cases), dans le prolongement des chemins du village.</summary>
        public static readonly RectInt[] Lanes =
        {
            new RectInt(-37, -3, 26, 2),  // la rue des artisans, à l'ouest
            new RectInt(-1, -28, 2, 14),  // la rue du marché, au sud de la porte
            new RectInt(13, 11, 21, 2),   // le chemin des rizières, au nord-est
        };

        static readonly Color Faded = new Color(0.72f, 0.74f, 0.66f), FallowTint = new Color(0.55f, 0.62f, 0.42f);

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<(Vector2 at, float radius)> clear = new List<(Vector2, float)>();
        Transform root;
        float next;
        int ruinSeed = 40;

        // ------------------------------------------------------------------ Ceux qui vivaient là (on ne les voit pas : on lit ce qu'ils ont laissé)

        static readonly (string name, string text)[] Homes =
        {
            ("la potière", "Sur l'étagère, des bols cassés. Un seul est intact, avec un petit renard peint au fond."),
            ("le charpentier", "Des outils rouillés pendent encore au mur. Un rabot attend une planche qui ne viendra pas."),
            ("la doyenne", "Une tasse de thé froide sur la table basse, comme si quelqu'un allait revenir la finir."),
            ("une famille", "Des traits au crayon sur le montant de la porte : la taille d'un enfant, année après année. Puis plus rien."),
            ("la teinturière", "Des tissus indigo, délavés par la pluie, flottent encore à la fenêtre."),
            ("le tonnelier", "Des cercles de fer, des douelles, un tonneau à moitié monté. Le travail s'est arrêté net."),
            ("le marchand de fruits", "Une odeur de pêche, très faible, flotte encore. Ou alors c'est l'imagination."),
            ("le vendeur de graines", "Des sachets de graines vides, soigneusement rangés par couleur."),
            ("le cuisinier", "Le comptoir est couvert de poussière. Une marmite renversée, un tablier accroché à un clou."),
            ("la marchande de tissus", "Des rouleaux de soie, rongés par les souris. Un seul, tout au fond, brille encore."),
            ("la fermière", "Un chapeau de paille sur le banc. Dehors, les rizières sont redevenues une prairie."),
            ("le fermier", "Un calendrier des semis, arrêté au mois de la tempête."),
        };

        // ------------------------------------------------------------------ Construire les quartiers

        void Start()
        {
            root = new GameObject("Quartiers abandonnés").transform;
            root.SetParent(transform, false);
            foreach (var lane in Lanes) Lane(lane);
            Artisans();
            Market();
            Paddies();
            ClearAll();
        }

        /// <summary>Retire d'un coup les arbres, rochers et buissons qui poussaient là où sont les quartiers.</summary>
        void ClearAll()
        {
            bool Hit(Vector2 p) { foreach (var (at, radius) in clear) if ((p - at).sqrMagnitude < radius * radius) return true; return false; }
            foreach (var h in Harvestable.All.ToArray())
                if (h != null && Hit(h.transform.position)) Destroy(h.gameObject);
            foreach (var sr in FindObjectsByType<SpriteRenderer>())
                if (sr != null && (sr.name == "Buisson" || sr.name == "Grand arbre") && Hit(sr.transform.position)) sr.gameObject.SetActive(false);
        }

        /// <summary>La rue des artisans : à l'ouest, dans le prolongement du chemin est-ouest.</summary>
        void Artisans()
        {
            House(BuildingId.MaisonBois, -19f, 0f, 0);
            House(BuildingId.MaisonRouge, -25.5f, 0f, 1);
            House(BuildingId.GrandeMaison, -32.5f, 0f, 2);
            House(BuildingId.Maison, -20f, -8.6f, 3);
            House(BuildingId.MaisonPierre, -26.5f, -8.6f, 4);
            House(BuildingId.MaisonOrange, -33f, -8.6f, 5);

            Look("Vieux puits", Broken(GameArt.Building(BuildingId.Puits)), -22.3f, 0.3f, 1, 1, 0.8f, "Le puits est sec. Tout au fond, quelque chose brille : une pièce, jetée pour un vœu.");
            Look("Moulin", Broken(GameArt.Building(BuildingId.Moulin)), -38.8f, 0.8f, 2, 2, 1.6f, "Les ailes du moulin sont cassées. Le vent passe à travers en sifflant.");
            Thing("Tonneau", Broken(GameArt.Building(BuildingId.Tonneau)), -17.2f, -5.6f, 1, 1, 0.6f);
            Thing("Caisses", Broken(VillageArt.Crates()), -23.3f, -8.4f, 2, 1, 1.4f);
            Thing("Charrette", Broken(GameArt.Building(BuildingId.Charrette)), -36.2f, -9.4f, 2, 1, 1.4f);
            foreach (var (x, y, v) in new[] { (-16.4f, -1.2f, 0), (-28.6f, -4.4f, 1), (-34.2f, -0.6f, 2), (-23f, -2.6f, 3) }) Debris(x, y, v);
            foreach (float x in new[] { -15.6f, -29.2f }) Thing("Lanterne éteinte", VillageArt.StoneLantern(), x, -0.4f, 1, 1, 0.6f);
            Toppled(-22.4f, -0.6f);

            // le potager envahi derrière les maisons
            for (int x = 0; x < 5; x++) for (int y = 0; y < 2; y++) Fallow(-27.5f + x, 5f + y);
            Thing("Épouvantail", Broken(GameArt.Building(BuildingId.Epouvantail)), -21.4f, 5.4f, 1, 1, 0.4f);
            Weeds(new Vector2(-27f, 2f), 11f, 6f, 26, 1);
        }

        /// <summary>L'ancien marché, juste au sud de la grande porte.</summary>
        void Market()
        {
            Look("Étal renversé", Broken(GameArt.Building(BuildingId.Etal)), -3.6f, -18.8f, 3, 1, 0f, "Des cageots de fruits vides. On lit encore « pêches » sur une planche.", 2.6f);
            Look("Étal renversé", Broken(GameArt.Building(BuildingId.Etal)), 3.6f, -18.8f, 3, 1, 0f, "Des sachets de graines déchirés. Quelques graines ont germé entre les planches.", 2.6f);
            Look("Étal renversé", Broken(GameArt.Building(BuildingId.Etal)), -3.6f, -23f, 3, 1, 0f, "Un rouleau de tissu, trempé et oublié. Il était bleu, il y a longtemps.", 2.6f);
            Look("Étal renversé", Broken(GameArt.Building(BuildingId.Etal)), 3.6f, -23f, 3, 1, 0f, "Une balance rouillée, une enseigne en forme de poisson qui pend d'un seul clou.", 2.6f);
            House(BuildingId.Echoppe, -8f, -26.6f, 8);

            foreach (float x in new[] { -1.8f, 1.8f }) Thing("Bannière déchirée", Broken(GameArt.Building(BuildingId.Banniere)), x, -27.6f, 1, 1, 0.3f);
            Toppled(-1.9f, -21f);
            Toppled(1.9f, -25.2f);
            Thing("Tonneau", Broken(GameArt.Building(BuildingId.Tonneau)), -6.6f, -19.4f, 1, 1, 0.6f);
            Thing("Caisses", Broken(VillageArt.Crates()), 6.8f, -17.6f, 2, 1, 1.4f);
            Thing("Charrette", Broken(PackArt.Load("Decor/CharretteFleurs")), 7.6f, -25.4f, 2, 1, 1.2f);
            foreach (var (x, y, v) in new[] { (2.4f, -16.4f, 1), (-6.2f, -22.6f, 2), (6f, -21.4f, 0) }) Debris(x, y, v);
            Weeds(new Vector2(0f, -22f), 8f, 6f, 18, 2);
        }

        /// <summary>Les anciennes rizières du nord-est : des champs en friche.</summary>
        void Paddies()
        {
            for (int x = 0; x < 8; x++) for (int y = 0; y < 4; y++) Fallow(14.5f + x, 14.5f + y);
            for (int x = 0; x < 6; x++) for (int y = 0; y < 4; y++) Fallow(25.5f + x, 14.5f + y);
            House(BuildingId.MaisonBois, 19f, 19.6f, 10);
            House(BuildingId.MaisonPierre, 29f, 19.6f, 11);
            Thing("Épouvantail", Broken(GameArt.Building(BuildingId.Epouvantail)), 23.4f, 16.6f, 1, 1, 0.4f);
            Look("Moulin", Broken(GameArt.Building(BuildingId.Moulin)), 34.6f, 15.2f, 2, 2, 1.6f, "Le moulin de la rizière. Une famille d'hirondelles a fait son nid dans la roue.");
            Debris(23.8f, 20.2f, 3);
            Weeds(new Vector2(23f, 16.5f), 11f, 3.5f, 34, 3);
            foreach (var (x, y, v) in new[] { (13.6f, 14.2f, 0), (22.6f, 14f, 1), (32.4f, 17.8f, 2), (24.2f, 18.4f, 3) }) Thing("Roseaux", VillageArt.Reeds(v), x, y, 1, 1, 0f);
            Animal("ChatRoux", new Vector2(21f, 12.2f), "Caresser le chat errant", "Mrrr… (il vit ici tout seul, on dirait)");
        }

        // ------------------------------------------------------------------ Les morceaux

        /// <summary>Une chose posée : elle s'efface si le joueur construit dessus.</summary>
        GameObject Thing(string name, Sprite sprite, float x, float y, int w, int h, float solid, int order = 0)
        {
            if (sprite == null) return null;
            var at = new Vector2(x, y);
            clear.Add((at + new Vector2(0f, h * 0.4f), Mathf.Max(1.2f, w * 0.8f)));
            var go = P.Game.CreateSprite(name, sprite, at, root, order).gameObject;
            if (solid > 0f) P.Solid(go, solid, 0.4f);
            pieces.Add(new Piece { go = go, cells = new RectInt(Mathf.FloorToInt(x - w / 2f + 0.01f), Mathf.FloorToInt(y), w, h) });
            return go;
        }

        /// <summary>La version abîmée d'une image (toit effondré, trous, mousse) ; si elle n'est pas lisible, l'image ternie.</summary>
        Sprite Broken(Sprite whole)
        {
            if (whole == null) return null;
            ruinSeed += 7;
            return StoryWorld.Ruined(whole, "quartier_" + whole.name + "_" + (int)whole.rect.width + "x" + (int)whole.rect.height + "_" + ruinSeed % 3, ruinSeed % 3 * 13 + 5) ?? whole;
        }

        /// <summary>Une chose qu'on peut regarder : un petit texte, rien de plus.</summary>
        void Look(string name, Sprite sprite, float x, float y, int w, int h, float solid, string text, float wide = 0f)
        {
            var go = Thing(name, sprite, x, y, w, h, solid);
            if (go == null) return;
            if (wide > 0f) P.Solid(go, wide, 0.6f);
            Tint(go);
            P.Prop(go, p => $"Regarder : {name.ToLower()}", p => { P.Say(name, text, 5f); return true; });
        }

        static void Tint(GameObject go)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = Faded;
        }

        /// <summary>Une maison vide : abîmée, sans lumière ni fumée. On y lit un souvenir de ceux qui y vivaient.</summary>
        void House(BuildingId id, float x, float y, int who)
        {
            var info = BuildingDatabase.Get(id);
            if (info == null) return;
            var (owner, text) = Homes[who];
            clear.Add((new Vector2(x, y + 1f), 3.2f));
            var go = Thing($"Maison abandonnée ({owner})", Broken(BuildingFactory.SpriteFor(info, 0)), x, y, info.size.x, info.size.y, 0f);
            if (go == null) return;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.flipX = who % 2 == 1;
            sr.color = Faded;
            P.Solid(go, info.size.x - 0.25f, Mathf.Max(0.5f, info.size.y - 0.4f));
            VillageDecor.AddShadow(go.transform, info.size.x, 0.2f);
            P.Prop(go, p => $"Regarder la maison abandonnée ({owner})", p => { P.Say($"Maison de {owner}", "La porte ne tient plus qu'à un gond. " + text, 6f); return true; });
        }

        /// <summary>Un tas de décombres.</summary>
        void Debris(float x, float y, int v) => Thing("Décombres", StoryWorld.DebrisSprite(v, 18 + v * 3), x, y, 1, 1, 0.8f);

        /// <summary>Une lanterne de pierre tombée par terre.</summary>
        void Toppled(float x, float y)
        {
            var go = Thing("Lanterne renversée", VillageArt.StoneLantern(), x, y, 1, 1, 0.5f);
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(0f, 0f, x > 0 ? -82f : 82f);
            Tint(go);
        }

        /// <summary>Une case de champ retournée à la friche (assombrie, de l'herbe dessus).</summary>
        void Fallow(float x, float y)
        {
            var go = Thing("Champ en friche", GameArt.Building(BuildingId.Parcelle), x, y, 1, 1, 0f, -80);
            if (go != null) go.GetComponent<SpriteRenderer>().color = FallowTint;
        }

        /// <summary>Des herbes folles et des fleurs sauvages, partout où personne ne passe plus.</summary>
        void Weeds(Vector2 c, float rx, float ry, int n, int seed)
        {
            var rnd = new System.Random(seed * 97 + 3);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, k = Mathf.Sqrt((float)rnd.NextDouble());
                var at = c + new Vector2(Mathf.Cos(a) * k * rx, Mathf.Sin(a) * k * ry);
                bool reeds = rnd.Next(3) == 0;
                var sprite = reeds ? VillageArt.Reeds(rnd.Next(6)) : VillageArt.Wildflowers(rnd.Next(6));
                var go = P.Game.CreateSprite(reeds ? "Herbes folles" : "Fleurs sauvages", sprite, at, root, 0).gameObject;
                pieces.Add(new Piece { go = go, cells = new RectInt(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), 1, 1) });
            }
        }

        void Animal(string sheet, Vector2 home, string hint, string sound)
        {
            var image = PackArt.Load("Animaux/" + sheet);
            if (image == null) return;
            var go = new GameObject("Animal du quartier");
            go.transform.SetParent(root, false);
            go.transform.position = home;
            var c = go.AddComponent<Critter>();
            c.Setup(image.texture, home, 2.4f, sheet.StartsWith("Poule") ? 0.9f : 1.4f);
            P.Prop(go, p => hint, p => { c.Pet(sound); return true; }, 0.4f);
        }

        // ------------------------------------------------------------------ Les ruelles

        void Lane(RectInt r)
        {
            var sprite = LaneArt(r);
            var sr = P.Game.CreateSprite("Ruelle du quartier", sprite, new Vector3(r.x - 1f, r.y - 1f, 0f), root, -91);
            sr.spriteSortPoint = SpriteSortPoint.Center;
            pieces.Add(new Piece { go = sr.gameObject, cells = new RectInt(0, 999, 0, 0) }); // au sol : ne gêne rien
        }

        static readonly Dictionary<RectInt, Sprite> lanes = new Dictionary<RectInt, Sprite>();

        /// <summary>Une ruelle de terre aux bords irréguliers, quelques cailloux (même teinte que les chemins du village).</summary>
        static Sprite LaneArt(RectInt r)
        {
            if (lanes.TryGetValue(r, out var s) && s != null) return s;
            int w = (r.width + 2) * 16, h = (r.height + 2) * 16;
            var c = new PixelCanvas(w, h);
            Color32 sand = PixelCanvas.Hex("cfa876"), sandL = PixelCanvas.Hex("e0bd8c"), sandD = PixelCanvas.Hex("b98f60"), rim = PixelCanvas.Hex("8d6a44");
            Color32 pebble = PixelCanvas.Hex("a9a3a6"), pebbleL = PixelCanvas.Hex("d3cdcc");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(16f - x, x - (w - 17f), 0f), dy = Mathf.Max(16f - y, y - (h - 17f), 0f);
                    float d = Mathf.Max(dx, dy) - 4f + Wobble(x + r.x * 16, y + r.y * 16) * 6f;
                    if (d > 2f) continue;
                    int k = Hash(x / 3 + r.x * 7, y / 3 + r.y * 7) % 100;
                    c.Set(x, y, d > 0f ? rim : k < 8 ? sandL : k < 16 ? sandD : sand);
                }
            // l'herbe repousse au milieu : plus personne ne passe
            Color32 grass = PixelCanvas.Hex("6f8f45"), grassL = PixelCanvas.Hex("8fae58");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (c.Get(x, y).a > 0 && Wobble(x * 2 + 91, y * 2 + r.x) + (Hash(x, y + r.y) % 100) / 160f > 0.62f)
                        c.Set(x, y, Hash(x + 5, y) % 3 == 0 ? grassL : grass);
            for (int i = 0; i < w * h / 300; i++)
            {
                int x = 18 + Hash(i, r.x) % Mathf.Max(1, w - 36), y = 18 + Hash(r.y, i) % Mathf.Max(1, h - 36);
                c.Set(x, y, pebble); c.Set(x + 1, y, pebble); c.Set(x, y + 1, pebbleL);
            }
            return lanes[r] = c.ToSprite("Ruelle", Vector2.zero);
        }

        static float Wobble(int x, int y) => (Mathf.Sin(x * 0.21f) * Mathf.Cos(y * 0.17f) + Mathf.Sin((x + y) * 0.09f)) * 0.5f;

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        // ------------------------------------------------------------------ Chaque seconde

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;

            // ce qui gêne une construction du joueur s'efface (et revient s'il démolit)
            var bm = BuildMode.Instance;
            if (bm != null)
                foreach (var p in pieces)
                {
                    if (p.go == null || p.cells.y >= 999) continue;
                    bool on = Free(bm, p.cells);
                    if (p.go.activeSelf != on) p.go.SetActive(on);
                }
        }

        static bool Free(BuildMode bm, RectInt r)
        {
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++)
                    if (!bm.IsFree(BuildingId.Cloture, new Vector2Int(x, y))) return false;
            return true;
        }
    }
}
