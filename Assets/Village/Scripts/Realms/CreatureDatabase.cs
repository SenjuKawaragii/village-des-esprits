using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    public enum Rarity { Commune, Rare, TresRare, Legendaire } // toujours ajouter à la fin

    /// <summary>Les façons d'attaquer. On voit toujours venir le coup : un « ! », puis une zone rouge au sol.</summary>
    public enum Move { Charge, Tir, Eventail, Bond, Onde, Ombre, Pluie, Appel, Souffle, Toile, Spirale, Ligne, Rayon, Gel }

    /// <summary>Une espèce de créature (à capturer, à combattre, ou un grand ennemi).</summary>
    public class CreatureInfo
    {
        public string id;          // nom du dessin (CreatureArt), ou de la planche dans Resources/Creatures
        public string name;        // nom affiché
        public int hp;             // points de vie de base
        public int damage;         // dégâts (quarts de cœur)
        public float speed;
        public Rarity rarity;
        public bool capturable;    // se promène dans un monde, on peut la capturer
        public bool shy;           // fuit quand on la frappe (sinon elle se défend)
        public ItemId gift;        // ce qu'elle rapporte chaque matin quand elle aide au village
        public int giftAmount;
        public int giftCoins;      // ou des pièces
        public string description;
        public float size = 1f;    // hauteur de la zone touchable (1 = une case)
        public string world = "foret"; // où elle vit : foret, montagne, ville, mer, mine, volcan
        public Move[] moves = new Move[0];
        public bool flies;         // elle flotte au-dessus du sol
        public int heal;           // compagnon : quarts de cœur rendus toutes les 8 secondes
        public Color color = new Color(1f, 0.6f, 0.4f); // couleur de ses tirs et de ses effets
    }

    /// <summary>
    /// Les 32 espèces des autres mondes (13 communes, 10 rares, 7 très rares, 2 légendaires) et les neuf grands yokai.
    /// </summary>
    public static class CreatureDatabase
    {
        static Color Hex(string h) => PixelCanvas.Hex(h);

        public static readonly CreatureInfo[] All =
        {
            // Les communes : banales, mais attachantes
            new CreatureInfo { id = "Boulotte", name = "Boulotte", hp = 4, damage = 1, speed = 1.8f, capturable = true, shy = true, gift = ItemId.Bois, giftAmount = 3,
                description = "Une boule de mousse. Elle roule, elle dort. C'est tout." },
            new CreatureInfo { id = "Champidou", name = "Champidou", hp = 5, damage = 1, speed = 1.7f, capturable = true, moves = new[] { Move.Bond }, gift = ItemId.Radis, giftAmount = 2,
                description = "Il pousse où il veut. Surtout là où tu voulais passer." },
            new CreatureInfo { id = "Gobeflaque", name = "Gobeflaque", hp = 6, damage = 1, speed = 2f, capturable = true, moves = new[] { Move.Tir }, gift = ItemId.Poisson, giftAmount = 1, color = Hex("6ad0f8"),
                description = "Une grenouille qui transporte sa flaque partout avec elle." },
            new CreatureInfo { id = "Noctille", name = "Noctille", hp = 5, damage = 1, speed = 2.8f, capturable = true, flies = true, moves = new[] { Move.Charge }, gift = ItemId.Papier, giftAmount = 2,
                description = "Elle se croit terrifiante. Personne n'ose la contredire." },
            new CreatureInfo { id = "Cailloupin", name = "Cailloupin", hp = 7, damage = 1, speed = 2.6f, world = "montagne", capturable = true, shy = true, gift = ItemId.Pierre, giftAmount = 4,
                description = "Un lapin en pierre. Il grignote les falaises, sans se presser." },
            new CreatureInfo { id = "Plumeau", name = "Plumeau", hp = 4, damage = 1, speed = 2.6f, world = "montagne", capturable = true, shy = true, giftCoins = 6,
                description = "Ses ailes sont trop petites. Il saute en battant des bras, plein d'espoir." },
            new CreatureInfo { id = "Rongecable", name = "Rongecâble", hp = 5, damage = 1, speed = 3f, world = "ville", capturable = true, shy = true, gift = ItemId.Minerai, giftAmount = 1,
                description = "Sa queue est une prise. Toutes les pannes de la ville, c'est lui." },
            new CreatureInfo { id = "Boulon", name = "Boulon", hp = 7, damage = 1, speed = 2.2f, world = "ville", capturable = true, moves = new[] { Move.Tir }, gift = ItemId.Circuit, giftAmount = 1, color = Hex("4ae8f0"),
                description = "Un robot balayeur qui a oublié son balai. Il cherche toujours." },

            // Les rares
            new CreatureInfo { id = "Givrelune", name = "Givrelune", hp = 11, damage = 2, speed = 3.3f, rarity = Rarity.Rare, world = "montagne", size = 1.8f, capturable = true, moves = new[] { Move.Charge, Move.Bond }, gift = ItemId.GlaceEternelle, giftAmount = 1, color = Hex("a8e8ff"),
                description = "Un loup né un soir de pleine lune et de neige. Il chasse sans faire un bruit." },
            new CreatureInfo { id = "Cornecristal", name = "Cornecristal", hp = 13, damage = 2, speed = 2.7f, rarity = Rarity.Rare, world = "montagne", size = 2f, capturable = true, moves = new[] { Move.Charge }, gift = ItemId.FerCeleste, giftAmount = 1, color = Hex("8fc4ff"),
                description = "Ses cornes poussent d'un anneau par an. Elles chantent quand le vent passe." },
            new CreatureInfo { id = "Neochat", name = "Néochat", hp = 10, damage = 2, speed = 3.6f, rarity = Rarity.Rare, world = "ville", size = 1.7f, capturable = true, moves = new[] { Move.Ombre, Move.Charge }, gift = ItemId.Circuit, giftAmount = 2, color = Hex("ff5ac8"),
                description = "Ses rayures sont des néons. Il s'éteint pour disparaître dans les ruelles." },
            new CreatureInfo { id = "Meduvolt", name = "Méduvolt", hp = 10, damage = 2, speed = 1.9f, rarity = Rarity.Rare, world = "ville", size = 2f, flies = true, capturable = true, moves = new[] { Move.Onde, Move.Eventail }, gift = ItemId.CelluleEnergie, giftAmount = 1, color = Hex("fff08a"),
                description = "Elle dérive entre les immeubles et boit la lumière des enseignes." },
            new CreatureInfo { id = "Pinceroc", name = "Pinceroc", hp = 15, damage = 2, speed = 1.7f, rarity = Rarity.Rare, size = 1.7f, capturable = true, moves = new[] { Move.Onde, Move.Charge }, gift = ItemId.Lingot, giftAmount = 1,
                description = "Il porte une colline sur le dos. Il en est très fier." },
            new CreatureInfo { id = "Ondulys", name = "Ondulys", hp = 11, damage = 2, speed = 2.8f, rarity = Rarity.Rare, size = 1.8f, capturable = true, moves = new[] { Move.Eventail }, gift = ItemId.Koi, giftAmount = 1, color = Hex("7af0d8"),
                description = "Un serpent d'eau qui nage dans l'herbe haute, comme si c'était la mer." },

            // Les très rares : exceptionnelles
            new CreatureInfo { id = "Kagetsuki", name = "Kagetsuki", hp = 16, damage = 4, speed = 2.8f, rarity = Rarity.TresRare, capturable = true, moves = new[] { Move.Ombre, Move.Eventail },
                size = 2f, gift = ItemId.FleurDeLune, giftAmount = 2, color = Hex("b08aff"),
                description = "Divinité lunaire des ténèbres. Son sabre d'ombre tranche même la nuit." },
            new CreatureInfo { id = "Aurorelle", name = "Aurorelle", hp = 18, damage = 3, speed = 2.6f, rarity = Rarity.TresRare, size = 2.4f, flies = true, heal = 1, capturable = true, moves = new[] { Move.Pluie, Move.Eventail }, gift = ItemId.Cristal, giftAmount = 1, color = Hex("ff8ae0"),
                description = "Quand elle ouvre ses ailes, le ciel croit que c'est le matin. Compagnon : elle te soigne un peu." },
            new CreatureInfo { id = "Umbrave", name = "Umbrave", hp = 22, damage = 3, speed = 3.8f, rarity = Rarity.TresRare, size = 2f, capturable = true, moves = new[] { Move.Ombre, Move.Bond, Move.Charge }, gift = ItemId.AmeYokai, giftAmount = 3, color = Hex("9a6aff"),
                description = "Une panthère faite de nuit. On ne la voit que si elle le veut bien." },
            new CreatureInfo { id = "Glaciaire", name = "Glaciaire", hp = 30, damage = 4, speed = 1.5f, rarity = Rarity.TresRare, world = "montagne", size = 3f, capturable = true, moves = new[] { Move.Onde, Move.Pluie }, gift = ItemId.GlaceEternelle, giftAmount = 3, color = Hex("a8e8ff"),
                description = "Un glacier qui s'est levé un matin pour aller voir ailleurs." },
            new CreatureInfo { id = "Kabutron", name = "Kabutron", hp = 26, damage = 4, speed = 2.5f, rarity = Rarity.TresRare, world = "ville", size = 3f, capturable = true, moves = new[] { Move.Charge, Move.Eventail, Move.Onde }, gift = ItemId.Circuit, giftAmount = 4, color = Hex("4af0f8"),
                description = "Un garde mécanique qui a appris l'honneur tout seul, dans de vieux livres." },

            // Les légendaires
            new CreatureInfo { id = "Solyphee", name = "Solyphée", hp = 34, damage = 4, speed = 3.2f, rarity = Rarity.Legendaire, world = "montagne", size = 2.8f, flies = true, heal = 3, capturable = true, moves = new[] { Move.Souffle, Move.Pluie, Move.Charge }, gift = ItemId.Cristal, giftAmount = 3, color = Hex("ffb04a"),
                description = "Le phénix du premier soleil. Compagnon : sa chaleur te soigne. On dit qu'elle choisit, et pas l'inverse." },
            new CreatureInfo { id = "Tatsunami", name = "Tatsunami", hp = 40, damage = 5, speed = 2.6f, rarity = Rarity.Legendaire, size = 3f, flies = true, capturable = true, moves = new[] { Move.Souffle, Move.Onde, Move.Eventail }, gift = ItemId.EclatPortail, giftAmount = 2, color = Hex("6ac8ff"),
                description = "Le dragon des vagues. Il a creusé toutes les rivières, une nuit où il s'ennuyait." },

            // La mer d'en bas
            new CreatureInfo { id = "Bullotin", name = "Bullotin", hp = 6, damage = 1, speed = 2.1f, world = "mer", flies = true, capturable = true, moves = new[] { Move.Onde }, gift = ItemId.Corail, giftAmount = 1, color = Hex("ffd45a"),
                description = "Il gonfle quand il a peur. Il a peur des vagues, des algues, et de lui-même." },
            new CreatureInfo { id = "Corallin", name = "Corallin", hp = 8, damage = 1, speed = 1.9f, world = "mer", capturable = true, shy = true, gift = ItemId.Corail, giftAmount = 2,
                description = "Il déménage tous les ans, mais garde toujours son jardin sur le toit." },
            new CreatureInfo { id = "Perlune", name = "Perlune", hp = 11, damage = 2, speed = 2.6f, rarity = Rarity.Rare, world = "mer", size = 1.8f, flies = true, heal = 1, capturable = true, moves = new[] { Move.Tir, Move.Eventail }, gift = ItemId.Perle, giftAmount = 1, color = Hex("e8d4ff"),
                description = "Il porte une perle et refuse de dire à qui il la destine. Compagnon : il te soigne un peu." },
            new CreatureInfo { id = "Voilombre", name = "Voilombre", hp = 13, damage = 2, speed = 3.4f, rarity = Rarity.Rare, world = "mer", size = 1.6f, flies = true, capturable = true, moves = new[] { Move.Charge, Move.Bond }, gift = ItemId.Perle, giftAmount = 1, color = Hex("8ab4ff"),
                description = "Une raie qui vole sous l'eau. Quand elle passe, on croit que le soir tombe." },
            new CreatureInfo { id = "Lanterneau", name = "Lanterneau", hp = 26, damage = 4, speed = 2.3f, rarity = Rarity.TresRare, world = "mer", size = 2.6f, flies = true, capturable = true, moves = new[] { Move.Rayon, Move.Charge, Move.Onde }, gift = ItemId.Perle, giftAmount = 3, color = Hex("ffe06a"),
                description = "Cent dents et une petite lampe. Il voulait juste qu'on vienne lire avec lui." },

            // La mine
            new CreatureInfo { id = "Taupignon", name = "Taupignon", hp = 8, damage = 1, speed = 2.3f, world = "mine", capturable = true, moves = new[] { Move.Bond, Move.Charge }, gift = ItemId.Minerai, giftAmount = 2, color = Hex("ffc23a"),
                description = "Il a trouvé ce casque. Il ne sait pas à quoi ça sert, mais il se trouve très beau avec." },
            new CreatureInfo { id = "Lampyrion", name = "Lampyrion", hp = 7, damage = 1, speed = 2.5f, world = "mine", size = 1.2f, flies = true, capturable = true, moves = new[] { Move.Tir }, gift = ItemId.Charbon, giftAmount = 3, color = Hex("ffdc52"),
                description = "Une lanterne qui a appris à voler. Il éclaire toujours à côté de ce que tu cherches." },
            new CreatureInfo { id = "Gemmadon", name = "Gemmadon", hp = 18, damage = 2, speed = 1.4f, rarity = Rarity.Rare, world = "mine", size = 2.2f, capturable = true, moves = new[] { Move.Onde, Move.Pluie }, gift = ItemId.MineraiOr, giftAmount = 2, color = Hex("5ae0e6"),
                description = "Mille ans sans bouger, et des cristaux ont poussé sur son dos. Il fait semblant de ne pas l'avoir remarqué." },

            // Le volcan
            new CreatureInfo { id = "Braselin", name = "Braselin", hp = 8, damage = 1, speed = 2.8f, world = "volcan", capturable = true, moves = new[] { Move.Tir, Move.Charge }, gift = ItemId.Charbon, giftAmount = 3, color = Hex("ff8a2a"),
                description = "Il a toujours trop chaud. Il dort donc dans la lave, là où c'est au moins régulier." },
            new CreatureInfo { id = "Cendreluve", name = "Cendreluve", hp = 13, damage = 2, speed = 2.9f, rarity = Rarity.Rare, world = "volcan", size = 1.9f, flies = true, capturable = true, moves = new[] { Move.Eventail, Move.Onde }, gift = ItemId.PierreFeu, giftAmount = 1, color = Hex("ffb46a"),
                description = "Née d'une braise oubliée. Là où elle se pose, il reste une petite trace noire, très jolie." },
            new CreatureInfo { id = "Scorilave", name = "Scorilave", hp = 30, damage = 4, speed = 2.4f, rarity = Rarity.TresRare, world = "volcan", size = 2.6f, capturable = true, moves = new[] { Move.Ligne, Move.Charge, Move.Pluie }, gift = ItemId.PierreFeu, giftAmount = 3, color = Hex("ff6a24"),
                description = "Sa carapace n'a jamais fini de refroidir. Il marche doucement, pour ne pas se fissurer." },
        };

        /// <summary>Les petits serviteurs des grands yokai. On ne les capture pas.</summary>
        public static readonly CreatureInfo[] Minions =
        {
            new CreatureInfo { id = "Kogumo", name = "Kogumo", hp = 4, damage = 1, speed = 3f, world = "ombre", moves = new[] { Move.Bond }, color = Hex("e89a34") },
            new CreatureInfo { id = "Hitodama", name = "Hitodama", hp = 5, damage = 2, speed = 2.6f, world = "ombre", flies = true, moves = new[] { Move.Tir, Move.Charge }, color = Hex("ff4a9a") },
            // Les duels de la grande histoire
            new CreatureInfo { id = "Kuro", name = "Kuro", hp = 45, damage = 3, speed = 3.6f, world = "ombre", moves = new[] { Move.Ombre, Move.Charge, Move.Eventail }, color = Hex("a888ff") },
            new CreatureInfo { id = "Mumei", name = "Mumei, le sans-visage", hp = 95, damage = 4, speed = 2.8f, world = "ombre", moves = new[] { Move.Ombre, Move.Spirale, Move.Pluie, Move.Ligne }, color = Hex("ff3a5a") },
        };

        /// <summary>Les grands yokai : trois gardiens de donjon, le dragon de la montagne, l'oni de la ville, Orochi, le géant de la mer, le mille-pattes de la mine, et la roue de feu du volcan. (L'ordre compte : la sauvegarde retient les numéros.)</summary>
        public static readonly CreatureInfo[] Bosses =
        {
            new CreatureInfo { id = "Tsuchigumo", name = "Tsuchigumo, l'araignée de terre", hp = 60, damage = 3, speed = 2.2f, size = 4f, moves = new[] { Move.Toile, Move.Bond, Move.Appel, Move.Toile }, color = Hex("e89a34") },
            new CreatureInfo { id = "YukiOnna", name = "Yuki-onna, la dame des neiges", hp = 80, damage = 4, speed = 2f, size = 4.6f, flies = true, moves = new[] { Move.Spirale, Move.Gel, Move.Pluie, Move.Ombre }, color = Hex("a4e4ff") },
            new CreatureInfo { id = "Gashadokuro", name = "Gashadokuro, le squelette géant", hp = 100, damage = 4, speed = 1.6f, size = 5.2f, moves = new[] { Move.Ligne, Move.Onde, Move.Appel, Move.Ligne, Move.Eventail }, color = Hex("ff4a9a") },
            new CreatureInfo { id = "Ryuzan", name = "Ryūzan, le dragon yokai", hp = 130, damage = 5, speed = 2.4f, size = 4.4f, flies = true, moves = new[] { Move.Souffle, Move.Pluie, Move.Charge, Move.Spirale }, color = Hex("ff8a3a") },
            new CreatureInfo { id = "Titan9", name = "Titan-9, l'oni de fer", hp = 150, damage = 5, speed = 2f, size = 4.6f, moves = new[] { Move.Rayon, Move.Charge, Move.Onde, Move.Ligne, Move.Appel }, color = Hex("ff6a4a") },
            new CreatureInfo { id = "Orochi", name = "Orochi, le dévoreur de mondes", hp = 240, damage = 5, speed = 1.5f, size = 6.4f, moves = new[] { Move.Souffle, Move.Ligne, Move.Spirale, Move.Pluie, Move.Rayon, Move.Onde, Move.Appel }, color = Hex("e070ff") },
            new CreatureInfo { id = "Umibozu", name = "Umibōzu, le géant de la mer", hp = 160, damage = 5, speed = 1.7f, size = 5.4f, moves = new[] { Move.Onde, Move.Pluie, Move.Spirale, Move.Ligne, Move.Appel }, color = Hex("6ce0e0") },
            new CreatureInfo { id = "Omukade", name = "Ōmukade, le mille-pattes géant", hp = 170, damage = 5, speed = 2.5f, size = 5f, moves = new[] { Move.Charge, Move.Ligne, Move.Charge, Move.Pluie, Move.Appel, Move.Eventail }, color = Hex("ffa036") },
            new CreatureInfo { id = "Wanyudo", name = "Wanyūdō, la roue de feu", hp = 190, damage = 5, speed = 2.7f, size = 5.4f, moves = new[] { Move.Charge, Move.Pluie, Move.Spirale, Move.Charge, Move.Souffle, Move.Appel }, color = Hex("ff6a24") },
        };
        static Dictionary<string, CreatureInfo> byId;

        public static CreatureInfo Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, CreatureInfo>();
                foreach (var c in All) byId[c.id] = c;
                foreach (var c in Bosses) byId[c.id] = c;
                foreach (var c in Minions) byId[c.id] = c;
            }
            return id != null && byId.TryGetValue(id, out var info) ? info : null;
        }

        public static IEnumerable<CreatureInfo> Capturable()
        {
            foreach (var c in All) if (c.capturable) yield return c;
        }

        public static string RarityName(Rarity r) => r == Rarity.Commune ? "commune" : r == Rarity.Rare ? "rare" : r == Rarity.TresRare ? "très rare" : "légendaire";

        /// <summary>Plus c'est rare, plus c'est dur à capturer.</summary>
        public static float CaptureFactor(Rarity r) => r == Rarity.Commune ? 1f : r == Rarity.Rare ? 0.7f : r == Rarity.TresRare ? 0.45f : 0.28f;

        /// <summary>Plus c'est rare, moins on en croise.</summary>
        public static float SpawnWeight(Rarity r) => r == Rarity.Commune ? 10f : r == Rarity.Rare ? 4.5f : r == Rarity.TresRare ? 1.2f : 0.4f;

        // ------------------------------------------------------------------ Images

        static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

        /// <summary>Les 16 images d'une créature (index = image * 4 + direction : 0 bas, 1 haut, 2 gauche, 3 droite).</summary>
        public static Sprite[] Frames(string id)
        {
            if (sheets.TryGetValue(id, out var cached) && cached != null && cached.Length > 0 && cached[0] != null) return cached;
            int perso = Character.PersoArt.IndexOf(id);
            if (perso >= 0 && PackArt.Has) // un personnage de l'histoire : sa marche, de profil
            {
                var walk = PackArt.Instance.CharacterSheet(Character.PersoArt.Sheet(perso));
                return sheets[id] = new[] { walk[3], walk[7], walk[11], walk[15] };
            }
            var drawn = CreatureArt.Frames(id); // dessinée par le jeu : 4 images de profil
            if (drawn != null) return sheets[id] = drawn;
            var tex = Resources.Load<Texture2D>("Creatures/" + id);
            Sprite[] list = null;
            if (tex != null && tex.width >= 64 && tex.height >= 64)
            {
                int cell = tex.width / 4; // 16 px (petites créatures) ou 32 px (Kagetsuki)
                float foot = 2.5f / cell;  // les pieds sont dessinés ~2 pixels au-dessus du bas de la case
                list = new Sprite[16];
                for (int r = 0; r < 4; r++)
                    for (int d = 0; d < 4; d++)
                    {
                        var s = Sprite.Create(tex, new Rect(d * cell, tex.height - (r + 1) * cell, cell, cell), new Vector2(0.5f, foot), 16f, 0, SpriteMeshType.FullRect);
                        s.name = $"{id}_{r}_{d}";
                        list[r * 4 + d] = s;
                    }
            }
            else list = new[] { Fallback() };
            sheets[id] = list;
            return list;
        }

        /// <summary>Image de face (pour le carnet).</summary>
        public static Sprite Portrait(string id) => Frames(id)[0];

        public static string RarityHex(Rarity r) => r == Rarity.Commune ? "d8d4e0" : r == Rarity.Rare ? "8ac8ff" : r == Rarity.TresRare ? "d79aff" : "ffcf5a";

        static Sprite fallback;
        static Sprite Fallback()
        {
            if (fallback != null) return fallback;
            var c = new PixelCanvas(16, 16);
            c.Ellipse(8f, 7f, 6f, 5f, PixelCanvas.Hex("6b3fa0")).Rect(5, 8, 2, 2, PixelCanvas.Hex("ffd23a")).Rect(10, 8, 2, 2, PixelCanvas.Hex("ffd23a"));
            return fallback = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Creature", new Vector2(0.5f, 0.06f));
        }
    }
}
