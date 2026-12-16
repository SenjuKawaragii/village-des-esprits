using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Farming;
using Village.Player;
using Village.Plus;
using Village.Story;

namespace Village.Interiors
{
    /// <summary>
    /// Les lieux abandonnés où l'on peut entrer : les maisons en ruine du village (avant de les réparer),
    /// le hameau de l'est, la ferme du sud et les vieux temples. Dans chacun : un souvenir à lire et un coffre à fouiller une fois.
    /// </summary>
    public static class RuinRooms
    {
        public class Def
        {
            public string name, note;
            public Vector2 door;        // devant la porte, côté village
            public bool temple;
            public int site = -1;       // ruine de l'histoire (numéro dans StoryWorld.Sites), ou -1
            public string sceneName;    // objet de la scène où accrocher la porte
            public Vector2 scenePos;
        }

        /// <summary>L'ordre compte : la sauvegarde retient les numéros des lieux déjà fouillés.</summary>
        public static readonly Def[] All =
        {
            new Def { name = "La vieille maison (abandonnée)", site = StoryWorld.SiteOldHouse, door = new Vector2(-2.5f, -0.75f),
                note = "Des traits au crayon sur le pilier, avec des dates : quelqu'un mesurait ses enfants, chaque printemps. Le dernier trait date de l'année de la tempête." },
            new Def { name = "La maison près du chemin (abandonnée)", site = StoryWorld.SiteRoadHouse, door = new Vector2(2.5f, -6.75f),
                note = "Un mot cloué au mur : « Nous partons chez ma sœur, de l'autre côté de la montagne. La clé est sous le pot. Si quelqu'un revient, qu'il se serve du bois. »" },
            new Def { name = "La maison effondrée", site = StoryWorld.SiteHouseNW, door = new Vector2(-10.5f, 6.2f),
                note = "Une étagère est restée debout, avec un seul bol dessus. Il est propre. Quelqu'un vient encore le laver…" },
            new Def { name = "La maison au toit percé", site = StoryWorld.SiteHouseNE, door = new Vector2(10f, 7.2f),
                note = "Par le trou du toit, on voit le ciel. Une hirondelle a fait son nid sur la poutre, juste au-dessus du vieux lit." },
            new Def { name = "La maison du hameau de l'est", sceneName = "Ruine (hameau de l'est)", scenePos = new Vector2(28f, 4f), door = new Vector2(27.5f, 3.2f),
                note = "Un jeu de go attend sur la table. C'est aux blancs de jouer, et ils vont gagner en deux coups." },
            new Def { name = "La petite maison du hameau", sceneName = "Ruine (hameau de l'est)", scenePos = new Vector2(32f, -3f), door = new Vector2(32f, -3.8f),
                note = "Une longue guirlande de grues en papier, et un carnet où quelqu'un les comptait. Il en manque une pour arriver à mille." },
            new Def { name = "L'atelier du potier", sceneName = "Ruine (hameau de l'est)", scenePos = new Vector2(25f, -6f), door = new Vector2(24.5f, -6.8f),
                note = "Sur le tour du potier, un vase à moitié fini a séché. On voit encore la trace de ses doigts dans la terre." },
            new Def { name = "La ferme du sud", sceneName = "Ruine (ferme du sud)", scenePos = new Vector2(6f, -30f), door = new Vector2(5.5f, -30.8f),
                note = "Un almanach ouvert : « Semer les radis après la dernière gelée. Ne jamais oublier la part du renard. »" },
            new Def { name = "La grange du sud", sceneName = "Ruine (ferme du sud)", scenePos = new Vector2(-3f, -33f), door = new Vector2(-3.5f, -33.8f),
                note = "De vieux outils rangés par taille. Sur chaque manche, un prénom gravé au couteau. Sur le plus petit : « Genzo »." },
            new Def { name = "L'ancien temple", temple = true, sceneName = "Ancien temple", scenePos = new Vector2(-2f, 13f), door = new Vector2(-2f, 12.2f),
                note = "Les noms de tous les gardiens du village sont peints sur le mur. La dernière ligne est vide. À côté, la peinture est encore fraîche." },
            new Def { name = "Le temple de la montagne", temple = true, sceneName = "Temple de la montagne", scenePos = new Vector2(4f, 33f), door = new Vector2(4f, 32.2f),
                note = "« Le village dort, il n'est pas mort. Il suffit d'une personne qui balaie devant sa porte. » Signé : le fondateur." },
        };

