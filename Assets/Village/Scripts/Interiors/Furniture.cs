using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.Interiors
{
    // ====================================================================== Meubles utiles

    /// <summary>Un lit : on y dort quand on veut, jusqu'à l'heure choisie.</summary>
    public class Bed : MonoBehaviour, IInteractable
    {
        /// <summary>Prix de la nuit (lits de l'auberge), 0 = gratuit.</summary>
        public int price;
        /// <summary>Confort imposé (le campement), -1 = celui de la pièce.</summary>
        public int comfort = -1;

        public string Hint(PlayerInteractor p) => InteriorManager.BedHint(p, this);
        public bool Interact(PlayerInteractor p) => InteriorManager.TrySleep(p, this);
    }

    /// <summary>Une marmite : on y cuisine des plats qui soignent beaucoup plus qu'un radis cru.</summary>
    public class CookingPot : MonoBehaviour, IInteractable
    {
        static readonly Cost[] SoupCost = { new Cost(ItemId.Radis, 2) };
        static readonly Cost[] StewCost = { new Cost(ItemId.Radis, 2), new Cost(ItemId.FleurDeLune, 1) };
        static readonly Cost[] OnigiriCost = { new Cost(ItemId.Radis, 1), new Cost(ItemId.Papier, 1) };
        static readonly Cost[] DangoCost = { new Cost(ItemId.Radis, 1), new Cost(ItemId.GraineLune, 1) };
        static readonly Cost[] SushiCost = { new Cost(ItemId.Poisson, 1), new Cost(ItemId.Radis, 1) };

        public string Hint(PlayerInteractor p) => "Cuisiner à la marmite";

        public bool Interact(PlayerInteractor p)
        {
            var inv = p.Inventory;
            ShopUI.Instance?.Open("Marmite", new List<ShopUI.Entry>
            {
                Recipe(inv, ItemId.Onigiri, OnigiriCost, "2 cœurs et demi"),
                Recipe(inv, ItemId.Soupe, SoupCost, "3 cœurs"),
                Recipe(inv, ItemId.Dango, DangoCost, "4 cœurs"),
                Recipe(inv, ItemId.Ragout, StewCost, "tous tes cœurs"),
                Recipe(inv, ItemId.Sushi, SushiCost, "5 cœurs"),
            });
            return true;
        }

        /// <summary>Les plats, lus par le journal.</summary>
        public static (ItemId item, Cost[] cost)[] Menu => new[] { (ItemId.Onigiri, OnigiriCost), (ItemId.Soupe, SoupCost), (ItemId.Dango, DangoCost), (ItemId.Sushi, SushiCost), (ItemId.Ragout, StewCost) };

        static ShopUI.Entry Recipe(Inventory inv, ItemId result, Cost[] cost, string effect) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(result),
            label = () => $"<b>{ItemDatabase.Name(result)}</b> : {Story.StoryWorld.CostText(cost)}\n<size=20><color=#ffd98a>soigne {effect} · tu en as {inv.Count(result)}</color></size>",
            onClick = () =>
            {
                if (!inv.Pay(cost)) { HUD.Instance?.Toast("Il manque : " + inv.MissingText(cost)); return; }
                int dishes = Plus.Jobs.Cooked(cost);
                Plus.P.Give(result, dishes);
                AudioManager.Play(Sfx.Pickup);
                HUD.Instance?.Toast($"{ItemDatabase.Name(result)}{(dishes > 1 ? " x" + dishes : "")} prêt(e) ! Prends-le en main et mange-le quand tu es blessé.", 3f);
            },
        };
    }

    /// <summary>Une bibliothèque : des livres avec l'histoire du village et des astuces.</summary>
    public class Bookshelf : MonoBehaviour, IInteractable
    {
        static int next;

        static readonly (string title, string text)[] Books =
        {
            ("« Le village des esprits »", "Autrefois, les humains et les esprits vivaient ensemble ici. Le Transporteur reliait les deux mondes."),
            ("« Carnet du fermier »", "Un puits arrose chaque matin les parcelles autour de lui. Plante près du puits, et dors tranquille !"),
            ("« Les yokai, petit guide »", "Les yokai ont peur de la lumière : une lanterne les tient à 5 pas. Le cercle rouge au sol montre où le coup va tomber."),
            ("« Recettes de grand-mère »", "Deux radis dans la marmite font une bonne soupe. Ajoute une fleur de lune : le ragoût rend tous les cœurs."),
            ("« Le renard Kurama »", "Les esprits renards adorent les radis… et les fleurs de lune encore plus."),
            ("« Bien dormir »", "Une maison bien meublée donne de beaux rêves. Au réveil, on trouve parfois des cadeaux…"),
            ("« Le dernier gardien »", "Il veillait sur le Transporteur. Sa tombe est au sud-est du village. On dit qu'elle brille la nuit."),
            ("« L'art du forgeron »", "Deux minerais de fer et un peu de bois donnent un lingot. Une pioche de fer trouve du minerai dans les rochers."),
            ("« Poèmes du soir »", "Lanterne de papier / la pluie s'est tue au village / un renard qui dort."),
        };

        public string Hint(PlayerInteractor p) => "Lire un livre";

        public bool Interact(PlayerInteractor p)
        {
            var b = Books[next % Books.Length];
            next++;
            AudioManager.Play(Sfx.Pickup);
            // Au troisième livre, une vieille carte tombe d'entre les pages
            if (!Plus.P.S.mapFound && next % 3 == 0) { Plus.Treasure.FindMap("Entre deux pages, une vieille carte pliée en quatre…"); return true; }
            HUD.Instance?.ShowDialogue(b.title, b.text, 8f);
            return true;
        }
    }

    /// <summary>L'autel des ancêtres : on prie une fois par jour, et les ancêtres offrent un petit cadeau.</summary>
    public class Altar : MonoBehaviour, IInteractable
    {
        static int Today => DayNightCycle.Instance != null ? DayNightCycle.Instance.Day : 0;

        public string Hint(PlayerInteractor p) => Story.StoryManager.State.prayDay == Today ? "Autel des ancêtres (tu as déjà prié aujourd'hui)" : "Prier à l'autel des ancêtres";

        public bool Interact(PlayerInteractor p)
        {
            var s = Story.StoryManager.State;
            if (s.prayDay == Today) { HUD.Instance?.Toast("Les ancêtres t'ont déjà béni aujourd'hui. Reviens demain !"); return false; }
            s.prayDay = Today;
            var inv = p.Inventory;
            string gift;
            switch (Random.Range(0, 5))
            {
                case 0: inv.AddCoins(20); gift = "20 pièces"; break;
                case 1: inv.Add(ItemId.GraineLune, 2); gift = "2 graines de fleur de lune"; break;
                case 2: inv.Add(ItemId.GraineRadis, 4); gift = "4 graines de radis"; break;
                case 3: inv.Add(ItemId.Soupe, 1); gift = "une soupe de radis toute chaude"; break;
                default: inv.Add(ItemId.Minerai, 2); gift = "2 minerais de fer"; break;
            }
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.ShowDialogue("Les ancêtres", $"Un petit souffle tiède passe sur l'autel… Les ancêtres t'offrent : {gift}.", 5f);
            return true;
        }
    }

    // ====================================================================== Dessins des pièces

    /// <summary>Les sols et les murs des intérieurs, dessinés par le jeu (style japonais : tatamis, shoji, poutres).</summary>
    public static class InteriorArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Make(string key, int w, int h, System.Func<int, int, Color> pixel, Vector2 pivot)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pixel(x, y);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = key };
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 16f, 0, SpriteMeshType.FullRect);
            s.name = key;
            cache[key] = s;
            return s;
        }

        static Color C(string hex) => PixelCanvas.Hex(hex);
        static int Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }

        public static Sprite Pixel(Color c) => Make("pixel_" + ColorUtility.ToHtmlStringRGBA(c), 1, 1, (x, y) => c, new Vector2(0.5f, 0.5f));

        /// <summary>Le sol : 0 = tatamis, 1 = parquet clair, 2 = parquet sombre.</summary>
        public static Sprite Floor(int w, int h, int style) => Make($"sol_{w}_{h}_{style}", w * 16, h * 16, (x, y) =>
        {
            if (style == 0)
            {
                // Tatamis de 2 cases sur 1, une rangée sur deux décalée
                int row = y / 16;
                int off = row % 2 == 0 ? 0 : 16;
                int mx = (x + off) % 32, my = y % 16;
                bool border = my == 0 || my == 15 || mx == 0 || mx == 31;
                bool edge = (mx < 2 || mx > 29) && !border; // ruban sombre au bout des tatamis
                if (border) return C("5c5a2e");
                if (edge) return C("3d4a2e");
                float n = (Hash(x, y) % 100) / 100f;
                var straw = (x + y * 3) % 3 == 0 ? C("c9c07a") : C("d6cd8a");
                return Color.Lerp(straw, C("b8ae68"), n * 0.25f);
            }
            if (style == 4)
            {
                // Grandes dalles usées d'un temple
                int tx = x / 24, ty = y / 16;
                if (x % 24 == 0 || y % 16 == 0) return C("3f3a46");
                var slab = Color.Lerp(C("7d7684"), C("625c6c"), (Hash(tx, ty) % 100) / 100f);
                return Hash(x, y) % 23 == 0 ? C("5d7a4a") : y % 16 == 15 ? Color.Lerp(slab, Color.white, 0.12f) : slab;
            }
            if (style == 3)
            {
                // Vieux plancher gris : planches manquantes, mousse, poussière
                int row = y / 6, shift = (row * 29) % 40, plank = (x + shift) / 40;
                if (Hash(plank, row) % 9 == 0) return y % 6 == 5 ? C("0e0a0c") : Hash(x / 3, y) % 11 == 0 ? C("2a211e") : C("17110f");
                if (y % 6 == 5 || (x + shift) % 40 == 0) return C("2e2420");
                var old = Color.Lerp(C("7a6654"), C("5c4c40"), (Hash(x / 7, row) % 100) / 100f);
                if (Hash(x / 5, y / 4) % 19 == 0 && Hash(x, y) % 3 != 0) return C("5f7a3c");
                return Hash(x, y) % 13 == 0 ? Color.Lerp(old, Color.white, 0.1f) : old;
            }
            var light = style == 1 ? C("b07a4a") : C("6e4a32");
            var dark = style == 1 ? C("8a5a34") : C("4e3222");
            var line = style == 1 ? C("5e3a22") : C("2f1d14");
            int plankRow = y / 5;
            int seam = (plankRow * 23) % 48;
            if (y % 5 == 4) return line;
            if ((x + seam) % 48 == 0) return line;
            float k = (Hash(x / 6, plankRow) % 100) / 100f;
            return Color.Lerp(light, dark, k * 0.45f + ((x + y) % 7 == 0 ? 0.15f : 0f));
        }, Vector2.zero);

        /// <summary>Le mur du fond : soubassement de bois, enduit clair, piliers et fenêtres shoji.</summary>
        public static Sprite BackWall(int w, int style) => Make($"murfond_{w}_{style}", w * 16, 40, (x, y) =>
        {
            int W = w * 16;
            if (style >= 3)
            {
                // Mur abandonné : enduit tombé par plaques (on voit les lattes), lierre, fenêtre crevée
                bool temple = style == 4;
                if (y >= 34) return Hash(x / 5, 3) % 7 == 0 && y < 37 ? C("120d10") : y == 34 ? C("1a1210") : C(temple ? "5a241f" : "33261e");
                if (Hash(x / 6, 4) % 3 == 0 && y > 34 - Hash(x / 3, 9) % 22) return (x + y) % 3 == 0 ? C("7fa34a") : C("4f7a34");
                if (y < 8) return y == 7 ? C("1f1612") : (y % 4 == 0 ? C("43342a") : C("564438"));
                int pb = x % 48;
                if (pb < 4 || x >= W - 2) return pb == 3 ? C("2a1b12") : C(temple ? "7a332b" : "5a4536");
                if ((x / 48) % 2 == 1 && pb >= 10 && pb <= 42 && y >= 13 && y <= 30)
                {
                    if (pb == 10 || pb == 42 || y == 13 || y == 30) return C("3a2a20");
                    if ((pb - 10) % 8 == 0 || (y - 13) % 6 == 0) return C("5c4838");
                    return Hash((pb - 10) / 8 + x / 48, (y - 13) / 6) % 2 == 0 ? C("a9cfe0") : C("cfc4a8"); // papier déchiré : on voit le ciel
                }
                if (Hash(x / 9, y / 7) % 4 == 0) return y % 3 == 0 ? C("4a382c") : C("6e5644");
                return Hash(x, y) % 9 == 0 ? C("a39a82") : C("bab096");
            }
            var beam = C("3a2618");
            var wood = style == 2 ? C("5a3a26") : C("7a5034");
            var plaster = style == 1 ? C("e8d6b0") : C("efe3c4");
            if (y >= 34) return y == 34 ? C("22160e") : beam;             // poutre du haut
            if (y < 8) return y == 7 ? C("2a1b12") : (y % 4 == 0 ? C("5e3c26") : wood); // soubassement
            int bay = 48;                                                   // un pilier toutes les 3 cases
            int bx = x % bay;
            if (bx < 4 || x >= W - 2) return bx == 3 ? C("2a1b12") : wood;
            // Fenêtre shoji (papier blanc et croisillons) dans une travée sur deux
            int bayIndex = x / bay;
            if (bayIndex % 2 == 1 && bx >= 10 && bx <= 42 && y >= 13 && y <= 30)
            {
                if (bx == 10 || bx == 42 || y == 13 || y == 30) return C("4a301e");
                if ((bx - 10) % 8 == 0 || (y - 13) % 6 == 0) return C("8a6a4a");
                return y > 26 ? C("fffaf0") : C("f3ecdc");
            }
            // Échoppe : un rideau rouge (noren) au-dessus du comptoir, au milieu
            if (style == 1 && Mathf.Abs(x - W / 2) < 22 && y >= 22 && y <= 32)
                return (x - W / 2 + 22) % 11 == 0 ? C("7a1f1a") : (y == 22 ? C("7a1f1a") : C("b8322a"));
            return (Hash(x, y) % 17 == 0) ? Color.Lerp(plaster, C("d8c8a6"), 0.5f) : plaster;
        }, Vector2.zero);

        public static Sprite SideWall(int h) => Make($"murcote_{h}", 8, (h + 3) * 16 + 8, (x, y) =>
            x == 0 || x == 7 ? C("1e140c") : x < 3 ? C("6a4630") : C("4a3020"), Vector2.zero);

        public static Sprite FrontWall(int cells) => Make($"murdevant_{cells}", Mathf.Max(1, cells) * 16, 8, (x, y) =>
            y == 7 ? C("8a6040") : y == 0 ? C("1e140c") : C("4a3020"), Vector2.zero);

        public static Sprite Doormat() => Make("paillasson", 16, 8, (x, y) =>
            (x == 0 || x == 15 || y == 0 || y == 7) ? C("5a2a1e") : ((x + y) % 3 == 0 ? C("a04a32") : C("8a3a28")), Vector2.zero);
    }
}
