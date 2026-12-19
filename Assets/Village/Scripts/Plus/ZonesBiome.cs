using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Decor;
using Village.Player;
using Village.Realms;
using Village.Story;

namespace Village.Plus
{
    /// <summary>
    /// Les huit mini-donjons des biomes (un par biome, entrée dans BiomeMap.Dungeons).
    /// Trois salles : une énigme, les gardiens, puis le grand yokai du biome et son coffre.
    /// La première victoire donne le trophée du boss ; ensuite, le coffre se remplit une fois par jour.
    /// Comme les autres donjons : la zone est refaite à chaque visite, le temps du village s'arrête, et c'est en solo.
    /// L'ordre suit toujours celui des biomes (côte, érables, neiges, champignons, marais, jungle, désert, cendres).
    /// </summary>
    public partial class Zones
    {
        public static readonly string[] BiomeDungeonNames =
        {
            "L'épave engloutie", "Le sanctuaire rouge", "La grotte de glace", "Le terrier des spores",
            "La hutte noyée", "Le temple des lianes", "La pyramide des sables", "La forge éteinte",
        };

        /// <summary>Les grands yokai des biomes (dessins : Realms/BiomeBossArt). Pas dans CreatureDatabase.Bosses : ils n'ont pas de numéro dans la sauvegarde.</summary>
        public static readonly CreatureInfo[] BiomeBosses =
        {
            new CreatureInfo { id = "Kanigami", name = "Kanigami, le crabe-roi", hp = 90, damage = 3, speed = 2f, size = 3.6f, world = "biome", moves = new[] { Move.Charge, Move.Onde, Move.Appel, Move.Ligne }, color = new Color(1f, 0.48f, 0.35f) },
            new CreatureInfo { id = "Koyo", name = "Kōyō, le cerf d'érable", hp = 90, damage = 3, speed = 2.8f, size = 4f, world = "biome", moves = new[] { Move.Charge, Move.Pluie, Move.Eventail, Move.Spirale }, color = new Color(1f, 0.54f, 0.23f) },
            new CreatureInfo { id = "Hyoga", name = "Hyōga, le loup des glaces", hp = 100, damage = 3, speed = 3f, size = 3.6f, world = "biome", moves = new[] { Move.Charge, Move.Gel, Move.Bond, Move.Souffle }, color = new Color(0.64f, 0.9f, 1f) },
            new CreatureInfo { id = "Kinokobo", name = "Kinokobō, le moine-champignon", hp = 100, damage = 3, speed = 1.8f, size = 4.2f, world = "biome", moves = new[] { Move.Pluie, Move.Onde, Move.Appel, Move.Toile }, color = new Color(0.75f, 0.54f, 1f) },
            new CreatureInfo { id = "Ogama", name = "Ōgama, le crapaud géant", hp = 110, damage = 4, speed = 1.8f, size = 4f, world = "biome", moves = new[] { Move.Bond, Move.Tir, Move.Onde, Move.Appel }, color = new Color(0.6f, 0.85f, 0.3f) },
            new CreatureInfo { id = "Shojo", name = "Shōjō, le singe rouge", hp = 110, damage = 4, speed = 3f, size = 4f, world = "biome", moves = new[] { Move.Bond, Move.Eventail, Move.Ombre, Move.Pluie }, color = new Color(1f, 0.35f, 0.3f) },
            new CreatureInfo { id = "Sunagami", name = "Sunagami, le scarabée des sables", hp = 120, damage = 4, speed = 2.2f, size = 4f, world = "biome", moves = new[] { Move.Charge, Move.Ligne, Move.Spirale, Move.Onde }, color = new Color(1f, 0.76f, 0.3f) },
            new CreatureInfo { id = "Hinezumi", name = "Hinezumi, le rat de feu", hp = 120, damage = 4, speed = 3.2f, size = 3.6f, world = "biome", moves = new[] { Move.Charge, Move.Souffle, Move.Pluie, Move.Spirale }, color = new Color(1f, 0.42f, 0.14f) },
        };

        /// <summary>Les petites créatures qu'appelle chaque boss (Move.Appel).</summary>
        static readonly string[] BiomeMinions = { "Pinceroc", "Plumeau", "Givrelune", "Champidou", "Gobeflaque", "Noctille", "Cailloupin", "Braselin" };

