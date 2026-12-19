using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Combat;
using Village.Life;
using Village.Plus;

namespace Village.Decor
{
    /// <summary>
    /// Les grands lieux des nouvelles terres (voir BigMap) : leur décor, et le petit cadeau la première fois qu'on y arrive.
    /// Le décor passe par VillageDecor : il suit les saisons et s'efface là où le joueur construit.
    /// </summary>
    public partial class VillageDecor
    {
        static readonly Color LampColor = new Color(1f, 0.78f, 0.45f);

        void BuildLands()
        {
            var rnd = new System.Random(314);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector2 C(int i) => BigMap.Lands[i].center;
            void Lamp(float x, float y) => Light(Add("Lanterne de pierre", VillageArt.StoneLantern(), x, y, 0, 1, 1, 0.6f, 1), 1.15f, LampColor, 3.2f, 0.95f);
            void Flowers(Vector2 c, float rx, float ry, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = R(0f, 6.283f), k = Mathf.Sqrt(R(0f, 1f));
                    int kind = rnd.Next(6);
                    var p = Add("Fleurs des champs", VillageArt.Wildflowers(kind), c.x + Mathf.Cos(a) * k * rx, c.y + Mathf.Sin(a) * k * ry, 0);
                    p.flower = p.go.GetComponent<SpriteRenderer>();
                    p.kind = kind;
                }
            }

            // 0. Le grand lac : on y pêche, depuis n'importe quelle rive
            var lake = BigMap.Lake;
            var water = Game.CreateSprite("Grand lac", LifeArt.Pond(lake.width, lake.height, 23), new Vector3(lake.x + lake.width / 2f, lake.y, 0f), transform, -70);
            var shore = water.gameObject.AddComponent<PolygonCollider2D>();
            var ring = new Vector2[20];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i / (float)ring.Length * Mathf.PI * 2f;
                ring[i] = new Vector2(Mathf.Cos(a) * (lake.width / 2f - 0.35f), lake.height / 2f - 0.45f + Mathf.Sin(a) * (lake.height / 2f - 0.45f));
            }
            shore.points = ring;
            water.gameObject.AddComponent<FishingSpot>();
            foreach (var (x, y, v) in new[] { (37.4f, 42f, 0), (38.2f, 40.2f, 1), (54.4f, 46.6f, 2), (53.6f, 48.2f, 3), (41f, 49f, 4), (50.6f, 39.4f, 5), (55f, 43.4f, 1) })
                Add("Roseaux", VillageArt.Reeds(v), x, y, 0, 1, 1);
            Add("Banc et ombrelle", VillageArt.TeaBench(), 45.5f, 37.4f, 0, 3, 1, 2.2f, 3);
            Lamp(42.8f, 37.6f); Lamp(48.6f, 37.6f);
            Flowers(new Vector2(46f, 36.2f), 7f, 1f, 12);

