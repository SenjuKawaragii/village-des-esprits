using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Decor;
using Village.Realms;
using Village.Story;

namespace Village.Plus
{
    /// <summary>
    /// Les salles cachées sous les sables mouvants du désert (idée 8, voir Decor/BiomeLife) :
    /// on s'enfonce, on tombe dans une petite salle ancienne avec un coffre (une fois par jour pour chaque tache de sable),
    /// parfois gardée par deux sangliers dorés. L'escalier ramène sur le sable dur, à côté.
    /// </summary>
    public partial class Zones
    {
        const int SW = 20, SH = 13;

        int sandKey;
        Vector2 sandBack;

        static Vector2 SandReturn => Instance != null ? Instance.sandBack : Vector2.zero;

        static readonly string[] SandSteles =
        {
            "« Ici dormait la caravane du roi des sables. Le désert avale ce qu'il aime, et le rend à ceux qui osent tomber. »",
            "« Voyageur, ne crains pas le sable qui bouge : il mène toujours quelque part. »",
            "« Les marchands d'autrefois cachaient leur or sous la dune. Prends-en un peu, laisse le reste au sable. »",
        };

        /// <summary>Tomber dans la salle cachée de cette tache de sables mouvants.</summary>
        public static void EnterSand(int key, Vector2 back)
        {
            if (Instance == null || Network.NetSession.Active) return;
            if (CaveDungeon.InCave || Realms.RealmManager.InRealm || InZone) return;
            Instance.sandKey = Mathf.Abs(key) % 10000;
            Instance.sandBack = back;
            Instance.DoEnter(ZoneKind.Sable);
            P.Toast("Tu passes à travers le sable… et tu tombes dans une salle oubliée !", 4f);
        }

        void BuildSandRoom()
        {
            area = new RealmArea("Salle sous les sables", origin, BiomeDungeonArt.Floor(6, SW, SH), SW, SH);

            var exit = Put("Escalier de sable", StoryWorld.Stairs(true), At(3f, 0.25f), 0f, -40);
            P.Prop(exit.gameObject, p => "Remonter à la surface", p => { ExitToVillage(); return true; }, 1f);
            area.Reserve(At(3f, 2.5f));

            var stele = Put("Stèle", StoryWorld.Stele(), At(6f, 10.5f), 0.8f);
            string text = SandSteles[sandKey % SandSteles.Length];
            P.Prop(stele.gameObject, p => "Lire la stèle", p => { P.Say("Stèle à moitié ensablée", text, 8f); return true; });

            foreach (var c in new[] { new Vector2(8f, 3.5f), new Vector2(8f, 9f), new Vector2(13f, 3.5f), new Vector2(13f, 9f) })
                Put("Colonne de grès", BiomeDungeonArt.Sandstone(), At(c.x, c.y), 0.8f);
            foreach (var c in new[] { new Vector2(1.5f, 11f), new Vector2(18.5f, 11f), new Vector2(18.5f, 1.5f) })
                Put("Brasero", StoryWorld.Brazier(true), At(c.x, c.y), 0.6f);
            Glow(Root, At(10f, 6.5f), new Color(1f, 0.75f, 0.45f), 8f, 0.7f);

            int key = 10000 + sandKey;
            bool empty = BiomeLife.Taken(key);
            void Chest()
            {
                if (area == null) return;
                var chest = area.AddChest(At(16f, 6.5f), p => OpenSandChest(p, key));
                if (!BiomeLife.Taken(key)) Glow(chest.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 2.5f, 1f);
            }

            // Une fois sur trois, le coffre est gardé (seulement s'il est plein) : il apparaît quand les gardiens sont vaincus
            if (!empty && sandKey % 3 == 0 && YokaiSpawner.Instance != null)
            {
                var gold = new Color(1f, 0.85f, 0.35f);
                Foe(YokaiKind.Sanglier, At(14f, 3f), gold, 5);
                Foe(YokaiKind.Sanglier, At(14f, 10f), gold, 5);
                P.Say("Grognements", "Deux sangliers dorés gardent le trésor de la caravane ! Le coffre apparaîtra quand ils seront vaincus.", 5f);
                onCleared = () => { AudioManager.Play(Sfx.Spirit); Chest(); };
            }
            else Chest();
            area.Reserve(At(16f, 6.5f));

            for (int x = 2; x < SW - 1; x++) for (int y = 2; y < SH - 1; y++) area.Reserve(At(x, y));
            area.Scatter(BiomeDungeonArt.Small(6, 0), 6, false, 0.6f, 1300 + sandKey);
        }

        void OpenSandChest(Player.PlayerInteractor p, int key)
        {
            if (!BiomeLife.TakeFind(key)) { P.Toast("Le coffre est vide : le sable le remplira demain.", 4f); return; }
            AudioManager.Play(Sfx.Coin);
            p.Inventory.AddCoins(50);
            P.Give(ItemId.MineraiOr, 2);
            ItemId[] extras = { ItemId.Perle, ItemId.Cristal, ItemId.LingotOr, ItemId.PierreFeu };
            var extra = extras[Random.Range(0, extras.Length)];
            P.Give(extra, 1);
            bool diamond = Random.value < 0.1f;
            if (diamond) P.Give(ItemId.Diamant, 1);
            Skills.AddXp(15);
            Sparkles.Burst(At(16f, 7.5f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 24, 5f, 0.9f);
            P.Toast($"Le trésor des sables : +50 pièces, +2 minerais d'or, +1 {ItemDatabase.Name(extra)}{(diamond ? ", +1 diamant !" : "")}", 5f);
        }
    }
}