        static readonly ItemId[] BiomeTrophies =
        {
            ItemId.TropheePince, ItemId.TropheeBois, ItemId.TropheeCroc, ItemId.TropheeChapeau,
            ItemId.TropheeCrapaud, ItemId.TropheeMasque, ItemId.TropheeScarabee, ItemId.TropheeQueue,
        };

        static readonly ItemId[] BiomeLoot = { ItemId.Perle, ItemId.Cristal, ItemId.GlaceEternelle, ItemId.GraineLune, ItemId.Minerai, ItemId.AmeYokai, ItemId.MineraiOr, ItemId.PierreFeu };

        static readonly string[] GateColors = { "3f7a8f", "a8402e", "8fb4d0", "6a5aa0", "4f6a4a", "3f7a3a", "c9a06a", "5a4c52" };

        static readonly Color[] BiomeLights =
        {
            new Color(0.45f, 0.6f, 0.7f), new Color(0.75f, 0.5f, 0.4f), new Color(0.6f, 0.75f, 0.95f), new Color(0.35f, 0.3f, 0.5f),
            new Color(0.45f, 0.55f, 0.4f), new Color(0.45f, 0.65f, 0.4f), new Color(0.85f, 0.7f, 0.5f), new Color(0.7f, 0.4f, 0.35f),
        };

        static readonly Color[] GuardTints =
        {
            new Color(0.6f, 0.85f, 1f), new Color(1f, 0.65f, 0.45f), new Color(0.7f, 0.9f, 1f), new Color(0.8f, 0.6f, 1f),
            new Color(0.65f, 0.85f, 0.55f), new Color(0.6f, 1f, 0.6f), new Color(1f, 0.85f, 0.5f), new Color(1f, 0.55f, 0.4f),
        };

        static readonly YokaiKind[][] GuardKinds =
        {
            new[] { YokaiKind.Kappa, YokaiKind.Kappa, YokaiKind.Samourai },
            new[] { YokaiKind.Tengu, YokaiKind.Lanterne, YokaiKind.Samourai },
            new[] { YokaiKind.Sanglier, YokaiKind.Onibi, YokaiKind.Samourai },
            new[] { YokaiKind.Parapluie, YokaiKind.Parapluie, YokaiKind.Samourai },
            new[] { YokaiKind.Kappa, YokaiKind.Onibi, YokaiKind.Oni },
            new[] { YokaiKind.Tengu, YokaiKind.Sanglier, YokaiKind.Samourai },
            new[] { YokaiKind.Sanglier, YokaiKind.Onibi, YokaiKind.Samourai },
            new[] { YokaiKind.Onibi, YokaiKind.Onibi, YokaiKind.Oni },
        };

        static readonly string[] BiomeSteles =
        {
            "« Le navire a sombré, mais sa cargaison roule encore. Trois tonneaux, trois dalles. Pousse, ne tire pas. Le levier remet tout en place. »",
            "« Cinq lanternes rouges pour les esprits de l'automne. Toucher l'une réveille aussi ses deux voisines… ou les endort. Que toutes brillent ! »",
            "« La glace chante. Écoute le grand cristal, regarde les dalles s'éveiller, puis réveille-les dans le même ordre. »",
            "« Quatre champignons dorment dans le noir. Réveille-les tous avant que le premier ne se rendorme. »",
            "« La grenouille de pierre coasse une chanson. Écoute-la, puis réveille les dalles dans le même ordre. »",
            "« Derrière les lianes dorment trois leviers. Le soleil se lève, la lune le suit, l'étoile ferme la marche. »",
            "« Le roi des sables a caché trois blocs. Pousse-les sur les dalles. Le levier remet tout en place. »",
            "« La forge dort depuis cent ans. Cinq braseros en cercle : toucher l'un réveille ses voisins… ou les endort. Que tous brûlent ! »",
        };

        static readonly string[] BossIntros =
        {
            "Une pince énorme sort de l'épave. « Ce trésor est à moi ! Personne ne touche à ma coque ! »",
            "Les feuilles rouges tourbillonnent. Un grand cerf aux bois de flammes baisse la tête vers toi.",
            "Un hurlement fait trembler la glace. Un loup blanc, gros comme une maison, montre ses crocs.",
            "« Dooors… dooors, petit… » Un moine-champignon frappe le sol de son bâton. Des spores volent partout.",
            "Une bulle éclate dans la vase. Un crapaud géant ouvre un œil, puis l'autre. « CROOOOA. »",
            "Un rire résonne dans les arbres. Un singe rouge masqué saute de liane en liane. « Tu veux jouer ? »",
            "Le sable se soulève. Un scarabée d'or, brillant comme le soleil, sort de la terre.",
            "Les braseros s'embrasent d'un coup. Un rat de feu traverse la forge en laissant une traînée de flammes.",
        };

