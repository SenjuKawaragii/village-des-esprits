using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// La vie des terres autour du village : les maisons des habitants (frapper à la porte = leur parler),
    /// les voyageurs sur les chemins, une trouvaille par lieu et par jour, et les trois missions du jour.
    /// Les habitants et leurs quêtes sont dans Realms/SideQuests (monde « terres »).
    /// </summary>
    public class LandLife : MonoBehaviour
    {
        static PlusState S => P.S;
        static Land[] Lands => BigMap.Lands;

        // Une allée dégagée dans chaque lieu : les voyageurs s'y promènent, les trouvailles s'y cachent
        static readonly (Vector2 a, Vector2 b)[] Paths =
        {
            (new Vector2(42f, 31f), new Vector2(50f, 31f)), (new Vector2(-46f, 43f), new Vector2(-46f, 38f)),
            (new Vector2(39f, -47.6f), new Vector2(53f, -47.6f)), (new Vector2(-51.5f, -52.8f), new Vector2(-40.5f, -52.8f)),
            (new Vector2(-55f, -13.8f), new Vector2(-47f, -13.8f)), (new Vector2(-15f, 48.4f), new Vector2(-1f, 48.4f)),
            (new Vector2(3f, -55.6f), new Vector2(13f, -55.6f)), (new Vector2(51f, -9f), new Vector2(51f, 4.6f)),
        };

        static (Vector2 a, Vector2 b) Path(int i) => i < Paths.Length ? Paths[i] : (Lands[i].center + new Vector2(-6f, -4.5f), Lands[i].center + new Vector2(6f, -4.5f));

        static readonly string[] Faces = { "Villager2", "Villager5", "Woman", "OldMan", "Monk", "Villager6", "Hunter", "Villager4" };
        static readonly string[] Chatter =
        {
            "« Le lac, c'est bien. Mais c'est beaucoup d'eau pour une seule personne. »",
            "« Chut… Écoute les bambous. Ils racontent des ragots. »",
            "« J'ai compté les cerisiers. Puis je me suis endormi. Il y en a entre deux et douze. »",
            "« Une statue m'a fait un clin d'œil. Ou alors c'était un pigeon. »",
            "« Trois bains aujourd'hui. Je suis propre jusqu'à mardi. »",
            "« Je cherchais un trèfle à quatre feuilles. J'ai trouvé une abeille à un seul avis. »",
            "« Ton village est protégé, la nuit. Ici, non. Garde ton sabre pas loin. »",
            "« J'ai passé toutes les portes rouges. Je suis arrivé de l'autre côté. Voilà, c'est mon histoire. »",
            "« Chaque matin, il y a quelque chose à ramasser par ici. Des gens perdent tout, c'est merveilleux. »",
            "« Le tableau du camp change tous les jours. Moi aussi, mais on me paie moins. »",
            "« J'ai fait le tour des huit pays. J'ai du sable dans une chaussure et de la neige dans l'autre. »",
            "« Il y a un coffre ancien dans chaque pays. Trois gardiens, aussi. On ne me l'avait pas dit. »",
            "« Touche une borne du renard, et hop ! Enfin, il faut un renard. »",
        };

        readonly RealmNpc[] walkers = new RealmNpc[BigMap.Lands.Length];
        readonly GameObject[] finds = new GameObject[BigMap.Lands.Length];
        int findsDay = -1;
        float next;

        void OnDestroy() => Yokai.Vanishing -= OnYokai;

        void Start()
        {
            Yokai.Vanishing += OnYokai;
            foreach (var h in BigMap.Houses) Build(h);
            Fire(new Vector2(8f, -53.4f));
            Board(new Vector2(8f, -45.8f));
            Board(new Vector2(2.2f, -12.6f)); // à la porte sud du village
        }

        // ------------------------------------------------------------------ Les bâtiments

        void Build(LandHouse h)
        {
            var info = BuildingDatabase.Get(h.id);
            if (Mathf.Abs(h.at.x) < 60f && Mathf.Abs(h.at.y) < 60f) P.ClearAround(h.at, 3.2f, true); // dans les biomes, rien n'a poussé là
            var sr = P.Game.CreateSprite(h.name, Look(h.look) ?? BuildingFactory.SpriteFor(info, h.style), h.at, transform);
            var go = sr.gameObject;
            P.Solid(go, info.size.x - 0.25f, Mathf.Max(0.5f, info.size.y - 0.4f));
            VillageDecor.AddShadow(go.transform, info.size.x, info.size.y >= 2 ? 0.2f : 0.1f);
            if (info.size.y >= 2)
            {
                var warm = new Color(1f, 0.78f, 0.45f);
                Glow(go, new Vector3(-0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
                Glow(go, new Vector3(0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
            }
            if (h.look == "lanterne") go.AddComponent<GreatLantern>().from = h.litFrom;
            if (h.smoke) go.AddComponent<ChimneySmoke>().from = new Vector2(info.size.x * 0.22f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.7f : 2.5f);
            P.Prop(go, p => h.who != null ? $"Frapper : {h.name}" : $"Regarder : {h.name}", p =>
            {
                if (h.who != null && SideQuests.IsHere(h.who)) SideQuests.TalkTo(h.who);
                else if (h.who != null) P.Say(h.name, "Personne ne répond. Derrière la porte, tout est immobile, comme dans un tableau oublié.", 5f);
                else P.Say(h.name, h.lit != null && GreatLantern.IsLit(h.litFrom) ? h.lit : h.text, 5f);
                return true;
            });
        }

        static Sprite Look(string look)
        {
            switch (look)
            {
                case "refuge": return RealmArt.Cabin(false);
                case "tente": return VolcanoArt.Tent();
                case "epave": return SeaArt.Ship();
                case "forge": return VolcanoArt.AncientForge();
                case "lanterne": return GreatLantern.Art(false);
                default: return null;
            }
        }

        static void Glow(GameObject go, Vector3 at, Color c, float radius, float force) => Farming.NightLight.Create(go.transform, at, c, radius, force);

        void Fire(Vector2 at)
        {
            var go = P.Game.CreateSprite("Feu du camp", BuildArt.Campfire(0), at, transform).gameObject;
            P.Solid(go, 0.7f, 0.4f);
            go.AddComponent<CampfireRest>();
            var fire = go.AddComponent<FrameLoop>();
            fire.frame = BuildArt.Campfire;
            fire.fps = 8f;
            Glow(go, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.6f, 0.3f), 4f, 1.2f);
        }

        void Board(Vector2 at)
        {
            var go = P.Game.CreateSprite("Panneau des terres", PackArt.Load("Decor/Tableau"), at, transform).gameObject;
            P.Solid(go, 0.7f, 0.4f);
            P.Prop(go, p => "Lire le panneau : missions et chemins", p => { OpenBoard(); return true; });
        }

        // ------------------------------------------------------------------ Le panneau

        static void OpenBoard()
        {
            NewDay();
            var e = new List<ShopUI.Entry>();
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                e.Add(new ShopUI.Entry { icon = MapArt.Icon("quete"), label = () => MissionLine(k), onClick = () => ClickMission(k) });
            }
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("lieu"), label = () => "<b>Les chemins…</b>\n<size=19>Choisis un lieu : une petite flèche te montre la route</size>", onClick = OpenRoads });
            ShopUI.Instance?.Open("Missions du jour", e);
        }

        static void OpenRoads()
        {
            var e = new List<ShopUI.Entry>();
            Vector2 me = P.Player.transform.position;
            for (int i = 0; i < Lands.Length; i++)
            {
                var l = Lands[i];
                bool seen = (S.landsSeen & (1 << i)) != 0;
                string text = $"<b>{l.name}</b>{(seen ? "" : "  <color=#ffd870>(à découvrir)</color>")}\n<size=18>À {Mathf.RoundToInt(Vector2.Distance(me, l.center))} pas</size>";
                e.Add(new ShopUI.Entry { icon = MapArt.Icon("lieu"), label = () => text, onClick = () => { ShopUI.Instance.Close(); Guide(l); } });
            }
            ShopUI.Instance?.Open("Où veux-tu aller ?", e);
        }

        static void Guide(Land l)
        {
            MapUI.Flag = l.center + l.arrive;
            P.Toast($"Suis la flèche : {l.name}.", 3.5f);
        }

        // ------------------------------------------------------------------ Les trois missions du jour
        // tripState : un bit « acceptée » (0 à 2) et un bit « finie » (3 à 5) par mission

        static readonly (ItemId item, int n)[] Wanted =
        {
            (ItemId.Bois, 20), (ItemId.Pierre, 15), (ItemId.Radis, 6), (ItemId.Poisson, 2), (ItemId.Papier, 3), (ItemId.Planche, 6), (ItemId.Minerai, 3),
        };

        static int Seed => Mathf.Abs(P.Hash("terres" + LifeManager.Day));
        static int ParcelLand => Seed % (Lands.Length - 1) is var l && l >= 6 ? l + 1 : l; // jamais le camp : on y prend les colis
        static int ParcelPay => ParcelLand >= BigMap.FirstFar ? 120 : 50; // les biomes sont loin
        static (ItemId item, int n) Asked => Wanted[Seed / 11 % Wanted.Length];
        static bool HuntDay => LifeManager.Day % 2 == 0;
        const int HuntCount = 3, WalkCount = 3;

        static bool Taken(int k) => (S.tripState & (1 << k)) != 0;
        static bool Done(int k) => (S.tripState & (8 << k)) != 0;
        static int Walked { get { int n = 0; for (int i = 0; i < Lands.Length; i++) if ((S.tripSeen & (1 << i)) != 0) n++; return n; } }

        static void NewDay()
        {
            if (S.tripDay == LifeManager.Day) return;
            S.tripDay = LifeManager.Day;
            S.tripState = S.tripCount = S.tripSeen = S.findMask = 0;
        }

        static string MissionLine(int k)
        {
            string what;
            if (k == 0) what = $"<b>Un colis pour : {Lands[ParcelLand].name}</b>\n<size=18>Porte-le avant demain. Récompense : {ParcelPay} pièces";
            else if (k == 2) what = $"<b>On a besoin de : {Asked.n} {ItemDatabase.Name(Asked.item)}</b>\n<size=18>À donner ici (tu en as {P.Inv.Count(Asked.item)}). Récompense : 65 pièces";
            else if (HuntDay) what = $"<b>Nettoyer les chemins</b>\n<size=18>Chasse {HuntCount} yokai hors du village ({Mathf.Min(HuntCount, S.tripCount)}/{HuntCount}). Récompense : 70 pièces, 1 âme de yokai";
            else what = $"<b>Le tour des terres</b>\n<size=18>Passe dans {WalkCount} lieux différents ({Mathf.Min(WalkCount, Walked)}/{WalkCount}). Récompense : 60 pièces, 2 onigiri";
            return what + (Done(k) ? "  <color=#a8e89a>(finie)</color>" : k == 2 ? "" : Taken(k) ? "  <color=#ffd870>(en cours)</color>" : "  (accepter)") + "</size>";
        }

        static void ClickMission(int k)
        {
            if (Done(k)) { P.Toast("C'est déjà fait. Reviens demain !"); return; }
            if (k == 2)
            {
                if (!P.Inv.Pay(new[] { new Cost(Asked.item, Asked.n) })) { P.Toast($"Il te faut {Asked.n} {ItemDatabase.Name(Asked.item)}."); return; }
                Finish(2, 65, ItemId.None, 0);
                return;
            }
            if (!Taken(k))
            {
                S.tripState |= 1 << k;
                AudioManager.Play(Sfx.Spirit);
            }
            if (k == 0) { ShopUI.Instance.Close(); Guide(Lands[ParcelLand]); }
            else P.Toast("Mission acceptée !");
        }

        static void Finish(int k, int coins, ItemId item, int n)
        {
            S.tripState |= 8 << k;
            P.Inv.AddCoins(coins);
            if (n > 0) P.Give(item, n);
            Skills.AddXp(12);
            AudioManager.Play(Sfx.Coin);
            string got = $"Mission finie ! +{coins} pièces{(n > 0 ? $", +{n} {ItemDatabase.Name(item)}" : "")}";
            if (Done(0) && Done(1) && Done(2)) { P.Give(ItemId.Cristal, 1); got += ". Les trois du jour : +1 cristal d'esprit !"; }
            P.Toast(got, 5f);
        }

        static void OnYokai(Yokai y, bool defeated)
        {
            if (!defeated || !P.Started || !P.Outside || !HuntDay) return;
            NewDay();
            if (!Taken(1) || Done(1)) return;
            if (++S.tripCount >= HuntCount) Finish(1, 70, ItemId.AmeYokai, 1);
            else P.Toast($"Nettoyer les chemins : {S.tripCount}/{HuntCount}", 2f);
        }

        static void Arrive(int land)
        {
            if (Taken(0) && !Done(0) && land == ParcelLand) Finish(0, ParcelPay, ItemId.None, 0);
            if (HuntDay || !Taken(1) || Done(1) || (S.tripSeen & (1 << land)) != 0) return;
            S.tripSeen |= 1 << land;
            if (Walked >= WalkCount) Finish(1, 60, ItemId.Onigiri, 2);
            else P.Toast($"Le tour des terres : {Walked}/{WalkCount}", 2.5f);
        }

        // ------------------------------------------------------------------ Voyageurs et trouvailles

        static readonly (ItemId item, int n)[] Loot =
        {
            (ItemId.Cristal, 1), (ItemId.Onigiri, 2), (ItemId.GraineLune, 2), (ItemId.Minerai, 2), (ItemId.Planche, 4),
            (ItemId.Papier, 2), (ItemId.Dango, 2), (ItemId.AmeYokai, 1), (ItemId.Talisman, 1),
        };

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.7f;
            if (!P.Started || P.Player == null) return;
            bool outside = P.Outside;
            Vector2 me = P.Player.transform.position;
            if (outside) NewDay();
            if (findsDay != LifeManager.Day)
            {
                findsDay = LifeManager.Day;
                for (int i = 0; i < finds.Length; i++) if (finds[i] != null) { Destroy(finds[i]); finds[i] = null; }
            }
            for (int i = 0; i < Lands.Length; i++)
            {
                var (a, b) = Path(i);
                bool near = outside && Vector2.Distance(me, (a + b) / 2f) < 26f;
                bool walk = near && PackArt.Has && LifeManager.Hour >= 6f && LifeManager.Hour < 21f; // la nuit, chacun rentre
                if (walk && walkers[i] == null) walkers[i] = Walker(i, a, b);
                else if (!walk && walkers[i] != null) { Destroy(walkers[i].gameObject); walkers[i] = null; }

                bool find = near && (S.findMask & (1 << i)) == 0;
                if (find && finds[i] == null) finds[i] = Find(i, a, b);
                else if (!find && finds[i] != null) { Destroy(finds[i]); finds[i] = null; }
                if (finds[i] != null && Random.value < 0.6f)
                    Sparkles.Burst((Vector2)finds[i].transform.position + new Vector2(0f, 0.4f), new[] { new Color(1f, 0.85f, 0.35f), Color.white }, 3, 1.2f, 0.8f, -1f, 0.08f);

                if (outside && !VillageGame.UIBlocking && Vector2.Distance(me, Lands[i].center) < Lands[i].radius) Arrive(i);
            }
        }

        RealmNpc Walker(int i, Vector2 a, Vector2 b)
        {
            int face = (i + LifeManager.Day) % Faces.Length;
            var n = RealmNpc.Create("Voyageur", SideQuests.Sheet(Faces[face]), Color.white, Vector2.Lerp(a, b, Random.value), transform, 0f);
            n.from = a;
            n.to = b;
            n.hint = () => "Discuter avec le voyageur";
            n.talk = () => P.Say("Un voyageur", Chatter[i < Paths.Length && Random.value < 0.5f ? i : Random.Range(6, Chatter.Length)], 5f);
            return n;
        }

        GameObject Find(int i, Vector2 a, Vector2 b)
        {
            int seed = Mathf.Abs(P.Hash("trouvaille" + i + "_" + LifeManager.Day));
            var go = P.Game.CreateSprite("Trouvaille", PlusArt.Satchel(), Vector2.Lerp(a, b, 0.1f + seed % 80 / 100f), transform).gameObject;
            P.Prop(go, p => "Ramasser la trouvaille du jour", p =>
            {
                if ((S.findMask & (1 << i)) != 0) return false;
                S.findMask |= 1 << i;
                var (item, n) = Loot[seed / 7 % Loot.Length];
                int coins = 10 + seed / 3 % 16;
                P.Give(item, n);
                P.Inv.AddCoins(coins);
                AudioManager.Play(Sfx.Pickup);
                P.Toast($"Une trouvaille ! +{n} {ItemDatabase.Name(item)}, +{coins} pièces", 3.5f);
                finds[i] = null;
                Destroy(go);
                return true;
            }, 0.7f);
            return go;
        }
    }
}
