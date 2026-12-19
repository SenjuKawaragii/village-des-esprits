using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    // ====================================================================== Objets

    public enum ItemId
    {
        None,
        Bois,
        Pierre,
        GraineRadis,
        Radis,
        GraineLune,
        FleurDeLune,
        AmeYokai,
        Talisman, // ofuda : sert à capturer les créatures du monde sauvage
        // (les nouveaux objets toujours à la fin : la sauvegarde garde les numéros)
        Minerai,  // minerai de fer, dans la grotte sous le temple de la forêt
        Lingot,   // lingot de fer, forgé chez Genzo
        Cristal,  // cristal d'esprit, au fond de la grotte
        Soupe,    // soupe de radis, cuisinée dans une marmite
        Ragout,   // ragoût de l'esprit, cuisiné dans une marmite
        Planche,  // planche de bois (établi)
        Brique,   // brique cuite (établi)
        Papier,   // papier washi (établi)
        Canne,    // canne à pêche (établi)
        Poisson,  // poisson de l'étang
        Koi,      // carpe koï dorée (rare)
        Sushi,    // sushi : poisson + radis (marmite)
        Arc,      // armes et feux d'artifice (établi), voir Plus/Weapons.cs
        Baton,
        Eventail,
        OfudaFeu,
        FeuArtifice,
        LameBraise, // les cinq épées, voir Combat/Blades.cs
        LameMaree,
        LameFoudre,
        LameLune,
        LameOni,
        Onigiri,  // à la marmite
        Dango,
        ElixirLune, // objets à usage unique (établi), voir Plus/Gadgets.cs
        Encens,
        Fumigene,
        PerleBraise,
        PerleMaree,
        PerleFoudre,
        KatanaCimes, // les quinze armes de l'arsenal, voir Plus/Arsenal.cs (KatanaCimes en premier, CanonPlasma en dernier)
        SabreNeon,
        LameVide,
        LanceBambou,
        NaginataVent,
        LanceDragon,
        HacheGuerre,
        HacheGlace,
        HacheTonnerre,
        FauxMoissons,
        FauxOmbre,
        ArcGivre,
        ArcSolaire,
        PistoletImpulsion,
        CanonPlasma,
        GlaceEternelle, // ressources des autres mondes : la montagne…
        FerCeleste,
        Fourrure,
        Circuit,        // … la ville …
        CelluleEnergie,
        EclatPortail,   // … et les donjons
        Perle,          // la mer d'en bas
        Corail,
        Charbon,        // la mine
        MineraiOr,
        LingotOr,
        Diamant,
        // l'équipement par matière, voir Plus/Tiers.cs (EpeeBois en premier, ArcLave en dernier)
        EpeeBois, LanceBois, HacheBois, ArcBois,
        EpeePierre, LancePierre, HachePierre, ArcPierre,
        EpeeFer, LanceFer, HacheFer, ArcFer,
        EpeeOr, LanceOr, HacheOr, ArcOr,
        EpeeDiamant, LanceDiamant, HacheDiamant, ArcDiamant,
        EpeeLave, LanceLave, HacheLave, ArcLave, // (la lave termine la liste des matières)
        LameAurore,     // tout en haut de la tour sans fin
        PierreFeu,      // le volcan
        AcierLave,
        RuneFeu, RuneGlace, RuneFoudre, RuneVie, RuneVent, RuneForce, RuneGarde, RuneChance, // les runes, voir Plus/Upgrades.cs
        // Les trophées des boss des biomes, dans l'ordre des biomes (voir Plus/ZonesBiome.cs)
        TropheePince, TropheeBois, TropheeCroc, TropheeChapeau, TropheeCrapaud, TropheeMasque, TropheeScarabee, TropheeQueue,
        Tente, // le campement à poser (voir Plus/Camp.cs)
    }

    public static class ItemDatabase
    {
        public const int MaxStack = 99;

        static readonly Dictionary<ItemId, string> names = new Dictionary<ItemId, string>
        {
            { ItemId.None, "" },
            { ItemId.Bois, "Bois" },
            { ItemId.Pierre, "Pierre" },
            { ItemId.GraineRadis, "Graines de radis" },
            { ItemId.Radis, "Radis" },
            { ItemId.GraineLune, "Graines de fleur de lune" },
            { ItemId.FleurDeLune, "Fleur de lune" },
            { ItemId.AmeYokai, "Âme de yokai" },
            { ItemId.Talisman, "Talisman ofuda" },
            { ItemId.Minerai, "Minerai de fer" },
            { ItemId.Lingot, "Lingot de fer" },
            { ItemId.Cristal, "Cristal d'esprit" },
            { ItemId.Soupe, "Soupe de radis" },
            { ItemId.Ragout, "Ragoût de l'esprit" },
            { ItemId.Planche, "Planche" },
            { ItemId.Brique, "Brique" },
            { ItemId.Papier, "Papier washi" },
            { ItemId.Canne, "Canne à pêche" },
            { ItemId.Poisson, "Poisson" },
            { ItemId.Koi, "Koï doré" },
            { ItemId.Sushi, "Sushi" },
            { ItemId.Arc, "Arc" },
            { ItemId.Baton, "Bâton de combat" },
            { ItemId.Eventail, "Éventail du vent" },
            { ItemId.OfudaFeu, "Ofuda de feu" },
            { ItemId.FeuArtifice, "Feu d'artifice" },
            { ItemId.LameBraise, "Lame de braise" },
            { ItemId.LameMaree, "Lame des marées" },
            { ItemId.LameFoudre, "Croc de foudre" },
            { ItemId.LameLune, "Lame de lune" },
            { ItemId.LameOni, "Grande lame de l'oni" },
            { ItemId.Onigiri, "Onigiri" },
            { ItemId.Dango, "Brochette de dango" },
            { ItemId.ElixirLune, "Élixir de lune" },
            { ItemId.Encens, "Encens apaisant" },
            { ItemId.Fumigene, "Fumigène" },
            { ItemId.PerleBraise, "Perle de braise" },
            { ItemId.PerleMaree, "Perle des marées" },
            { ItemId.PerleFoudre, "Perle de foudre" },
            { ItemId.KatanaCimes, "Katana des cimes" },
            { ItemId.SabreNeon, "Sabre néon" },
            { ItemId.LameVide, "Lame du vide" },
            { ItemId.LanceBambou, "Lance de bambou" },
            { ItemId.NaginataVent, "Naginata du vent" },
            { ItemId.LanceDragon, "Lance du dragon" },
            { ItemId.HacheGuerre, "Hache de guerre" },
            { ItemId.HacheGlace, "Hache des glaces" },
            { ItemId.HacheTonnerre, "Hache-tonnerre" },
            { ItemId.FauxMoissons, "Faux des moissons" },
            { ItemId.FauxOmbre, "Faux d'ombre" },
            { ItemId.ArcGivre, "Arc du givre" },
            { ItemId.ArcSolaire, "Arc solaire" },
            { ItemId.PistoletImpulsion, "Pistolet à impulsion" },
            { ItemId.CanonPlasma, "Canon à plasma" },
            { ItemId.GlaceEternelle, "Glace éternelle" },
            { ItemId.FerCeleste, "Fer céleste" },
            { ItemId.Fourrure, "Fourrure des cimes" },
            { ItemId.Circuit, "Circuit" },
            { ItemId.CelluleEnergie, "Cellule d'énergie" },
            { ItemId.EclatPortail, "Éclat de portail" },
            { ItemId.Perle, "Perle de mer" },
            { ItemId.Corail, "Corail rouge" },
            { ItemId.Charbon, "Charbon" },
            { ItemId.MineraiOr, "Minerai d'or" },
            { ItemId.LingotOr, "Lingot d'or" },
            { ItemId.Diamant, "Diamant" },
            { ItemId.EpeeBois, "Épée de bois" },
            { ItemId.LanceBois, "Lance de bois" },
            { ItemId.HacheBois, "Hache de bois" },
            { ItemId.ArcBois, "Arc de bois" },
            { ItemId.EpeePierre, "Épée de pierre" },
            { ItemId.LancePierre, "Lance de pierre" },
            { ItemId.HachePierre, "Hache de pierre" },
            { ItemId.ArcPierre, "Arc de pierre" },
            { ItemId.EpeeFer, "Épée de fer" },
            { ItemId.LanceFer, "Lance de fer" },
            { ItemId.HacheFer, "Hache de fer" },
            { ItemId.ArcFer, "Arc de fer" },
            { ItemId.EpeeOr, "Épée d'or" },
            { ItemId.LanceOr, "Lance d'or" },
            { ItemId.HacheOr, "Hache d'or" },
            { ItemId.ArcOr, "Arc d'or" },
            { ItemId.EpeeDiamant, "Épée de diamant" },
            { ItemId.LanceDiamant, "Lance de diamant" },
            { ItemId.HacheDiamant, "Hache de diamant" },
            { ItemId.ArcDiamant, "Arc de diamant" },
            { ItemId.EpeeLave, "Épée de lave" },
            { ItemId.LanceLave, "Lance de lave" },
            { ItemId.HacheLave, "Hache de lave" },
            { ItemId.ArcLave, "Arc de lave" },
            { ItemId.LameAurore, "Lame de l'aurore" },
            { ItemId.PierreFeu, "Pierre de feu" },
            { ItemId.AcierLave, "Acier de lave" },
            { ItemId.RuneFeu, "Rune de feu" },
            { ItemId.RuneGlace, "Rune de glace" },
            { ItemId.RuneFoudre, "Rune de foudre" },
            { ItemId.RuneVie, "Rune de vie" },
            { ItemId.RuneVent, "Rune de vent" },
            { ItemId.RuneForce, "Rune de force" },
            { ItemId.RuneGarde, "Rune de garde" },
            { ItemId.RuneChance, "Rune de chance" },
            { ItemId.TropheePince, "Trophée : pince de Kanigami" },
            { ItemId.TropheeBois, "Trophée : bois de Kōyō" },
            { ItemId.TropheeCroc, "Trophée : croc de Hyōga" },
            { ItemId.TropheeChapeau, "Trophée : chapeau de Kinokobō" },
            { ItemId.TropheeCrapaud, "Trophée : perle d'Ōgama" },
            { ItemId.TropheeMasque, "Trophée : masque de Shōjō" },
            { ItemId.TropheeScarabee, "Trophée : carapace de Sunagami" },
            { ItemId.TropheeQueue, "Trophée : queue de Hinezumi" },
            { ItemId.Tente, "Campement" },
        };

        public static string Name(ItemId id) => names.TryGetValue(id, out var n) ? n : id.ToString();
        public static Sprite Icon(ItemId id) => GameArt.ItemIcon(id);
    }

    // ====================================================================== Cultures

    public enum CropId { Radis, FleurDeLune }

    public class CropInfo
    {
        public CropId id;
        public string name;
        public ItemId seed;
        public ItemId product;
        public int daysToGrow;   // nombre de jours arrosés pour être mûr
        public bool glowsAtNight; // plante magique : brille la nuit
    }

    public static class CropDatabase
    {
        static readonly CropInfo[] crops =
        {
            new CropInfo { id = CropId.Radis, name = "Radis", seed = ItemId.GraineRadis, product = ItemId.Radis, daysToGrow = 3 },
            new CropInfo { id = CropId.FleurDeLune, name = "Fleur de lune", seed = ItemId.GraineLune, product = ItemId.FleurDeLune, daysToGrow = 4, glowsAtNight = true },
        };

        public static CropInfo Get(CropId id) => crops[(int)id];

        public static bool FromSeed(ItemId seed, out CropInfo crop)
        {
            foreach (var c in crops)
                if (c.seed == seed) { crop = c; return true; }
            crop = null;
            return false;
        }
    }

    // ====================================================================== Bâtiments

    /// <summary>Les constructions. Toujours ajouter les nouvelles à la fin : la sauvegarde garde les numéros.</summary>
    public enum BuildingId
    {
        Parcelle, Cloture, Lanterne, Maison,
        Chemin, Dalles, Fleurs, Puits, Etal,
        MaisonOrange, MaisonRouge, MaisonBois, MaisonPierre, GrandeMaison,
        Echoppe, Auberge,
        Banc, Charrette, Linge, Epouvantail, Banniere, Tonneau, LanternePapier,
        StatueGrenouille, StatueBouddha, StatueCristal, StatueGardien,
        Forge, Transporteur,
        // Meubles (dans les maisons)
        LitSimple, Futon, LitRouge, LitBleu, LitVert, Plante, Commode, Bibliotheque, GrandeBibliotheque, Etagere, GrandeEtagere,
        Buffet, Tabouret, TableLongue, TableNappe, Comptoir, Coffre, Marmite, Jarre, Andon, Bureau, Armoire, Autel, Canape, Rideau, Vase,
        // Vie du village
        Onsen, Etabli, Etang, Aquarium,
        // Défenses, musée, courrier, neige
        TourGarde, PiegeOfuda, Clochette, Brasero, Musee, BoiteLettres, Bonhomme,
        // Ce qui se raccorde tout seul
        Ruisseau, Passerelle, Muret, Haie, Portail,
        // Nature
        GrandArbre, Niwaki, Bambous, Hortensia, Parterre, Jizo, RocherMousse,
        // Village
        LanternePierre, BancOmbrelle, Caisses, BoisEmpile, CharretteFleurs, PorteVillage, PetitTorii, ArcheLampions, Pagode, Moulin, BorneRenard, StatueKurama, Koinobori,
        // Loisirs
        Balancoire, Taiko, FeuDeCamp, Fontaine, ArbreVoeux, Confettis,
        // La ville qui grandit (voir Plus/Town)
        MaisonConseil, GrandMarche, Muraille, TourGuet, Chateau,
        CabaneBande, // la cabane de la bande (voir Plus/Band)
    }

    /// <summary>Les onglets du menu Construire.</summary>
    public enum BuildCategory { Ferme, Maisons, Village, Deco, Meubles, Nature, Loisirs }

    public struct Cost
    {
        public ItemId item;
        public int amount;
        public Cost(ItemId item, int amount) { this.item = item; this.amount = amount; }
    }

    public class BuildingInfo
    {
        public BuildingId id;
        public string name;
        public string description;
        public Vector2Int size;  // emprise au sol, en cases
        public Cost[] cost;

        public BuildCategory category;
        public string sprite;        // image du pack (Resources/NinjaPack/…), null = dessin du jeu
        public int beauty;           // points de beauté du village
        public int unlockQuest;      // disponible à partir de cette quête de l'histoire (0 = dès le début)
        public bool hidden;          // pas dans le menu Construire (bâtiment de l'histoire, unique)
        public bool walkable;        // on peut marcher dessus (chemin, fleurs…)
        public bool house;           // un villageois peut s'y installer
        public int comfort;          // confort (meubles) : on dort mieux dans une maison bien meublée
        public bool Furniture => category == BuildCategory.Meubles;
        /// <summary>On peut entrer dedans (maisons, échoppe, auberge).</summary>
        public bool Enterable => house || id == BuildingId.Echoppe || id == BuildingId.Auberge || id == BuildingId.Musee;
    }

    public static class BuildingDatabase
    {
        // Les quêtes qui débloquent les constructions (voir Story/StoryQuests.cs)
        public const int QPlace = 7, QChemins = 8, QMarche = 9, QVoisins = 10, QFleuri = 11, QForge = 12, QGardien = 13, QForgeRallumee = 17;

        static Cost[] C(int bois, int pierre, ItemId extra = ItemId.None, int extraCount = 0)
        {
            var list = new List<Cost>();
            if (bois > 0) list.Add(new Cost(ItemId.Bois, bois));
            if (pierre > 0) list.Add(new Cost(ItemId.Pierre, pierre));
            if (extra != ItemId.None) list.Add(new Cost(extra, extraCount));
            return list.ToArray();
        }

        static BuildingInfo B(BuildingId id, string name, string desc, BuildCategory cat, int w, int h, Cost[] cost,
            string sprite = null, int beauty = 0, int unlock = 0, bool walkable = false, bool house = false, bool hidden = false) =>
            new BuildingInfo { id = id, name = name, description = desc, category = cat, size = new Vector2Int(w, h), cost = cost,
                sprite = sprite, beauty = beauty, unlockQuest = unlock, walkable = walkable, house = house, hidden = hidden };

        static BuildingInfo M(BuildingId id, string name, string desc, int w, int h, Cost[] cost, string sprite, int comfort, int unlock = 0)
        {
            var b = B(id, name, desc, BuildCategory.Meubles, w, h, cost, "Meubles/" + sprite, 0, unlock);
            b.comfort = comfort;
            return b;
        }

        /// <summary>Dans le même ordre que BuildingId.</summary>
        public static readonly BuildingInfo[] All =
        {
            B(BuildingId.Parcelle, "Parcelle", "Terre à cultiver", BuildCategory.Ferme, 1, 1, C(1, 0), walkable: true),
            B(BuildingId.Cloture, "Clôture", "Délimite ton terrain", BuildCategory.Ferme, 1, 1, C(1, 0), beauty: 0),
            B(BuildingId.Lanterne, "Lanterne", "Éclaire la nuit et fait fuir les yokai", BuildCategory.Village, 1, 1, C(2, 3), beauty: 1),
            B(BuildingId.Maison, "Maison", "Un villageois viendra s'y installer", BuildCategory.Maisons, 3, 2, C(20, 10), beauty: 3, house: true),

            B(BuildingId.Chemin, "Chemin de terre", "Un bout de chemin", BuildCategory.Village, 1, 1, C(1, 0), "Decor/SolTerre", 0, QChemins, walkable: true),
            B(BuildingId.Dalles, "Dalles de pierre", "Un sol pavé, pour les places", BuildCategory.Village, 1, 1, C(0, 2), null, 0, QChemins, walkable: true),
            B(BuildingId.Fleurs, "Fleurs", "Un massif de fleurs", BuildCategory.Deco, 1, 1, new[] { new Cost(ItemId.GraineRadis, 1) }, "Decor/Fleur", 1, QChemins, walkable: true),
            B(BuildingId.Puits, "Puits", "Arrose les parcelles autour de lui chaque matin", BuildCategory.Ferme, 1, 1, C(4, 8), "Decor/Puits", 2, QPlace),
            B(BuildingId.Etal, "Étal du marché", "Les villageois y vendent : des pièces chaque matin", BuildCategory.Village, 3, 1, C(10, 2), "Decor/Etal", 2, QMarche),

            B(BuildingId.MaisonOrange, "Maison au toit orange", "Un villageois viendra s'y installer", BuildCategory.Maisons, 3, 2, C(18, 12), "Decor/MaisonOrange", 4, QVoisins, house: true),
            B(BuildingId.MaisonRouge, "Maison aux tuiles rouges", "Un villageois viendra s'y installer", BuildCategory.Maisons, 3, 2, C(22, 12), "Decor/MaisonRouge", 4, QVoisins, house: true),
            B(BuildingId.MaisonBois, "Maison de bois", "Un villageois viendra s'y installer", BuildCategory.Maisons, 3, 2, C(30, 4), "Decor/MaisonBois", 4, QVoisins, house: true),
            B(BuildingId.MaisonPierre, "Maison de pierre", "Un villageois viendra s'y installer", BuildCategory.Maisons, 3, 2, C(8, 28), "Decor/MaisonPierre", 4, QVoisins, house: true),
            B(BuildingId.GrandeMaison, "Grande maison", "La plus belle maison du village", BuildCategory.Maisons, 4, 2, C(40, 25, ItemId.Lingot, 2), "Decor/GrandeMaison", 8, QForgeRallumee, house: true),

            B(BuildingId.Echoppe, "Échoppe de ramen", "Un bol chaud rend tous tes cœurs", BuildCategory.Village, 3, 2, C(25, 10), "Decor/Echoppe", 4, QMarche),
            B(BuildingId.Auberge, "Auberge", "On peut y dormir, de jour comme de nuit, jusqu'à l'heure de ton choix", BuildCategory.Village, 3, 2, C(30, 15), "Decor/Taverne", 4, QGardien),

            B(BuildingId.Banc, "Banc", "Pour se reposer", BuildCategory.Deco, 3, 1, C(4, 0), "Decor/Banc", 1, QFleuri),
            B(BuildingId.Charrette, "Charrette", "Une vieille charrette", BuildCategory.Deco, 2, 1, C(8, 0), "Decor/Charrette", 2, QFleuri),
            B(BuildingId.Linge, "Fil à linge", "Du linge qui sèche", BuildCategory.Deco, 2, 1, C(3, 0), "Decor/Linge", 1, QFleuri, walkable: true),
            B(BuildingId.Epouvantail, "Épouvantail", "Il veille sur le potager", BuildCategory.Ferme, 1, 1, C(3, 0), "Decor/Epouvantail", 1, QFleuri),
            B(BuildingId.Banniere, "Bannière", "Aux couleurs du village", BuildCategory.Deco, 1, 1, C(3, 0), "Decor/Banniere", 1, QFleuri),
            B(BuildingId.Tonneau, "Tonneau", "Un tonneau de saké", BuildCategory.Deco, 1, 1, C(2, 0), "Decor/Tonneau", 1, QFleuri),
            B(BuildingId.LanternePapier, "Lanterne de papier", "Une douce lumière la nuit", BuildCategory.Deco, 1, 1, C(3, 1), "Decor/LanternePapier", 2, QFleuri),

            B(BuildingId.StatueGrenouille, "Statue de grenouille", "Elle porte bonheur", BuildCategory.Deco, 2, 1, C(0, 12), "Decor/StatueGrenouille", 4, QFleuri),
            B(BuildingId.StatueBouddha, "Statue du sage", "Un sage de pierre, serein", BuildCategory.Deco, 2, 1, C(0, 16), "Decor/StatueBouddha", 5, QFleuri),
            B(BuildingId.StatueCristal, "Statue au cristal", "Un cristal d'esprit y brille la nuit", BuildCategory.Deco, 2, 1, C(0, 10, ItemId.Cristal, 1), "Decor/StatueCristal", 7, QForgeRallumee),
            B(BuildingId.StatueGardien, "Statue du gardien", "En souvenir du dernier gardien", BuildCategory.Deco, 2, 1, C(0, 20, ItemId.Lingot, 2), "Decor/StatueGardien", 8, QForgeRallumee),

            B(BuildingId.Forge, "Forge", "La forge de Genzo", BuildCategory.Village, 2, 2, C(15, 15), "Decor/Forge", 3, QForge, hidden: true),
            B(BuildingId.Transporteur, "Transporteur", "L'ancienne porte vers le monde des esprits", BuildCategory.Village, 3, 1,
                new[] { new Cost(ItemId.Pierre, 20), new Cost(ItemId.Lingot, 5), new Cost(ItemId.Cristal, 3) }, "Decor/Arche", 10, 99, hidden: true),

            // Meubles : seulement à l'intérieur des maisons (le dernier nombre = confort)
            M(BuildingId.LitSimple, "Petit lit", "Dormir jusqu'à l'heure de ton choix", 1, 2, C(8, 0), "LitSimple", 3),
            M(BuildingId.Futon, "Futon", "Dormir à la japonaise, jusqu'à l'heure de ton choix", 2, 2, C(6, 0), "Futon", 3),
            M(BuildingId.LitRouge, "Grand lit rouge", "Un grand lit douillet", 2, 2, C(16, 0), "LitRouge", 6),
            M(BuildingId.LitBleu, "Grand lit bleu", "Un grand lit douillet", 2, 2, C(16, 0), "LitBleu", 6),
            M(BuildingId.LitVert, "Lit de mousse", "Le lit le plus moelleux du village", 2, 2, C(16, 0, ItemId.FleurDeLune, 2), "LitVert", 9, QVoisins),
            M(BuildingId.Plante, "Plante verte", "Un peu de nature dans la maison", 1, 1, C(1, 1), "Plante", 2),
            M(BuildingId.Commode, "Commode", "Pour ranger ses affaires", 1, 1, C(6, 0), "Commode", 2),
            M(BuildingId.Bibliotheque, "Bibliothèque", "Des livres à lire", 1, 1, C(8, 0), "Bibliotheque", 2),
            M(BuildingId.GrandeBibliotheque, "Grande bibliothèque", "Plein de livres à lire", 2, 1, C(14, 0), "GrandeBibliotheque", 4),
            M(BuildingId.Etagere, "Étagère", "Une étagère de bois", 1, 1, C(5, 0), "Etagere", 1),
            M(BuildingId.GrandeEtagere, "Grande étagère", "Une grande étagère", 2, 1, C(9, 0), "GrandeEtagere", 2),
            M(BuildingId.Buffet, "Buffet", "Un beau buffet sombre", 2, 1, C(12, 2), "Buffet", 3),
            M(BuildingId.Tabouret, "Tabouret", "Pour s'asseoir", 1, 1, C(2, 0), "Tabouret", 1),
            M(BuildingId.TableLongue, "Table basse", "Une longue table basse", 3, 1, C(8, 0), "TableLongue", 3),
            M(BuildingId.TableNappe, "Petite table", "Avec une jolie nappe rouge", 1, 1, C(4, 0), "TableNappe", 2),
            M(BuildingId.Comptoir, "Comptoir", "Un comptoir de boutique", 4, 1, C(12, 4), "Comptoir", 2),
            M(BuildingId.Coffre, "Coffre", "Coffre de rangement (tous les coffres partagent le même contenu)", 1, 1, C(6, 2), "Coffre", 1),
            M(BuildingId.Marmite, "Marmite", "Pour cuisiner des plats qui soignent", 1, 1, C(2, 6), "Marmite", 2),
            M(BuildingId.Jarre, "Jarre", "Une jarre de terre cuite", 1, 1, C(0, 3), "Jarre", 1),
            M(BuildingId.Andon, "Lampe andon", "Une lampe de papier, douce et chaude", 1, 1, C(3, 1), "Andon", 3),
            M(BuildingId.Bureau, "Bureau", "Pour écrire ses souvenirs", 1, 1, C(6, 0), "Bureau", 2),
            M(BuildingId.Armoire, "Armoire", "Une petite armoire", 1, 1, C(8, 0), "Armoire", 2),
            M(BuildingId.Autel, "Autel des ancêtres", "Prier une fois par jour : les ancêtres t'offrent un cadeau", 1, 1,
                C(4, 6, ItemId.AmeYokai, 1), "Autel", 4, QGardien),
            M(BuildingId.Canape, "Banquette", "Une banquette moelleuse", 2, 1, C(12, 0), "Canape", 4),
            M(BuildingId.Rideau, "Rideaux rouges", "Des rideaux de fête", 2, 1, C(4, 0), "Rideau", 2),
            M(BuildingId.Vase, "Vase", "Un vase précieux", 1, 1, C(0, 2), "Vase", 2),

            // Vie du village
            B(BuildingId.Onsen, "Onsen", "Source chaude : un bain par jour soigne et protège jusqu'au matin", BuildCategory.Village, 4, 3,
                new[] { new Cost(ItemId.Pierre, 20), new Cost(ItemId.Brique, 8), new Cost(ItemId.Planche, 4) }, null, 8, QPlace),
            B(BuildingId.Etabli, "Établi", "Fabriquer planches, briques, papier, canne à pêche…", BuildCategory.Village, 2, 1, C(10, 2), "Decor/Etabli", 1),
            B(BuildingId.Etang, "Étang", "Un petit étang où l'on peut pêcher", BuildCategory.Village, 3, 2, C(0, 8), null, 3, QChemins),
            M(BuildingId.Aquarium, "Aquarium", "Tes plus beaux poissons, à la maison", 2, 1,
                new[] { new Cost(ItemId.Planche, 2), new Cost(ItemId.Brique, 2), new Cost(ItemId.Koi, 1) }, "Aquarium", 8),

            // Défenses, musée, courrier, neige
            B(BuildingId.TourGarde, "Tour de garde", "Tire sur les yokai proches", BuildCategory.Village, 2, 1,
                new[] { new Cost(ItemId.Planche, 8), new Cost(ItemId.Brique, 4), new Cost(ItemId.Lingot, 1) }, null, 3, QGardien),
            B(BuildingId.PiegeOfuda, "Piège ofuda", "Explose sous un yokai, une fois par nuit", BuildCategory.Village, 1, 1,
                new[] { new Cost(ItemId.Papier, 2), new Cost(ItemId.AmeYokai, 1) }, null, 0, QMarche, walkable: true),
            B(BuildingId.Clochette, "Clochette d'alerte", "Sonne quand un yokai approche", BuildCategory.Village, 1, 1, C(3, 0, ItemId.Papier, 1), null, 1, QPlace),
            B(BuildingId.Brasero, "Brasero", "Un grand feu : il éclaire et fait fuir les yokai", BuildCategory.Village, 1, 1, C(6, 4), null, 1, QPlace),
            B(BuildingId.Musee, "Musée", "Expose tes poissons et tes objets anciens", BuildCategory.Village, 4, 2,
                new[] { new Cost(ItemId.Planche, 10), new Cost(ItemId.Brique, 8) }, null, 8, QMarche),
            B(BuildingId.BoiteLettres, "Boîte aux lettres", "Du courrier des villageois, et des mots aux amis en coop", BuildCategory.Village, 1, 1, C(3, 0, ItemId.Papier, 1), null, 1, QPlace),
            B(BuildingId.Bonhomme, "Bonhomme de neige", "En hiver seulement : il fond au printemps", BuildCategory.Deco, 1, 1, C(1, 1), null, 1),

            // ---- Ce qui se raccorde tout seul à ses voisins
            B(BuildingId.Ruisseau, "Ruisseau", "Creuse ta rivière, case par case : l'eau se rejoint toute seule", BuildCategory.Nature, 1, 1, C(0, 1)),
            B(BuildingId.Passerelle, "Passerelle", "Un petit pont rouge : pose-le à la place d'une case de ruisseau, il se tourne tout seul", BuildCategory.Nature, 1, 1, C(3, 0), beauty: 1, walkable: true),
            B(BuildingId.Muret, "Muret", "Un petit mur de pierre qui se raccorde", BuildCategory.Deco, 1, 1, C(0, 2)),
            B(BuildingId.Haie, "Haie", "Une haie bien taillée, avec ou sans fleurs", BuildCategory.Nature, 1, 1, C(1, 0)),
            B(BuildingId.Portail, "Portail", "On passe dessous. Il se glisse entre deux clôtures", BuildCategory.Ferme, 1, 1, C(4, 0), beauty: 1, walkable: true),

            // ---- Nature
            B(BuildingId.GrandArbre, "Grand arbre", "Cerisier au printemps, doré en automne, enneigé en hiver", BuildCategory.Nature, 2, 1, C(6, 0, ItemId.GraineRadis, 1), beauty: 3),
            B(BuildingId.Niwaki, "Pin taillé", "Un vieux pin en pot, taillé en nuages", BuildCategory.Nature, 2, 1, C(5, 4), beauty: 3),
            B(BuildingId.Bambous, "Bambous", "Un bosquet de bambous", BuildCategory.Nature, 2, 1, C(4, 0), beauty: 1),
            B(BuildingId.Hortensia, "Hortensia", "Cinq couleurs au choix", BuildCategory.Nature, 1, 1, new[] { new Cost(ItemId.GraineRadis, 1) }, beauty: 1),
            B(BuildingId.Parterre, "Parterre fleuri", "Un grand bac de fleurs", BuildCategory.Nature, 3, 1, C(3, 0, ItemId.GraineRadis, 2), beauty: 3, walkable: true),
            B(BuildingId.Jizo, "Jizo", "Un petit gardien de pierre au bonnet rouge", BuildCategory.Deco, 1, 1, C(0, 5), beauty: 2),
            B(BuildingId.RocherMousse, "Rocher moussu", "Un beau rocher couvert de mousse", BuildCategory.Nature, 2, 1, C(0, 6), beauty: 1),

            // ---- Village
            B(BuildingId.LanternePierre, "Lanterne de pierre", "Éclaire la nuit et fait fuir les yokai", BuildCategory.Village, 1, 1, C(0, 8), beauty: 2, unlock: QPlace),
            B(BuildingId.BancOmbrelle, "Banc et ombrelle", "Une pause thé à l'ombre", BuildCategory.Deco, 3, 1, C(8, 0, ItemId.Papier, 1), beauty: 3, unlock: QPlace),
            B(BuildingId.Caisses, "Caisses du marché", "Pleines de bons légumes", BuildCategory.Deco, 2, 1, C(5, 0), beauty: 1),
            B(BuildingId.BoisEmpile, "Bois empilé", "Pour l'hiver", BuildCategory.Deco, 2, 1, C(6, 0), beauty: 1),
            B(BuildingId.CharretteFleurs, "Charrette fleurie", "Une charrette qui a pris sa retraite", BuildCategory.Deco, 2, 1, C(8, 0, ItemId.GraineRadis, 2), "Decor/CharretteFleurs", 3, QPlace),
            B(BuildingId.PorteVillage, "Porte du village", "Une grande porte : on passe dessous", BuildCategory.Village, 4, 1, C(20, 8), beauty: 6, unlock: QMarche, walkable: true),
            B(BuildingId.PetitTorii, "Torii", "Une porte sacrée : on passe dessous", BuildCategory.Village, 3, 1, C(14, 4), beauty: 5, unlock: QPlace, walkable: true),
            B(BuildingId.ArcheLampions, "Arche de lampions", "Cinq lampions, quatre couleurs au choix", BuildCategory.Deco, 3, 1, C(8, 0, ItemId.Papier, 2), beauty: 4, unlock: QPlace, walkable: true),
            B(BuildingId.Pagode, "Pagode", "Trois toits : on la voit de loin. La fierté du village", BuildCategory.Village, 4, 2,
                new[] { new Cost(ItemId.Planche, 12), new Cost(ItemId.Brique, 10), new Cost(ItemId.Lingot, 2) }, null, 15, QGardien),
            B(BuildingId.Moulin, "Moulin", "Ses ailes tournent. Chaque matin, il te scie 2 planches", BuildCategory.Village, 2, 2, C(20, 20), beauty: 5, unlock: QMarche),
            B(BuildingId.BorneRenard, "Borne du renard", "Poses-en deux ou plus : Kurama te fait voyager de l'une à l'autre", BuildCategory.Village, 1, 1, C(0, 10, ItemId.AmeYokai, 2), beauty: 2, unlock: QPlace),
            B(BuildingId.StatueKurama, "Statue de Kurama", "Choisis sa forme avec Couleur", BuildCategory.Deco, 3, 1, C(0, 25, ItemId.AmeYokai, 3), beauty: 9, unlock: QMarche),
            B(BuildingId.Koinobori, "Carpes au vent", "Deux carpes de papier qui flottent au vent", BuildCategory.Deco, 1, 1, C(4, 0, ItemId.Papier, 2), beauty: 2),

            // ---- Loisirs : on s'en sert avec Action
            B(BuildingId.Balancoire, "Balançoire", "Action : se balancer. Un cœur revient, une fois par jour", BuildCategory.Loisirs, 2, 1, C(12, 0), beauty: 2),
            B(BuildingId.Taiko, "Tambour taiko", "Action : jouer. Frappe en rythme et les villageois dansent", BuildCategory.Loisirs, 2, 1, C(12, 0, ItemId.Papier, 1), beauty: 2),
            B(BuildingId.FeuDeCamp, "Feu de camp", "Repose-toi à côté : tes cœurs reviennent doucement", BuildCategory.Loisirs, 1, 1, C(6, 4), beauty: 1),
            B(BuildingId.Fontaine, "Fontaine", "Lance une pièce : un vœu par jour peut se réaliser", BuildCategory.Loisirs, 2, 2, C(0, 25), beauty: 6, unlock: QPlace),
            B(BuildingId.ArbreVoeux, "Arbre à vœux", "Accroche un papier washi : un cadeau t'attend le lendemain", BuildCategory.Loisirs, 3, 1, C(15, 0, ItemId.Papier, 2), beauty: 5, unlock: QPlace),
            B(BuildingId.Confettis, "Canon à confettis", "Action : BOUM !", BuildCategory.Loisirs, 1, 1, C(5, 0, ItemId.Papier, 1), beauty: 1),

            // ---- La ville qui grandit (voir Plus/Town : le rang du village débloque les suivantes)
            B(BuildingId.MaisonConseil, "Maison du conseil", "Une seule : on y fait grandir le village (hameau, village, bourg, ville, capitale)", BuildCategory.Village, 4, 2, C(20, 30, ItemId.Planche, 10), beauty: 8, unlock: QPlace),
            B(BuildingId.GrandMarche, "Grand marché", "Rang Bourg : 4 pièces par habitant chaque matin", BuildCategory.Village, 4, 2,
                new[] { new Cost(ItemId.Bois, 20), new Cost(ItemId.Planche, 20), new Cost(ItemId.Brique, 15) }, null, 10),
            B(BuildingId.Muraille, "Muraille", "Rang Ville : un rempart de pierre, qui se raccorde tout seul", BuildCategory.Village, 1, 1, C(0, 6), beauty: 0),
            B(BuildingId.TourGuet, "Tour de guet", "Rang Ville : protège le quartier des yokai et tire deux flèches", BuildCategory.Village, 2, 2, C(10, 30, ItemId.Lingot, 4), beauty: 4),
            B(BuildingId.Chateau, "Château", "Rang Capitale, un seul : la fierté du pays. Double les impôts", BuildCategory.Village, 6, 4,
                new[] { new Cost(ItemId.Planche, 40), new Cost(ItemId.Brique, 60), new Cost(ItemId.LingotOr, 8), new Cost(ItemId.Cristal, 6) }, null, 40),
            B(BuildingId.CabaneBande, "Cabane de bande", "Une seule : plus de place pour la bande, l'entraînement et les missions (touche L)", BuildCategory.Village, 3, 2, C(30, 10, ItemId.Planche, 10), beauty: 4),
        };

        public static BuildingInfo Get(BuildingId id) => All[(int)id];

        public static bool IsHouse(BuildingId id) => Get(id).house;

        /// <summary>Beauté du village : la somme des points de toutes les constructions.</summary>
        public static int Beauty(IEnumerable<Building.PlacedBuilding> buildings)
        {
            int total = 0;
            if (buildings != null) foreach (var b in buildings) if (b != null) total += Get(b.id).beauty;
            return total;
        }

        public static string CostText(BuildingInfo b)
        {
            var parts = new List<string>();
            foreach (var c in b.cost) parts.Add($"{c.amount} {ItemDatabase.Name(c.item)}");
            return string.Join(" + ", parts);
        }
    }
}