        const int BW = 56, Split2 = 35; // trois salles : 0 à 17, 17 à 35, 35 à 56

        int biome;
        GameObject bossDoor;
        RealmCreature bossFoe;
        bool bossListening;

        static Vector2 BiomeReturn => BiomeMap.Dungeons[Instance != null ? Instance.biome : 0] + new Vector2(0f, -1.6f);
        Color BiomeLight => BiomeLights[biome];

        /// <summary>L'entrée du donjon (aussi sur la carte).</summary>
        public static Sprite GateSprite(int i) => PlusArt.Door(GateColors[i]);

        public static bool BiomeDone(int i) => (P.S.biomeDungeons & (1 << i)) != 0;

        public static int BiomeDoneCount
        {
            get { int n = 0; for (int i = 0; i < 8; i++) if (BiomeDone(i)) n++; return n; }
        }

        // ------------------------------------------------------------------ Les entrées, dans les biomes

        void BuildBiomeGates()
        {
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                var gate = P.Game.CreateSprite(BiomeDungeonNames[i], GateSprite(i), BiomeMap.Dungeons[i], transform);
                P.Solid(gate.gameObject, 2f, 0.5f);
                P.Prop(gate.gameObject, p => $"Entrer : {BiomeDungeonNames[k]}" + (BiomeDone(k) ? " (réussi)" : ""), p => { EnterBiome(k); return true; });
            }
        }

        public static void EnterBiome(int i)
        {
            if (Instance == null) return;
            if (Network.NetSession.Active) { P.Toast("Les donjons des biomes se visitent en solo pour l'instant.", 4f); return; }
            if (CaveDungeon.InCave || RealmManager.InRealm) return;
            Instance.biome = Mathf.Clamp(i, 0, 7);
            Instance.DoEnter(ZoneKind.Biome);
            P.Toast(BiomeDungeonNames[Instance.biome], 3f);
        }

        // ------------------------------------------------------------------ Construire le donjon