        /// <summary>La pièce d'une ruine de l'histoire (-1 : on n'y entre pas).</summary>
        public static int OfSite(int site)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].site == site) return i;
            return -1;
        }

        // ------------------------------------------------------------------ Le contenu d'une pièce

        public static void Dress(InteriorRoom room, int index)
        {
            var def = All[index];
            var rnd = new System.Random(index * 71 + 5);
            int w = room.floor.width, h = room.floor.height;
            var put = InteriorDecor.Putter(room);

            // Toiles d'araignée dans les coins, rayons de lumière qui passent par le toit
            put("Toile d'araignée", InteriorDecor.Cobweb(false), 0f, h + 2f, -80, true);
            put("Toile d'araignée", InteriorDecor.Cobweb(true), w, h + 2f, -80, true);
            for (int i = 0; i < 2; i++)
            {
                float lx = 2f + i * (w - 4.8f) + (float)rnd.NextDouble();
                put("Rayon de lumière", InteriorDecor.Ray(h * 16 + 8), lx, 0.6f, 400, false).gameObject.AddComponent<RayFade>();
                put("Tache de lumière", InteriorDecor.Spot(), lx + 0.2f, 0.7f, -89, false).gameObject.AddComponent<RayFade>();
            }
            var dust = new GameObject("Poussière").AddComponent<DustFX>();
            dust.transform.SetParent(room.root, false);
            dust.area = new Rect(room.floor.x + 0.5f, room.floor.y + 0.5f, w - 1f, h);

            // Herbe et pousses entre les planches
            for (int i = 0; i < 8; i++)
                put("Pousse", InteriorDecor.Sprout(rnd.Next(3)), 0.4f + (float)rnd.NextDouble() * (w - 0.8f), 0.3f + (float)rnd.NextDouble() * (h - 1f), -85, true);

            // Décombres, loin de la porte
            var spots = def.temple ? new[] { new Vector2(1.1f, 0.7f), new Vector2(w - 1.2f, 1.1f) }
                                   : new[] { new Vector2(1.1f, 0.7f), new Vector2(w - 1.2f, 1.1f), new Vector2(1f, h - 2.1f) };
            foreach (var s in spots) P.Solid(put("Décombres", StoryWorld.DebrisSprite(rnd.Next(4)), s.x, s.y, 0, true).gameObject, 1.1f, 0.4f);

            if (def.temple) DressTemple(put, w, h);
            else
            {
                var worn = new Color(0.72f, 0.68f, 0.66f);
                foreach (var (sprite, name, x, y, width) in new[] { ("Meubles/Jarre", "Vieille jarre", 3.6f, h - 0.95f, 0.7f), ("Meubles/TableLongue", "Vieille table", 5.2f, 2.5f, 2.6f), ("Meubles/Etagere", "Vieille étagère", 5.6f, h - 0.95f, 0.8f) })
                {
                    var image = PackArt.Load(sprite);
                    if (image == null) continue;
                    var sr = put(name, image, x, y, 0, true);
                    sr.color = worn;
                    P.Solid(sr.gameObject, width, 0.4f);
                }
            }

            // Le souvenir, accroché au mur du fond
            var note = put("Souvenir", InteriorDecor.Note(), def.temple ? 2.6f : 2f, h + 1f, -88, true);
            var zone = note.gameObject.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(1.2f, 2f);
            zone.offset = new Vector2(0f, -0.7f);
            P.Prop(note.gameObject, p => "Regarder de plus près", p => { P.Say(def.name, def.note, 9f); return true; });

            // Le coffre oublié : une seule fois par partie
            var chest = put("Coffre oublié", PackArt.Load("Decor/Coffre") ?? GameArt.Building(BuildingId.Tonneau), w - 1.4f, h - 0.95f, 0, true);
            P.Solid(chest.gameObject, 0.9f, 0.45f);
            chest.gameObject.AddComponent<OldChest>().index = index;
        }

        static void DressTemple(Func<string, Sprite, float, float, int, bool, SpriteRenderer> put, int w, int h)
        {
            P.Solid(put("Statue du sage", PackArt.Load("Decor/StatueBouddha"), w / 2f, h - 1.2f, 0, true).gameObject, 1.4f, 0.6f);
            put("Tapis du temple", InteriorDecor.Rug(3, 5, true), w / 2f, 1f, -90, true);
            foreach (float x in new[] { w / 2f - 1.7f, w / 2f + 1.7f })
            {
                var candle = put("Bougies", InteriorDecor.Candles(), x, h - 1.1f, 0, true);
                P.Solid(candle.gameObject, 0.7f, 0.3f);
                InteriorDecor.Glow(candle.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.7f, 0.35f), 2.8f, 0.7f);
            }
            foreach (float x in new[] { 2.6f, w - 2.6f })
                foreach (float y in new[] { 2.2f, 4.7f })
                    P.Solid(put("Pilier", InteriorDecor.Pillar(), x, y, 0, true).gameObject, 0.7f, 0.4f);
        }

        public static void Search(int index)
        {
            AudioManager.Play(Sfx.Coin);
            int coins = 12 + index * 3;
            P.Inv.AddCoins(coins);
            Skills.AddXp(4);
            string extra;
            int relic = index >= 4 && index % 2 == 0 ? Collection.RandomRelic() : -1;
            if (relic >= 0) { Collection.Find(relic, false); extra = Collection.Name(relic) + " (à exposer au musée)"; }
            else if (index % 3 == 0) { P.Give(ItemId.Papier, 2); extra = "2 feuilles de papier"; }
            else if (index % 3 == 1) { P.Give(ItemId.GraineRadis, 3); extra = "3 graines de radis"; }
            else { P.Give(ItemId.Bois, 5); extra = "5 bois"; }
            P.Say("Au fond du coffre…", $"+{coins} pièces et {extra}.", 5f);
        }
    }

    /// <summary>Le vieux coffre d'un lieu abandonné.</summary>
    public class OldChest : MonoBehaviour, IInteractable
    {
        public int index;
        SpriteRenderer sr;
        void Awake() => sr = GetComponent<SpriteRenderer>();
        bool Empty => P.S.ruinsSearched.Contains(index);
        void Update() => sr.color = Empty ? new Color(0.6f, 0.58f, 0.6f) : Color.white;

        public string Hint(PlayerInteractor p) => Empty ? "Un coffre vide" : "Fouiller le vieux coffre";
        public bool Interact(PlayerInteractor p)
        {
            if (Empty) { P.Toast("Il n'y a plus rien dans ce coffre."); return true; }
            P.S.ruinsSearched.Add(index);
            RuinRooms.Search(index);
            return true;
        }
    }

    /// <summary>Accroche les portes des lieux abandonnés au décor de la scène.</summary>
    public class RuinDoors : MonoBehaviour
    {
        void Start()
        {
            for (int i = 0; i < RuinRooms.All.Length; i++)
            {
                var def = RuinRooms.All[i];
                int index = i;
                void Enter(PlayerInteractor p) => InteriorManager.Instance?.EnterRuin(p, index);
                if (def.site >= 0)
                {
                    // Maisons de l'histoire : on entre par là tant qu'elles ne sont pas réparées (Action : voir Repairable)
                    WalkIn.Add(transform, def.door + new Vector2(0f, 0.75f), () => !StoryManager.State.ruinsRepaired.Contains(def.site), Enter);
                    continue;
                }
                var go = StoryWorld.FindSceneObject(def.sceneName, def.scenePos);
                if (go == null || go.GetComponent<IInteractable>() != null) continue;
                P.ClearAround(def.door, 1.2f, true);
                P.Prop(go, p => "Entrer : " + def.name, p => { Enter(p); return true; });
                WalkIn.Add(transform, def.door + new Vector2(0f, 0.75f), () => true, Enter);
            }
        }
    }

    /// <summary>On entre aussi en marchant tout droit vers la porte, sans appuyer sur Action.</summary>
    public class WalkIn : MonoBehaviour
    {
        Func<bool> can;
        Action<PlayerInteractor> enter;
        float pushing;

        public static void Add(Transform parent, Vector2 door, Func<bool> can, Action<PlayerInteractor> enter)
        {
            var go = new GameObject("Seuil");
            go.transform.SetParent(parent, false);
            go.transform.position = door;
            var w = go.AddComponent<WalkIn>();
            w.can = can;
            w.enter = enter;
        }

        void Update()
        {
            var p = P.Player;
            if (p == null || p.Motor == null || VillageGame.UIBlocking) { pushing = 0f; return; }
            Vector2 d = p.transform.position - transform.position;
            bool here = Mathf.Abs(d.x) < 0.45f && d.y > -0.85f && d.y < 0.45f && p.Motor.MoveInput.y > 0.75f;
            if (!here || (Building.BuildMode.Instance != null && Building.BuildMode.Instance.HasSelection)) { pushing = 0f; return; }
            pushing += Time.deltaTime;
            if (pushing < 0.35f || !can()) return;
            pushing = 0f;
            enter(p);
        }
    }

    /// <summary>Un rayon de lumière : fort le jour, presque rien la nuit.</summary>
    public class RayFade : MonoBehaviour
    {
        SpriteRenderer sr;
        void Awake() => sr = GetComponent<SpriteRenderer>();
        void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            var c = Color.Lerp(new Color(1f, 0.94f, 0.75f), new Color(0.65f, 0.78f, 1f), dark);
            c.a = Mathf.Lerp(0.9f, 0.3f, dark) * (0.9f + 0.1f * Mathf.Sin(Time.time * 0.8f + transform.position.x));
            sr.color = c;
        }
    }

    /// <summary>Quelques grains de poussière qui flottent dans une pièce.</summary>
    public class DustFX : MonoBehaviour
    {
        public Rect area;
        readonly List<SpriteRenderer> grains = new List<SpriteRenderer>();

        void Start()
        {
            for (int i = 0; i < 14; i++)
            {
                var g = VillageGame.Instance.CreateSprite("Grain", GameArt.White(), Vector3.zero, transform, 410, lit: false);
                g.transform.localScale = Vector3.one * 0.25f;
                grains.Add(g);
            }
        }

        void Update()
        {
            for (int i = 0; i < grains.Count; i++)
            {
                float k = Mathf.Repeat(Time.time * (0.05f + 0.01f * (i % 4)) + i * 0.37f, 1f);
                grains[i].transform.position = new Vector3(area.x + Mathf.Repeat(i * 0.618f, 1f) * area.width + Mathf.Sin(Time.time * 0.4f + i) * 0.4f, area.y + k * area.height, 0f);
                grains[i].color = new Color(1f, 0.96f, 0.82f, 0.45f * Mathf.Sin(k * Mathf.PI));
            }
        }
    }

    // ====================================================================== Le musée

    /// <summary>La grande salle du musée : une vitrine par poisson et par objet ancien, et un conservateur à qui tout donner.</summary>
    public class MuseumHall : MonoBehaviour
    {
        readonly List<(int item, SpriteRenderer icon)> cases = new List<(int, SpriteRenderer)>();
        float next;

        public static void Build(InteriorRoom room)
        {
            var hall = room.root.gameObject.AddComponent<MuseumHall>();
            int w = room.floor.width, h = room.floor.height;
            var put = InteriorDecor.Putter(room);
            put("Tapis rouge", InteriorDecor.Rug(3, 5, true), w / 2f, 0.1f, -90, true);

            for (int i = 0; i < Collection.Count; i++)
            {
                Vector2 at;
                if (i < Collection.FishCount) at = new Vector2(0.9f + i * (w - 1.8f) / (Collection.FishCount - 1), h - 1.1f); // les poissons, au fond
                else
                {
                    int k = i - Collection.FishCount, col = k % 6; // les objets anciens, de chaque côté du tapis
                    at = new Vector2(col < 3 ? 1f + col * 1.5f : w - 1f - (5 - col) * 1.5f, k < 6 ? 3.8f : 1.3f);
                }
                int item = i;
                var box = put("Vitrine", MuseumArt.Case(), at.x, at.y, 0, true);
                P.Solid(box.gameObject, 0.85f, 0.4f);
                var icon = put("Objet exposé", MuseumArt.Icon(i), at.x, at.y - 0.02f, 0, true); // juste devant la vitrine
                hall.cases.Add((i, icon));
                for (int c = -1; c <= 1; c++) room.reserved.Add(VillageGame.Cell((Vector2)box.transform.position + new Vector2(c * 0.45f, 0.1f)));
                P.Prop(box.gameObject,
                    p => P.S.museum.Contains(item) ? "Regarder : " + Collection.Name(item) : "Une vitrine vide",
                    p =>
                    {
                        if (P.S.museum.Contains(item)) P.Say(Collection.Name(item), Collection.Note(item), 5f);
                        else P.Toast(item < Collection.FishCount ? "« Réservé à un poisson que personne n'a encore apporté. »" : "« Réservé à un objet ancien du village. »", 3f);
                        return true;
                    });
            }

            var desk = new Vector2(room.floor.x + w / 2f, room.floor.y + 5.1f);
            InteriorManager.Npc(room, "Conservateur", "OldMan2", desk);
            var talk = new GameObject("Conservateur (parler)");
            talk.transform.SetParent(room.root, false);
            talk.transform.position = desk;
            P.Solid(talk, 0.7f, 0.5f);
            talk.AddComponent<Museum>();
            hall.Refresh();
        }

        void Update() { if (Time.time >= next) Refresh(); }

        void Refresh()
        {
            next = Time.time + 0.5f;
            foreach (var (item, icon) in cases)
                icon.color = P.S.museum.Contains(item) ? Color.white : new Color(0.08f, 0.1f, 0.16f, 0.4f);
        }
    }
}
