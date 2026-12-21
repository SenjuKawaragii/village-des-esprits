using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Village.Audio;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>Deux villageois mariés (leurs maisons), et leur enfant quand il est né.</summary>
    [Serializable]
    public class CoupleSave
    {
        public Vector2Int a, b;
        public int day;
        public string child;
    }

    /// <summary>Où en est une quête secondaire.</summary>
    [Serializable]
    public class QuestSave
    {
        public string id;
        public int count;
        public bool done;
    }

    /// <summary>Ce que la sauvegarde retient des grandes améliorations (dans LifeState.plus).</summary>
    [Serializable]
    public class PlusState
    {
        // Sac et outils
        public int bagLevel;
        public bool ironCan, spiritAxe, spiritPick;
        // Expérience
        public int xp;
        public int[] skills = new int[SkillCount];
        // Forêt profonde et donjons
        public bool rockBroken, bridgeBuilt, mistLifted;
        public List<int> chests = new List<int>();
        public int dungeonsDone;
        public int[] dungeonDay = new int[3];
        // Trésors et musée
        public bool mapFound;
        public int treasureStep;
        public List<int> found = new List<int>();   // trouvés, pas encore exposés
        public List<int> museum = new List<int>();  // exposés
        public int museumRewards, digDay, digMask;
        public List<int> ruinsSearched = new List<int>(); // lieux abandonnés déjà fouillés
        // Constructions
        public List<int> buildGoals = new List<int>(); // défis de bâtisseur réussis
        public int swingDay, taikoDay, fountainDay, wishDay;
        // Rimuru
        public int rimuruXp, rimuruChapter;
        public bool frostSword;
        // Villageois
        public List<CoupleSave> couples = new List<CoupleSave>();
        public int guestDay; // le jour où quelqu'un peut venir attendre devant une maison vide
        public int weekDone, weekIndex, boardDay, boardMask, rimuruSeen;
        public int rumorKind = -1, rumorDay, rumorLeft;
        public Vector2 rumorPos;
        public bool rumorHeard;
        // Fêtes, neige, yokai
        public int gamesDay, gamesMask, snowDay, fireDay;
        public int[] kills = new int[KillCount]; // sangliers, samouraïs, profondeurs, nuits rouges, onibi, puis les cinq créatures de la nuit
        public const int KillCount = 10;
        /// <summary>La case de « kills » pour cette sorte de yokai.</summary>
        public static int KillIndex(YokaiKind k) => k <= YokaiKind.Samourai ? (int)k : (int)k + 2;
        // Surprises du jour (voir Surprises)
        public int surprise, surpriseDay, surpriseStep, rabbitDay;
        public Vector2 surprisePos;
        public int redMoonDone;
        // Coop et courrier
        public int role, teamDoneDay, letterDay;

        // Les cinq épées trouvées (un bit chacune), et les deux nouveaux venus (Hayate, Sora)
        public int swordChests;
        // Les coffres scellés des grands yokai (un bit chacun), la meilleure pioche (0 = aucune, 5 = diamant) et l'étage le plus profond de la mine
        public int vaults, pickTier, mineDepth;
        public Villagers.FriendSave[] friends = { new Villagers.FriendSave(), new Villagers.FriendSave() };

        // L'armure : les pièces qu'on a, et celle portée à chaque emplacement (numéro + 1, 0 = rien)
        public List<int> armors = new List<int>();
        public int[] armorOn = new int[5];

        // Les quêtes des voyageurs et des autres mondes (voir SideQuests), les mondes visités et les grands ennemis vaincus
        public List<QuestSave> sideQuests = new List<QuestSave>();
        public bool ferrymanMet;
        public int worldsSeen, bossesDown, bossDay;
        public int[] dungeonBest = new int[3]; // meilleure difficulté réussie + 1

        // Les trois techniques équipées (numéro de la compétence + 1, 0 = vide), voir Techniques
        public int[] techs = new int[3];

        // Les métiers (voir Jobs) : expérience, métier principal (numéro + 1, 0 = aucun), et les commandes du jour
        public int[] jobXp = new int[Jobs.Count];
        public int jobMain, orderDay, orderMask;
        public int[] orderCount = new int[Jobs.Count];
        // Les armes améliorées et les runes posées (voir Upgrades)
        public int[] gearUp = new int[Upgrades.Slots], gearRune = new int[Upgrades.Slots], armorRune = new int[Upgrades.Slots];
        // La tour (meilleur étage), l'arène (rang atteint, victoires du jour) et le contrat de chasse du jour
        public int towerBest, arenaRank, arenaDay, arenaMask;
        public int huntDay, huntState, huntsDone, huntSeed;
        // La mine : événements déjà vécus aujourd'hui (un bit par étage et par sorte)
        public int mineEventDay, mineEvents;
        // Les lieux découverts dans les nouvelles terres (un bit chacun, voir BigMap)
        public int landsSeen;
        // Les missions et les trouvailles du jour dans ces terres (voir Decor/LandLife)
        public int biomeChests;  // les coffres anciens des biomes (un bit par coffre, voir Decor/Biomes)
        public int eventsDone;   // les événements réussis (voir WorldEvents)
        public int tripDay, tripState, tripCount, tripSeen, findMask;
        // Les mini-donjons des biomes (voir ZonesBiome) : réussis (un bit par biome) et le jour du dernier coffre
        public int biomeDungeons;
        public int[] biomeDungeonDay = new int[8];
        // Les trouvailles des biomes déjà prises aujourd'hui (îles, cercles de champignons, salles sous le sable : voir Decor/BiomeLife)
        public List<int> biomeFinds = new List<int>();
        public int biomeFindsDay;
        // La barque (0, 0 = au ponton) et le campement (voir Decor/Boat et Camp)
        public float boatX, boatY;
        public bool campSet;
        public float campX, campY;

        // Le brouillard de la carte : une case de 5 × 5 tuiles par bit (136 × 136 cases), voir Fog.cs
        public int[] fog = new int[Fog.Words];
        public bool fogReady;
        // La renommée dans chaque biome, les lettres des habitants lointains, les titres (voir Fame.cs)
        public int[] biomeRep = new int[8];
        public List<int> farMail = new List<int>();
        public int farMailDay;
        public int titlesWon, titleOn;
        // Les quêtes de la nuit (voir NightQuests.cs)
        public int nightQuest = -1, nightKey = -1, nightProgress, nightQuestsDone;
        public float nightX, nightY;
        // Les souvenirs du passé déjà revécus (un bit chacun), et le nombre de « Nouvelle partie + »
        public int memoriesSeen, ngPlus;
        // L'exploration des biomes (paliers déjà payés, voir Explore), les stèles lues, les passages des cascades trouvés
        // et les temples à énigmes réussis (un bit chacun, voir Landmarks), les messages en bouteille (voir Bottles)
        public int[] explored = new int[8];
        public int stelesRead, fallsFound, templesDone;
        public int bottleDay = -1, hideout = -1, bottlesRead, hideoutsDug;
        // La ville qui grandit (voir Town) : le rang du village (0 = hameau … 4 = capitale), et les piquets des habitants
        public int townRank, ordersDone, ordersDay = -1;
        public List<TownOrder> orders = new List<TownOrder>();
        // La bande (voir Band) : les coéquipiers, le niveau de la cabane (0 à 2), et le rival Kaguro
        public List<BandMember> band = new List<BandMember>();
        public int bandHut, rivalWins, rivalDay = -1;
        // Le combat (voir Parry, Elements, KuramaUltimate, Hunts) : messages déjà vus, primes et embuscades
        public bool elementsTold, ultimateTold;
        public int parries, ambushesWon;
        public int wantedDay = -1, wantedState, wantedSeed, wantedDone;
        public int tallyWeek = -1, tallyKind, tallyCount;
        // La fenêtre de construction (voir BuildMode) : les dernières constructions posées, et celles déjà regardées
        public List<int> buildRecent = new List<int>();
        public List<int> buildSeen = new List<int>();
        public bool buildSeenInit;
        // La nature (voir Decor/Nature, Wildlife, Hamlets) : curiosités du jour, animaux rencontrés, villages découverts
        public int curioDay = -1;
        public List<int> curioDone = new List<int>();
        public List<int> animalsSeen = new List<int>();
        public int hamletsFound, hamletDay = -1, hamletDone;

        // Les grandes cités et la guerre (voir Decor/Cities, War, GreatEvents)
        public int citiesFound, cityDay = -1, cityDone;
        public int warWon, invasionsWon, warMedals;
        // Les grands événements (voir GreatEvents) : éclipse et yokai chatoyants, voleur, chasse au trésor, étoile tombée,
        // marché de nuit, créature dorée, chroniques ; et les fêtes des biomes (BiomeFestivals)
        public List<int> shinies = new List<int>();
        public int shinyCount, eclipses, thievesCaught, starsMined, marketVisits;
        public int trailStep = -1, trailSeed, trailsDone;
        public List<int> goldenSeen = new List<int>();
        public int chronicle = -1, chronicleStep, chroniclesDone;
        public List<int> festSeen = new List<int>();
        public int festDay = -1, festMask;
        // Le guide du journal (voir Guide) : les fiches découvertes, un bit chacune (-1 = pas encore regardé)
        public int guideKnown = -1;

        /// <summary>Les 12 premières compétences sont des talents, les suivantes des techniques.</summary>
        public const int PassiveCount = 12, SkillCount = 24;

        /// <summary>Après un chargement : des listes et tableaux toujours valides.</summary>
        public void Fix()
        {
            if (skills == null || skills.Length != SkillCount) Array.Resize(ref skills, SkillCount);
            if (techs == null || techs.Length != 3) Array.Resize(ref techs, 3);
            if (dungeonDay == null || dungeonDay.Length != 3) Array.Resize(ref dungeonDay, 3);
            if (jobXp == null || jobXp.Length != Jobs.Count) Array.Resize(ref jobXp, Jobs.Count);
            if (orderCount == null || orderCount.Length != Jobs.Count) Array.Resize(ref orderCount, Jobs.Count);
            if (gearUp == null || gearUp.Length != Upgrades.Slots) Array.Resize(ref gearUp, Upgrades.Slots);
            if (gearRune == null || gearRune.Length != Upgrades.Slots) Array.Resize(ref gearRune, Upgrades.Slots);
            if (armorRune == null || armorRune.Length != Upgrades.Slots) Array.Resize(ref armorRune, Upgrades.Slots);
            if (kills == null || kills.Length != KillCount) Array.Resize(ref kills, KillCount);
            if (friends == null || friends.Length != 2) Array.Resize(ref friends, 2);
            for (int i = 0; i < friends.Length; i++) if (friends[i] == null) friends[i] = new Villagers.FriendSave();
            if (chests == null) chests = new List<int>();
            if (found == null) found = new List<int>();
            if (museum == null) museum = new List<int>();
            if (ruinsSearched == null) ruinsSearched = new List<int>();
            if (buildGoals == null) buildGoals = new List<int>();
            if (couples == null) couples = new List<CoupleSave>();
            if (armors == null) armors = new List<int>();
            if (armorOn == null || armorOn.Length != 5) Array.Resize(ref armorOn, 5);
            if (sideQuests == null) sideQuests = new List<QuestSave>();
            if (dungeonBest == null || dungeonBest.Length != 3) Array.Resize(ref dungeonBest, 3);
            if (biomeDungeonDay == null || biomeDungeonDay.Length != 8) Array.Resize(ref biomeDungeonDay, 8);
            if (biomeFinds == null) biomeFinds = new List<int>();
            fog = Fog.Upgrade(fog); // l'ancienne carte (plus petite) est recopiée au milieu de la nouvelle
            if (biomeRep == null || biomeRep.Length != 8) Array.Resize(ref biomeRep, 8);
            if (farMail == null) farMail = new List<int>();
            if (explored == null || explored.Length != 8) Array.Resize(ref explored, 8);
            if (orders == null) orders = new List<TownOrder>();
            orders.RemoveAll(o => o == null);
            if (band == null) band = new List<BandMember>();
            band.RemoveAll(m => m == null || string.IsNullOrEmpty(m.name));
            foreach (var m in band)
            {
                m.level = Mathf.Clamp(m.level, 1, Band.MaxLevel);
                m.talent = Mathf.Clamp(m.talent, 0, Band.Talents.Length - 1);
                m.mission = Mathf.Clamp(m.mission, -1, 7);
            }
            bandHut = Mathf.Clamp(bandHut, 0, 2);
            if (buildRecent == null) buildRecent = new List<int>();
            if (buildSeen == null) buildSeen = new List<int>();
            if (curioDone == null) curioDone = new List<int>();
            if (animalsSeen == null) animalsSeen = new List<int>();
            if (shinies == null) shinies = new List<int>();
            if (goldenSeen == null) goldenSeen = new List<int>();
            if (festSeen == null) festSeen = new List<int>();
        }
    }

    /// <summary>Raccourcis communs aux scripts de ce dossier.</summary>
    public static class P
    {
        public static PlusState S => LifeManager.State.plus;
        public static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;
        public static Inventory Inv => Player != null ? Player.Inventory : null;
        public static VillageGame Game => VillageGame.Instance;
        public static bool Started => Save.SaveSystem.Instance != null && Save.SaveSystem.Instance.GameStarted;

        /// <summary>Le joueur est dehors, au village.</summary>
        public static bool Outside => !Interiors.InteriorManager.Inside && !CaveDungeon.InCave && !Realms.RealmManager.InRealm && !Zones.InZone;

        /// <summary>Une petite scène est en cours.</summary>
        public static bool Busy => SceneUI.Playing;

        public static void Say(string who, string text, float seconds = 6f) => HUD.Instance?.ShowDialogue(who, text, seconds);
        public static void Toast(string text, float seconds = 3f) => HUD.Instance?.Toast(text, seconds);

        /// <summary>Donne des objets ; ce qui ne rentre pas dans le sac part dans le coffre partagé.</summary>
        public static void Give(ItemId id, int n)
        {
            if (Inv != null) LifeStorage.Put(id, Inv.Add(id, n));
        }

        /// <summary>Rend un objet de la scène utilisable avec le bouton d'action.</summary>
        public static StoryProp Prop(GameObject go, Func<PlayerInteractor, string> hint, Func<PlayerInteractor, bool> use, float triggerRadius = 0f)
        {
            if (triggerRadius > 0f)
            {
                var c = go.AddComponent<CircleCollider2D>();
                c.isTrigger = true;
                c.radius = triggerRadius;
                c.offset = new Vector2(0f, 0.2f);
            }
            var prop = go.AddComponent<StoryProp>();
            prop.hint = hint;
            prop.use = use;
            return prop;
        }

        public static void Solid(GameObject go, float width, float height = 0.5f)
        {
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(width, height);
            b.offset = new Vector2(0f, height / 2f);
        }

        public static void Teleport(Vector2 pos)
        {
            var p = Player;
            if (p == null) return;
            p.transform.position = pos;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
            UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>()?.Snap();
        }

        /// <summary>Retire les arbres, rochers et buissons autour d'un point de la carte.</summary>
        public static void ClearAround(Vector2 pos, float radius, bool bushes = false)
        {
            foreach (var h in Harvestable.All.ToArray())
                if (h != null && Vector2.Distance(h.transform.position, pos) < radius) UnityEngine.Object.Destroy(h.gameObject);
            if (!bushes) return;
            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
                if ((sr.name == "Buisson" || sr.name == "Grand arbre") && Vector2.Distance(sr.transform.position, pos) < radius) sr.gameObject.SetActive(false);
        }

        /// <summary>Une touche par sa lettre, quelle que soit la disposition du clavier (AZERTY, QWERTY…).</summary>
        public static bool Pressed(string letter)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            KeyControl key = kb.FindKeyOnCurrentKeyboardLayout(letter);
            return key != null && key.wasPressedThisFrame;
        }

        /// <summary>Un nombre stable tiré d'un texte (le même à chaque partie, sur toutes les machines).</summary>
        public static int Hash(string s)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in s ?? "") h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }
    }

    // ====================================================================== Compétences

    public enum Skill { Coeur, Force, Dash, DoubleCoup, Pas, Recolte, Peche, Garde, LameVive, SecondSouffle, Esprit, Ames,
        Tourbillon, Croissant, Dragon, Source, Bouclier, Renaissance, PasOmbre, Foudre, Temps, Racines, PluieDeFeu, Meute } // toujours ajouter à la fin : la sauvegarde garde les numéros

    /// <summary>
    /// L'expérience du joueur : on en gagne en combattant, en récoltant, en pêchant et en finissant des quêtes.
    /// Chaque niveau donne un point à dépenser dans le Journal (J), onglet Compétences.
    /// </summary>
    public static class Skills
    {
        public class Info { public string name, effect; public int max; }

        /// <summary>L'arbre : 4 branches, 3 étages (du tronc vers la cime). Il faut un rang en dessous pour monter.</summary>
        public static readonly string[] Branches = { "Combat", "Vie", "Vent", "Village" };
        public static readonly Skill[,] Tree =
        {
            { Skill.Force, Skill.DoubleCoup, Skill.LameVive },
            { Skill.Coeur, Skill.Garde, Skill.SecondSouffle },
            { Skill.Pas, Skill.Dash, Skill.Esprit },
            { Skill.Recolte, Skill.Peche, Skill.Ames },
        };

        /// <summary>La compétence juste en dessous dans l'arbre (null = au pied de la branche).</summary>
        public static Skill? Before(Skill s)
        {
            var tree = Techniques.Is(s) ? Techniques.Tree : Tree;
            for (int b = 0; b < 4; b++) for (int i = 1; i < 3; i++) if (tree[b, i] == s) return tree[b, i - 1];
            return null;
        }

        /// <summary>Peut-on l'apprendre ? (une compétence déjà commencée reste ouverte)</summary>
        public static bool Unlocked(Skill s) => Rank(s) > 0 || Before(s) == null || Rank(Before(s).Value) > 0;

        public static readonly Info[] All =
        {
            new Info { name = "Cœur vaillant", effect = "+1 cœur par rang", max = 3 },
            new Info { name = "Bras fort", effect = "+1 dégât par rang", max = 2 },
            new Info { name = "Pas d'ombre", effect = "l'esquive (Maj ou bouton Esquive) se recharge plus vite, à chaque rang", max = 2 },
            new Info { name = "Double coup", effect = "+20 % de chance de frapper deux fois, par rang", max = 3 },
            new Info { name = "Pieds légers", effect = "+5 % de vitesse par rang", max = 3 },
            new Info { name = "Main verte", effect = "+15 % de chance d'une ressource en plus, par rang", max = 3 },
            new Info { name = "Patience du pêcheur", effect = "plus de temps pour ferrer, et plus de koïs", max = 2 },
            new Info { name = "Peau de pierre", effect = "chaque coup fait un peu moins mal", max = 1 },
            new Info { name = "Lame vive", effect = "les coups de sabre s'enchaînent 8 % plus vite, par rang", max = 2 },
            new Info { name = "Second souffle", effect = "chaque yokai apaisé te rend un quart de cœur", max = 1 },
            new Info { name = "Souffle d'esprit", effect = "le coup spécial (R) revient 15 % plus vite, par rang", max = 2 },
            new Info { name = "Ami des âmes", effect = "+20 % de chance d'une âme de yokai en plus, par rang", max = 2 },
            // Les techniques (à déclencher), dans l'ordre de l'énumération
            new Info { name = "Tourbillon", effect = "tu tournes sur toi-même et frappes tout autour, sans t'arrêter de courir. Plus de tours à chaque rang", max = 3 },
            new Info { name = "Lames de vent", effect = "des croissants tranchants partent tout droit et traversent les ennemis. Un de plus par rang", max = 3 },
            new Info { name = "Colère du dragon", effect = "un dragon de feu ondule devant toi, explose huit fois et brûle tout sur son passage", max = 3 },
            new Info { name = "Source claire", effect = "tes cœurs reviennent peu à peu (environ deux, et presque un de plus par rang)", max = 3 },
            new Info { name = "Bouclier d'esprit", effect = "plus rien ne te touche pendant 3 secondes, et une de plus par rang", max = 3 },
            new Info { name = "Renaissance", effect = "pendant 45 secondes ou plus, si tu tombes, tu te relèves dans les flammes avec la moitié de tes cœurs", max = 3 },
            new Info { name = "Pas de l'ombre", effect = "tu réapparais dans le dos de l'ennemi le plus proche, avec un coup terrible", max = 3 },
            new Info { name = "Foudre", effect = "des éclairs tombent sur les ennemis proches. Deux de plus par rang", max = 3 },
            new Info { name = "Temps suspendu", effect = "tous les ennemis ralentissent et leurs tirs s'éteignent, pendant 4 secondes ou plus", max = 3 },
            new Info { name = "Racines", effect = "des racines jaillissent sous l'ennemi, le retiennent et le blessent pendant 4 secondes", max = 3 },
            new Info { name = "Pluie de braises", effect = "Kurama fait pleuvoir du feu sur tes ennemis. Trois braises de plus par rang", max = 3 },
            new Info { name = "Meute de lumière", effect = "trois renards de lumière ou plus courent mordre tes ennemis pendant 9 secondes", max = 3 },
        };

        public static int Rank(Skill s) => P.S.skills[(int)s];

        /// <summary>Expérience totale nécessaire pour atteindre ce niveau.</summary>
        static int Needed(int level) => 15 * level * (level - 1);

        public static int Level
        {
            get
            {
                int l = 1;
                while (l < 60 && P.S.xp >= Needed(l + 1)) l++;
                return l;
            }
        }

        static int Spent { get { int n = 0; foreach (var r in P.S.skills) n += r; return n; } }
        /// <summary>Où on en est entre ce niveau et le suivant (0 à 1).</summary>
        public static float LevelProgress => Mathf.InverseLerp(Needed(Level), Needed(Level + 1), P.S.xp);
        public static string XpText => $"{P.S.xp - Needed(Level)} / {Needed(Level + 1) - Needed(Level)}";
        public static int Points => Mathf.Max(0, Level - 1 - Spent);
        public static string Progress => $"Niveau {Level}  ·  expérience {P.S.xp}/{Needed(Level + 1)}  ·  {Points} point(s) à dépenser";

        public static void AddXp(int amount)
        {
            if (amount <= 0 || !P.Started) return;
            int before = Level;
            P.S.xp += amount;
            if (Level <= before) return;
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"Niveau {Level} ! Un point de compétence à dépenser (Journal → Compétences)", 4f);
        }

        public static void Buy(Skill s)
        {
            if (!Unlocked(s)) { P.Toast($"Apprends d'abord : {All[(int)Before(s).Value].name}."); return; }
            if (Points <= 0) { P.Toast("Pas de point à dépenser pour l'instant."); return; }
            if (Rank(s) >= All[(int)s].max) { P.Toast("Cette compétence est déjà au maximum."); return; }
            P.S.skills[(int)s]++;
            if (Techniques.Is(s) && Rank(s) == 1) Techniques.Learned(s);
            AudioManager.Play(Sfx.Build);
            Spirits.KitsuPowers.Apply();
        }

        // Lus par KitsuPowers.Apply, qui règle la vitesse et les cœurs au même endroit
        public static float SpeedFactor => 1f + 0.05f * Rank(Skill.Pas) + (Roles.Is(Role.Explorateur) ? 0.1f : 0f) + (Villagers.Friends.WindLesson ? 0.05f : 0f) + Arsenal.Speed + 0.03f * Upgrades.Worn(Rune.Vent);
        public static int ExtraHearts => Rank(Skill.Coeur) + (Roles.Is(Role.Gardien) ? 1 : 0) + (Villagers.Friends.StarBlessing ? 1 : 0) + Arsenal.Hearts + Jobs.Hearts + Upgrades.Worn(Rune.Vie);
        public static int Damage => 1 + Rank(Skill.Force) + (P.S.frostSword ? 1 : 0) + (Roles.Is(Role.Explorateur) ? 1 : 0) + Arsenal.Damage + Jobs.Damage + Upgrades.Worn(Rune.Force);

        /// <summary>Les dégâts d'un coup, avec la chance de double coup.</summary>
        public static int RollDamage() => Damage * (UnityEngine.Random.value < 0.2f * Rank(Skill.DoubleCoup) || Arsenal.Critical ? 2 : 1);
    }

    // ====================================================================== Rôles en coop

    public enum Role { Aucun, Batisseur, Explorateur, Fermier, Gardien }

    /// <summary>En coop, chacun choisit un rôle (Journal → Coop). Les bonus ne marchent qu'à plusieurs.</summary>
    public static class Roles
    {
        public static readonly string[] Names = { "Aucun", "Bâtisseur", "Explorateur", "Fermier", "Gardien" };
        public static readonly string[] Effects =
        {
            "pas de bonus",
            "un quart des matériaux revient à chaque construction",
            "plus rapide, et +1 dégât",
            "+1 à chaque récolte des parcelles",
            "un cœur de plus, et les coups font moins mal",
        };

        public static Role Current => (Role)Mathf.Clamp(P.S.role, 0, 4);
        public static bool Is(Role r) => Network.NetSession.Active && Current == r;
    }
}