        void BuildBiomeDungeon()
        {
            int b = biome;
            area = new RealmArea(BiomeDungeonNames[b], origin, BiomeDungeonArt.Floor(b, BW, DH), BW, DH);
            Sprite wall = BiomeDungeonArt.WallRock(b);
            Wall(Split, DH, GapFrom, GapTo, wall);
            Wall(Split2, DH, GapFrom, GapTo, wall);

            var exit = Put("Sortie", StoryWorld.Stairs(true), At(3f, 0.25f), 0f, -40);
            P.Prop(exit.gameObject, p => "Ressortir dehors", p => { ExitToVillage(); return true; }, 1f);
            area.Reserve(At(3f, 2.5f));

            var seal = Put("Porte scellée", StoryWorld.Seal(), At(Split + 0.5f, GapFrom));
            P.Solid(seal.gameObject, 1.2f, GapTo - GapFrom);
            door = seal.gameObject;
            var seal2 = Put("Porte du gardien", StoryWorld.Seal(), At(Split2 + 0.5f, GapFrom));
            P.Solid(seal2.gameObject, 1.2f, GapTo - GapFrom);
            seal2.color = Color.Lerp(Color.white, BiomeBosses[b].color, 0.45f);
            bossDoor = seal2.gameObject;

            var stele = Put("Stèle", StoryWorld.Stele(), At(6f, 2.5f), 0.8f);
            P.Prop(stele.gameObject, p => "Lire la stèle", p => { P.Say("Stèle gravée", BiomeSteles[b], 8f); return true; });

            switch (b)
            {
                case 0: PushRoom(BiomeDungeonArt.Barrel(), "Tonneau", BiomeArt.Rock(1)); break;
                case 1: RingRoom(BiomeDungeonArt.RedLantern, "Lanterne rouge", "Toucher la lanterne", new Color(1f, 0.45f, 0.3f)); break;
                case 2: MelodyRoom(StoryWorld.Crystal(), "Cristal qui chante", "Toucher le grand cristal (écouter la mélodie)", 5); break;
                case 3: SporeRoom(); break;
                case 4: MelodyRoom(GameArt.Building(BuildingId.StatueGrenouille), "Grenouille de pierre", "Caresser la grenouille (écouter sa chanson)", 4); break;
                case 5: VineRoom(); break;
                case 6: PushRoom(BiomeDungeonArt.Sandstone(), "Bloc de grès", BiomeArt.Rock(0)); break;
                default: RingRoom(StoryWorld.Brazier, "Brasero éteint", "Toucher le brasero", new Color(1f, 0.55f, 0.25f)); break;
            }

            // Des torches au bord de l'énigme (pas dans le noir des spores, ni à côté des braseros de la forge)
            if (b != 3 && b != 7)
                foreach (float y in new[] { 5f, 13f }) Put("Torche", StoryWorld.Brazier(true), At(Split - 1.5f, y), 0.6f);
            foreach (var c in new[] { new Vector2(37.5f, 3f), new Vector2(54f, 3f), new Vector2(37.5f, 15f), new Vector2(54f, 15f) })
                Put("Brasero", StoryWorld.Brazier(true), At(c.x, c.y), 0.6f);
            Color glow = Color.Lerp(new Color(1f, 0.65f, 0.4f), BiomeBosses[b].color, 0.5f);
            Glow(Root, At(Split - 1.5f, 9f), new Color(1f, 0.6f, 0.3f), 6f, b == 3 ? 0.25f : 0.7f);
            Glow(Root, At(26f, 9f), glow, 7f, 0.7f);
            Glow(Root, At(46f, 9f), glow, 9f, 0.8f);

            // Le décor : jamais dans la salle de l'énigme, ni sur les passages, ni là où se bat le boss
            for (int x = 1; x < Split; x++) for (int y = 2; y < 17; y++) area.Reserve(At(x, y));
            for (int x = Split; x <= Split2 + 2; x += 2) area.Reserve(At(x, 9f));
            for (int x = 39; x < 54; x += 2) for (int y = 4; y < 15; y += 2) area.Reserve(At(x, y));
            area.Scatter(wall, 6, true, 0.6f, 900 + b);
            area.Scatter(BiomeDungeonArt.Small(b, 0), 8, false, 0.6f, 910 + b);
            area.Scatter(BiomeDungeonArt.Small(b, 1), 6, false, 0.6f, 920 + b);
        }

        void ClearBiome()
        {
            StopBossListening();
            bossFoe = null;
            bossDoor = null;
            shrooms.Clear();
            levers.Clear();
            leverStep = 0;
        }

        void StopBossListening()
        {
            if (!bossListening) return;
            RealmCreature.Defeated -= OnBiomeBossDown;
            bossListening = false;
        }

        // ------------------------------------------------------------------ Les gardiens, puis le boss

        IEnumerator BiomeGuards()
        {
            while (P.Player != null && P.Player.transform.position.x < origin.x + Split + 2f) yield return null;
            AudioManager.Play(Sfx.YokaiDie);
            var kinds = GuardKinds[biome];
            var tint = GuardTints[biome];
            Foe(kinds[0], At(26f, 5f), tint, 4);
            Foe(kinds[1], At(26f, 13f), tint, 4);
            Foe(kinds[2], At(31f, 9f), tint, kinds[2] == YokaiKind.Oni ? 0 : 8);
            P.Toast("Les gardiens du donjon attaquent !", 3f);
            onCleared = OpenBossDoor;
            if (guardians.Count == 0) OpenBossDoor();
        }

        void OpenBossDoor()
        {
            if (bossDoor == null) return;
            Destroy(bossDoor);
            bossDoor = null;
            AudioManager.Play(Sfx.Build);
            P.Say("La dernière porte s'ouvre", "Un grondement monte de la salle du fond. Quelque chose de très grand t'attend…", 4f);
            StartCoroutine(BossFight());
        }

        IEnumerator BossFight()
        {
            while (P.Player != null && P.Player.transform.position.x < origin.x + Split2 + 2.5f) yield return null;
            if (P.Player == null || area == null) yield break;
            var info = BiomeBosses[biome];
            Vector2 at = At(47f, 9f);
            CombatFx.Shake(0.4f);
            AudioManager.Play(Sfx.Drum);
            Weapons.Wave(at, 4f, info.color, 0.6f);
            Sparkles.Burst(at + new Vector2(0f, 1f), new[] { info.color, Color.white }, 40, 7f, 1f);
            // Déjà battu : il revient un peu plus solide
            bossFoe = RealmCreature.Spawn(info, CreatureMode.Boss, at, Root, BiomeDone(biome) ? 1.25f : 1f, 1f);
            bossFoe.sight = 30f;
            bossFoe.minion = CreatureDatabase.Get(BiomeMinions[biome]);
            if (!bossListening) { RealmCreature.Defeated += OnBiomeBossDown; bossListening = true; }
            P.Say(info.name, BossIntros[biome], 5f);
        }

