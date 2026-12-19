using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les souvenirs du passé du village (idée 66) : la pierre des souvenirs, à côté du sanctuaire de Kurama,
    /// fait revivre cinq moments d'autrefois (une petite zone couleur sépia, voir ZonesMemory.cs).
    /// Ils se débloquent en avançant dans le jeu. C'est aussi là qu'on commence une Nouvelle partie + (NewGamePlus.cs).
    /// Sauvegarde : memoriesSeen (un bit par souvenir revécu).
    /// </summary>
    public class Memories : MonoBehaviour
    {
        public const int Count = 5;

        public class Memory
        {
            public string title, intro, ending, locked;
            public Func<bool> open;
            public (string name, string sheet, string tint, Vector2 at, string line)[] people;
            public (BuildingId look, string name, string hint, Vector2 at, string line)[] things;
            public (BuildingId look, Vector2 at)[] decor;
        }

        static int Repaired => StoryManager.State != null && StoryManager.State.ruinsRepaired != null ? StoryManager.State.ruinsRepaired.Count : 0;
        static bool StoryDone { get { var (done, total) = StoryManager.QuestCount; return total > 0 && done >= total; } }
        static bool FoxFriend => Spirits.SpiritCompanion.Instance != null && Spirits.SpiritCompanion.Instance.Befriended;

        /// <summary>Toujours ajouter à la fin (la sauvegarde garde un bit par souvenir).</summary>
        public static readonly Memory[] All =
        {
            new Memory
            {
                title = "La fondation du village", locked = "finir la première quête du village", open = () => StoryManager.State != null && StoryManager.State.quest >= 1,
                intro = "Il y a très longtemps. Une petite troupe arrive dans une clairière, avec des charrettes et beaucoup d'espoir.",
                ending = "Chiyo plante le premier arbre. « Quand il sera grand, il y aura un village tout autour. » Elle avait raison.",
                people = new[]
                {
                    ("Chiyo, la fondatrice", "OldMan3", "f0d8c8", new Vector2(13f, 8.5f), "« Ici. Il y a de l'eau, du bois, et le vent est doux. C'est ici que nous vivrons. »"),
                    ("Tetsu, le charpentier", "Villager6", "e8d0b0", new Vector2(8f, 4f), "« J'ai compté les arbres. Assez pour dix maisons, et un temple. Et un banc. Il faut toujours un banc. »"),
                    ("Hana, la petite fille", "Villager5", "ffe0e8", new Vector2(19f, 4.5f), "« Un renard roux nous suit depuis la rivière. Il a l'air gentil. On peut le garder ? »"),
                },
                things = new[] { (BuildingId.Niwaki, "Le jeune arbre", "Planter le premier arbre", new Vector2(13f, 6f), "Tu enfonces la petite pousse dans la terre. Tout le monde applaudit.") },
                decor = new[] { (BuildingId.Charrette, new Vector2(4f, 10.5f)), (BuildingId.BoisEmpile, new Vector2(8f, 11f)), (BuildingId.FeuDeCamp, new Vector2(17f, 10f)), (BuildingId.Caisses, new Vector2(22f, 10f)) },
            },
            new Memory
            {
                title = "La première fête", locked = "réparer trois lieux du village", open = () => Repaired >= 3,
                intro = "Le premier automne du village. Ce soir, c'est la fête des lanternes, mais personne ne les a encore allumées.",
                ending = "Les lanternes brillent, le tambour résonne. Ce soir-là, on a décidé que la fête reviendrait chaque saison.",
                people = new[] { ("Bunzo, le tambour", "Samurai", "ffd8c0", new Vector2(20f, 7f), "« Allume les lanternes, et je frappe le premier coup ! Le village entier attend. »") },
                things = new[]
                {
                    (BuildingId.LanternePapier, "Lanterne", "Allumer la lanterne", new Vector2(6f, 4f), "La lanterne s'allume. Les enfants crient de joie."),
                    (BuildingId.LanternePapier, "Lanterne", "Allumer la lanterne", new Vector2(6f, 10f), "Une deuxième lueur orange dans la nuit."),
                    (BuildingId.LanternePapier, "Lanterne", "Allumer la lanterne", new Vector2(13f, 4f), "Plus que quelques-unes…"),
                    (BuildingId.LanternePapier, "Lanterne", "Allumer la lanterne", new Vector2(13f, 10f), "La dernière ! Tout le monde se tourne vers le tambour."),
                },
                decor = new[] { (BuildingId.ArcheLampions, new Vector2(10f, 12f)), (BuildingId.Taiko, new Vector2(21.5f, 7f)), (BuildingId.Banniere, new Vector2(3f, 12f)), (BuildingId.Banniere, new Vector2(17f, 12f)) },
            },
            new Memory
            {
                title = "Le petit renard", locked = "devenir ami avec Kurama", open = () => FoxFriend,
                intro = "Un matin d'hiver. Hana a perdu le petit renard qui la suit partout. Il doit se cacher dans les buissons.",
                ending = "Le petit renard roux bâille dans les bras de Hana. Elle l'appelle Kurama. Il ne la quittera plus jamais.",
                people = new[] { ("Hana", "Villager5", "ffe0e8", new Vector2(5f, 7f), "« Il est tout petit, avec une queue énorme. Il adore les buissons. Aide-moi à le trouver ! »") },
                things = new[]
                {
                    (BuildingId.Hortensia, "Buisson", "Fouiller le buisson", new Vector2(10f, 3.5f), "Rien… juste un moineau vexé."),
                    (BuildingId.Hortensia, "Buisson", "Fouiller le buisson", new Vector2(16f, 10.5f), "Des empreintes de petites pattes ! Il n'est pas loin."),
                    (BuildingId.Hortensia, "Buisson", "Fouiller le buisson", new Vector2(21f, 4.5f), "Une boule de poils roux dort là, roulée en cercle. Le voilà !"),
                },
                decor = new[] { (BuildingId.Bonhomme, new Vector2(8f, 11f)), (BuildingId.GrandArbre, new Vector2(13f, 7f)), (BuildingId.LanternePierre, new Vector2(3f, 11.5f)) },
            },
            new Memory
            {
                title = "La grande tempête", locked = "réparer six lieux du village", open = () => Repaired >= 6,
                intro = "Le ciel est noir. Une tempête terrible approche, et les habitants doivent partir pour un temps. Il faut charger la charrette.",
                ending = "La charrette s'éloigne sous la pluie. Chiyo se retourne une dernière fois : « Nous reviendrons. Les esprits garderont le village. »",
                people = new[] { ("Chiyo, âgée", "OldMan3", "e8d0c8", new Vector2(20f, 8f), "« Prends ce qui est précieux. Le reste, le vent peut l'avoir. Pas nos souvenirs. »") },
                things = new[]
                {
                    (BuildingId.Caisses, "Caisse", "Charger la caisse", new Vector2(6f, 4f), "Une caisse de bols et de théières. Lourde !"),
                    (BuildingId.Jarre, "Jarre", "Charger la jarre", new Vector2(9f, 10f), "Des graines pour le printemps prochain."),
                    (BuildingId.Tonneau, "Tonneau", "Charger le tonneau", new Vector2(13f, 4.5f), "Le tonneau roule jusqu'à la charrette. C'est le dernier !"),
                },
                decor = new[] { (BuildingId.Charrette, new Vector2(22f, 4f)), (BuildingId.MaisonBois, new Vector2(5f, 11.5f)), (BuildingId.MaisonPierre, new Vector2(15f, 11.5f)) },
            },
            new Memory
            {
                title = "La promesse", locked = "finir la grande histoire", open = () => StoryDone,
                intro = "Le village est vide depuis longtemps. Un vieux gardien vient saluer la statue du renard, une dernière fois.",
                ending = "« Un jour, quelqu'un viendra, et tout recommencera. » Le gardien sourit. Ce quelqu'un… c'était toi.",
                people = new[] { ("Le vieux gardien", "Monk2", "e0d8ff", new Vector2(10f, 7f), "« J'ai gardé le village quarante ans. Les maisons tombent, mais les esprits restent. Ils attendent. »") },
                things = new[] { (BuildingId.StatueKurama, "Statue du renard", "Toucher la statue", new Vector2(16f, 8f), "La pierre est tiède, comme si quelqu'un l'attendait.") },
                decor = new[] { (BuildingId.PetitTorii, new Vector2(16f, 11.5f)), (BuildingId.RocherMousse, new Vector2(4f, 10f)), (BuildingId.Jizo, new Vector2(21f, 4f)) },
            },
        };

        public static bool Seen(int i) => (P.S.memoriesSeen & (1 << i)) != 0;
        public static bool Open(int i) => All[i].open();

        static Memories instance;
        SpriteRenderer stone;

        public static Vector2 StoneSpot => instance != null && instance.stone != null ? (Vector2)instance.stone.transform.position : Vector2.zero;
        /// <summary>Devant la pierre : là où l'on revient d'un souvenir.</summary>
        public static Vector2 Front => StoneSpot + new Vector2(0f, -1.3f);

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            if (stone != null || !P.Started) return;
            var shrine = Spirits.SpiritCompanion.Shrine;
            if (shrine == null) return;
            Vector2 at = (Vector2)shrine.transform.position + new Vector2(2.8f, -0.4f);
            stone = P.Game.CreateSprite("Pierre des souvenirs", MemoryArt.Stone(), at, transform);
            P.Solid(stone.gameObject, 1f, 0.5f);
            P.Prop(stone.gameObject, p => "Toucher la pierre des souvenirs" + (NewOne ? " (!)" : ""), p => { OpenMenu(); return true; });
            Farming.NightLight.Create(stone.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.85f, 0.6f), 2.5f, 0.8f);
        }

        static bool NewOne { get { for (int i = 0; i < Count; i++) if (Open(i) && !Seen(i)) return true; return false; } }

        public static void OpenMenu()
        {
            AudioManager.Play(Sfx.Spirit);
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < Count; i++)
            {
                int k = i;
                var m = All[i];
                entries.Add(new ShopUI.Entry
                {
                    icon = MemoryArt.Stone(),
                    label = () => Open(k)
                        ? $"<b>{m.title}</b>  {(Seen(k) ? "<color=#a8e89a>✔ revécu</color>" : "<color=#ffd870>(nouveau)</color>")}\n<size=18>{m.intro}</size>"
                        : $"<b><color=#8a8298>? ? ?</color></b>\n<size=18><color=#a098b0>Pour le débloquer : {m.locked}.</color></size>",
                    onClick = () =>
                    {
                        if (!Open(k)) { P.Toast($"Ce souvenir dort encore. Pour le réveiller : {m.locked}."); return; }
                        ShopUI.Instance?.Close();
                        Zones.EnterMemory(k);
                    },
                });
            }
            if (NewGamePlus.Allowed)
                entries.Add(new ShopUI.Entry { icon = MemoryArt.Stone(), label = () => $"<b>Nouvelle partie +</b>  <size=18>(n° {P.S.ngPlus + 1})</size>\n<size=18>Tout recommencer depuis le début, en gardant ton équipement. Les yokai seront plus forts.</size>", onClick = NewGamePlus.Ask });
            ShopUI.Instance?.Open("La pierre des souvenirs", entries);
        }
    }

    public static class MemoryArt
    {
        static Sprite stone;

        /// <summary>Une pierre ronde couverte de mousse, avec une spirale dorée gravée.</summary>
        public static Sprite Stone()
        {
            if (stone != null) return stone;
            var c = new PixelCanvas(18, 20);
            Color32 H(string h) => PixelCanvas.Hex(h);
            c.Ellipse(9f, 9f, 8f, 9f, H("6a6878"));
            c.Ellipse(8f, 10f, 6.5f, 7.5f, H("8a889a"));
            c.Ellipse(6f, 14f, 3f, 2f, H("a8a6b8"));
            c.Rect(1, 0, 16, 3, H("4f7a3a"));
            c.Ellipse(4f, 3f, 3f, 1.5f, H("6a9a4a"));
            c.Ellipse(14f, 2.5f, 3f, 1.5f, H("6a9a4a"));
            for (int i = 0; i < 26; i++)
            {
                float a = i * 0.5f, r = 0.6f + i * 0.17f;
                c.Set(Mathf.RoundToInt(9f + Mathf.Cos(a) * r), Mathf.RoundToInt(10f + Mathf.Sin(a) * r), H("ffd870"));
            }
            c.Outline(PixelCanvas.Hex("1b1626"));
            return stone = c.ToSprite("Pierre des souvenirs", new Vector2(0.5f, 0f));
        }
    }
}