            // 1. La bambouseraie : un grand cercle de bambous, une allée au sud, des jizos au milieu
            var c1 = C(1);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 13 + row * 3; i++)
                {
                    float a = (i + row * 0.5f) / (13f + row * 3f) * Mathf.PI * 2f, d = 4.6f + row * 1.9f;
                    var at = c1 + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.85f);
                    if (Mathf.Abs(at.x - c1.x) < 1.9f && at.y < c1.y) continue; // l'allée
                    Add("Bambou", VillageArt.Bamboo((i + row) % 4), at.x, at.y, 0, 2, 1, 1.4f, 2);
                }
            for (int i = 0; i < 3; i++) Add("Jizo", VillageArt.Jizo(), c1.x - 1.4f + i * 1.4f, c1.y + 1.4f, 0, 1, 1, 0.5f, 1);
            Lamp(c1.x - 1.8f, c1.y - 7.6f); Lamp(c1.x + 1.8f, c1.y - 7.6f);

            // 2. Le verger : trois rangs d'arbres qui changent avec les saisons
            var c2 = C(2);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++) Tree(c2.x - 6.6f + i * 4.4f, c2.y - 5.5f + row * 4.6f, 0);
            Add("Charrette fleurie", PackArt.Load("Decor/CharretteFleurs"), c2.x + 0.2f, c2.y - 7.6f, 0, 2, 1, 1.2f, 2);
            Flowers(c2, 9f, 7f, 22);

            // 3. Le cercle des gardiens
            var c3 = C(3);
            string[] statues = { "StatueGardien", "StatueBouddha", "StatueGrenouille", "StatueGardien", "StatueBouddha", "StatueGrenouille", "StatueGardien", "StatueBouddha" };
            for (int i = 0; i < statues.Length; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.39f;
                Add("Statue", PackArt.Load("Decor/" + statues[i]), c3.x + Mathf.Cos(a) * 5.4f, c3.y + Mathf.Sin(a) * 4.4f, 0, 1, 1, 1f, 2);
            }
            var crystal = Add("Cristal des gardiens", PackArt.Load("Decor/StatueCristal"), c3.x, c3.y, 0, 1, 1, 1f, 2);
            Light(crystal, 1f, new Color(0.55f, 0.8f, 1f), 4.5f, 1.1f);

            // 4. La source chaude : un vrai bain, qui soigne
            var c4 = C(4);
            var bath = Add("Source chaude", LifeArt.Onsen(), c4.x, c4.y - 1f, 0, 4, 2, 3.4f, 4);
            if (bath != null)
            {
                P.Prop(bath.go, p => "Se baigner (soigne tout)", p =>
                {
                    var h = p.GetComponent<PlayerHealth>();
                    if (h == null || h.IsFull) { P.Toast("L'eau est délicieuse. Tu es en pleine forme !"); return true; }
                    h.Heal(h.maxHearts * 4);
                    AudioManager.Play(Sfx.Water);
                    P.Toast("Aaah… Tous tes cœurs sont revenus !");
                    return true;
                });
                Light(bath, 1.6f, LampColor, 4f, 0.8f);
            }
            foreach (var (x, y, v) in new[] { (-4.6f, 1.4f, 0), (4.6f, 1.2f, 1), (-5.4f, -1.2f, 2), (5.4f, -1.6f, 3), (-2.6f, 3.2f, 1), (2.6f, 3.4f, 0) })
                Add("Bambou", VillageArt.Bamboo(v), c4.x + x, c4.y + y, 0, 2, 1, 1.4f, 2);
            Lamp(c4.x - 3f, c4.y - 2.4f); Lamp(c4.x + 3f, c4.y - 2.4f);

            // 5. Le grand champ de fleurs, avec un grand arbre au milieu
            Tree(C(5).x, C(5).y, 0);
            Flowers(C(5), 10f, 6.5f, 85);

            // 6. Le camp des voyageurs
            var c6 = C(6);
            Add("Banc et ombrelle", VillageArt.TeaBench(), c6.x - 3.4f, c6.y + 1f, 0, 3, 1, 2.2f, 3);
            Add("Caisses du marché", VillageArt.Crates(), c6.x + 3.6f, c6.y + 1.4f, 0, 2, 1, 1.6f, 2);
            Add("Bois empilé", VillageArt.WoodPile(), c6.x + 4.4f, c6.y - 1.6f, 0, 2, 1, 1.6f, 2);
            Add("Charrette", PackArt.Load("Decor/Charrette"), c6.x - 4f, c6.y - 2.4f, 0, 2, 1, 1.2f, 2);
            foreach (float x in new[] { -6f, 6f }) Add("Bannière", PackArt.Load("Decor/Banniere"), c6.x + x, c6.y - 0.4f, 0, 1, 1, 0f, 1);
            Garland(c6.x - 3.4f, c6.x + 3.4f, c6.y + 2.6f, 0);
            Lamp(c6.x, c6.y - 1f);

            // 7. La clairière des torii : une allée de portes rouges
            var c7 = C(7);
            for (int i = 0; i < 5; i++)
            {
                var gate = Add("Torii", PackArt.Load("Decor/Torii"), c7.x, c7.y - 6f + i * 2.6f, 0, 3, 1, 0f, 0);
                if (gate == null) continue;
                foreach (float x in new[] { -1.1f, 1.1f })
                {
                    var post = gate.go.AddComponent<BoxCollider2D>();
                    post.size = new Vector2(0.4f, 0.3f);
                    post.offset = new Vector2(x, 0.15f);
                }
            }
            for (int i = 0; i < 3; i++) { Lamp(c7.x - 2.8f, c7.y - 4.8f + i * 4f); Lamp(c7.x + 2.8f, c7.y - 4.8f + i * 4f); }
        }

        float nextLook;

        /// <summary>On arrive pour la première fois dans un lieu : son nom, et un cadeau.</summary>
        void LookAround()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.7f;
            if (!P.Started || !P.Outside || P.Busy || VillageGame.UIBlocking || P.Player == null) return;
            Vector2 me = P.Player.transform.position;
            for (int i = 0; i < BigMap.Lands.Length; i++)
            {
                var l = BigMap.Lands[i];
                if ((P.S.landsSeen & (1 << i)) != 0 || Vector2.Distance(me, l.center) > l.radius) continue;
                P.S.landsSeen |= 1 << i;
                P.Give(l.gift, l.count);
                P.Inv.AddCoins(40);
                int seen = 0;
                for (int k = 0; k < BigMap.Lands.Length; k++) if ((P.S.landsSeen & (1 << k)) != 0) seen++;
                AudioManager.Play(Sfx.Pickup);
                P.Say(l.name, l.text, 7f);
                P.Toast($"Lieu découvert ({seen}/{BigMap.Lands.Length}) : +{l.count} {ItemDatabase.Name(l.gift)}, +40 pièces", 5f);
                return;
            }
        }
    }
}