        void OnBiomeBossDown(RealmCreature c)
        {
            if (this == null || !inside || area == null || c == null || c != bossFoe) return;
            bossFoe = null;
            StopBossListening();
            foreach (var other in new List<RealmCreature>(RealmCreature.All))
                if (other != null && other != c && other.mode == CreatureMode.Hostile && other.transform.IsChildOf(Root)) other.Remove();
            Skills.AddXp(50);
            Jobs.Gain(Job.Combat, 45);
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"{c.info.name.Split(',')[0]} est vaincu ! Un coffre apparaît.", 4f);
            var chest = area.AddChest(At(46f, 9f), OpenBiomeChest);
            Glow(chest.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 2.5f, 1f);
        }

        void OpenBiomeChest(PlayerInteractor p)
        {
            int b = biome;
            bool first = !BiomeDone(b);
            if (!first && S.biomeDungeonDay[b] == Life.LifeManager.Day)
            {
                P.Toast("Le coffre est vide : il se remplit une fois par jour.", 4f);
                return;
            }
            S.biomeDungeonDay[b] = Life.LifeManager.Day;
            AudioManager.Play(Sfx.Coin);
            var loot = BiomeLoot[b];
            if (!first)
            {
                p.Inventory.AddCoins(80);
                P.Give(loot, 2);
                P.Give(ItemId.Cristal, 1);
                Skills.AddXp(15);
                P.Toast($"+80 pièces, +2 {ItemDatabase.Name(loot)}, +1 cristal d'esprit", 4f);
                return;
            }
            S.biomeDungeons |= 1 << b;
            Fame.Gain(b, 30);
            p.Inventory.AddCoins(250);
            P.Give(BiomeTrophies[b], 1);
            P.Give(loot, 4);
            P.Give(ItemId.Diamant, 1);
            Skills.AddXp(40);
            int n = BiomeDoneCount;
            string all = "";
            if (n == 8) { P.Give(ItemId.Diamant, 5); all = "\nLes huit donjons des biomes sont réussis ! +5 diamants"; }
            Sparkles.Burst(At(46f, 10f), Sparkles.Party, 40, 6f, 1.2f, 4f);
            P.Say($"{BiomeDungeonNames[b]} : réussi !",
                $"+250 pièces, +4 {ItemDatabase.Name(loot)}, +1 diamant, et le trophée du boss : {ItemDatabase.Name(BiomeTrophies[b])} ! ({n}/8 donjons des biomes){all}\nLe coffre se remplira à nouveau demain.", 9f);
        }

        // ------------------------------------------------------------------ Le terrier des spores : réveiller quatre champignons à temps

        const float ShroomTime = 40f;
        static readonly Vector2[] ShroomSpots =
        {
            new Vector2(3.5f, 13.5f), new Vector2(8f, 15f), new Vector2(14f, 14f), new Vector2(4f, 8f),
            new Vector2(12.5f, 10f), new Vector2(14.5f, 4.5f), new Vector2(9.5f, 6f),
        };
        readonly List<(SpriteRenderer sr, Light2D light)> shrooms = new List<(SpriteRenderer, Light2D)>();
        float[] shroomUntil = new float[4];

        void SporeRoom()
        {
            shroomUntil = new float[4];
            var spots = new List<Vector2>(ShroomSpots);
            for (int i = 0; i < 4; i++)
            {
                int k = Random.Range(0, spots.Count), index = i;
                Vector2 s = spots[k];
                spots.RemoveAt(k);
                var sr = Put("Champignon endormi", BiomeDungeonArt.GlowShroom(false), At(s.x, s.y), 0.5f);
                var light = Glow(sr.transform, new Vector3(0f, 0.5f, 0f), new Color(0.7f, 0.5f, 1f), 3.2f, 1f);
                light.enabled = false;
                shrooms.Add((sr, light));
                P.Prop(sr.gameObject, p => door == null || shroomUntil[index] > Time.time ? null : "Réveiller le champignon", p => { WakeShroom(index); return true; });
            }
            // Les autres places : de petits champignons qui ne font rien (pour chercher un peu)
            for (int i = 0; i < spots.Count; i++) Put("Petits champignons", BiomeArt.SmallMushrooms(i % 3), At(spots[i].x, spots[i].y), 0f, -50);
            StartCoroutine(Shrooms());
        }

        void WakeShroom(int i)
        {
            if (door == null || shroomUntil[i] > Time.time) return;
            shroomUntil[i] = Time.time + ShroomTime;
            AudioManager.Play(Sfx.Spirit);
            int awake = 0;
            foreach (float t in shroomUntil) if (t > Time.time) awake++;
            if (awake < shroomUntil.Length) { P.Toast($"{awake}/{shroomUntil.Length} champignons réveillés. Vite, avant qu'ils se rendorment !", 2.5f); return; }
            OpenDoor();
        }

        IEnumerator Shrooms()
        {
            while (true)
            {
                for (int i = 0; i < shrooms.Count; i++)
                {
                    var (sr, light) = shrooms[i];
                    if (sr == null) yield break;
                    bool on = door == null || shroomUntil[i] > Time.time;
                    bool blink = door != null && on && shroomUntil[i] - Time.time < 6f && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f; // il va se rendormir
                    sr.sprite = BiomeDungeonArt.GlowShroom(on && !blink);
                    light.enabled = on && !blink;
                }
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ------------------------------------------------------------------ Le temple des lianes : trois leviers cachés, dans l'ordre

        static readonly string[] LeverSymbols = { "du soleil", "de la lune", "de l'étoile" };
        static readonly Vector2[] VineSpots =
        {
            new Vector2(4f, 13.5f), new Vector2(9f, 14.5f), new Vector2(14f, 13.5f),
            new Vector2(4f, 7f), new Vector2(9f, 5f), new Vector2(14f, 7.5f),
        };
        readonly List<(SpriteRenderer sr, int symbol)> levers = new List<(SpriteRenderer, int)>();
        int leverStep;

        void VineRoom()
        {
            leverStep = 0;
            // Trois rideaux sur six cachent un levier
            var order = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int i = 0; i < VineSpots.Length; i++)
            {
                Vector2 spot = VineSpots[order[i]];
                int symbol = i < 3 ? i : -1;
                var sr = Put("Rideau de lianes", BiomeDungeonArt.Vines(), At(spot.x, spot.y), 0.9f);
                var go = sr.gameObject;
                P.Prop(go, p => door == null ? null : "Couper les lianes", p => { CutVines(go, spot, symbol); return true; });
            }
        }

        void CutVines(GameObject vines, Vector2 spot, int symbol)
        {
            if (vines == null || door == null) return;
            Destroy(vines);
            AudioManager.Play(Sfx.Chop);
            Sparkles.Burst(At(spot.x, spot.y + 0.8f), new[] { new Color(0.3f, 0.6f, 0.25f), new Color(0.55f, 0.8f, 0.35f) }, 14, 4f, 0.6f);
            if (symbol < 0) { P.Toast("Rien derrière ces lianes…", 1.5f); return; }
            var lever = Put("Levier " + LeverSymbols[symbol], BiomeDungeonArt.Lever(false, symbol), At(spot.x, spot.y), 0.6f);
            levers.Add((lever, symbol));
            P.Prop(lever.gameObject, p => door == null || symbol < leverStep ? null : $"Tirer le levier {LeverSymbols[symbol]}", p => { PullLever(lever, symbol); return true; });
            P.Toast($"Un levier caché, gravé {LeverSymbols[symbol]} !", 2.5f);
        }

        void PullLever(SpriteRenderer lever, int symbol)
        {
            if (door == null || lever == null || symbol < leverStep) return;
            if (symbol != leverStep)
            {
                leverStep = 0;
                foreach (var (sr, s) in levers) if (sr != null) sr.sprite = BiomeDungeonArt.Lever(false, s);
                AudioManager.Play(Sfx.Hurt);
                P.Toast("Clac ! Tous les leviers se relèvent. Ce n'était pas le bon ordre…", 3f);
                return;
            }
            leverStep++;
            lever.sprite = BiomeDungeonArt.Lever(true, symbol);
            AudioManager.Play(Sfx.Stone);
            if (leverStep >= LeverSymbols.Length) OpenDoor();
        }
    }
}
