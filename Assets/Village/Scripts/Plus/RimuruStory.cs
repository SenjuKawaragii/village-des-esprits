using UnityEngine;
using Village.Audio;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// L'histoire de Rimuru, en cinq chapitres (on avance en lui parlant, « Son histoire… ») :
    /// 0. à 3 cœurs, il raconte la tempête → 1. retrouver la garde de son sabre au hameau de l'est →
    /// 2. la rapporter avec 3 lingots et 3 cristaux : le sabre de givre est reforgé →
    /// 3. s'entraîner (Rimuru niveau 4) → 4. à 7 cœurs, gravir le sommet ensemble et vaincre l'Ombre du Givre → 5. fini.
    ///
    /// Ses niveaux : chaque yokai vaincu près de lui le fait progresser (dégâts et attaques de glace).
    /// </summary>
    public class RimuruStory : MonoBehaviour
    {
        static PlusState S => P.S;
        static readonly Vector2 ShardSpot = new Vector2(29.5f, 1f);
        GameObject shard;

        // ------------------------------------------------------------------ Niveaux

        public const int MaxLevel = 10;
        static int Needed(int level) => 4 * level * (level - 1);

        public static int Level
        {
            get
            {
                int l = 1;
                while (l < MaxLevel && S.rimuruXp >= Needed(l + 1)) l++;
                return l;
            }
        }

        public static int Damage => 1 + (Level >= 3 ? 1 : 0) + (Level >= 7 ? 1 : 0) + (S.rimuruChapter >= 3 ? 1 : 0);
        public static string LevelText => Level >= MaxLevel ? $"niveau {Level} (maximum)" : $"niveau {Level} ({S.rimuruXp}/{Needed(Level + 1)})";

        void OnEnable() => Yokai.Vanishing += OnYokaiGone;
        void OnDisable() => Yokai.Vanishing -= OnYokaiGone;

        static void OnYokaiGone(Yokai y, bool defeated)
        {
            var pos = RimuruNpc.Position;
            if (!defeated || !RimuruNpc.Following || pos == null || Vector2.Distance(pos.Value, y.transform.position) > 9f) return;
            int before = Level;
            S.rimuruXp += y.kind == YokaiKind.Samourai || y.kind == YokaiKind.Oni ? 3 : 2;
            if (Level == before) return;
            AudioManager.Play(Sfx.Spirit);
            string power = Level == 2 ? " Il lance maintenant des éclats de glace !" : Level == 5 ? " Il maîtrise la Nova de givre !" : Level == 3 || Level == 7 ? " Ses coups sont plus forts." : "";
            P.Toast($"Rimuru passe au niveau {Level} !{power}", 4f);
        }

        // ------------------------------------------------------------------ Attaques de glace (appelées par RimuruNpc pendant le combat)

        static float nextIce, nextNova;

        public static bool TryIce(Vector2 from, Yokai target, float distance)
        {
            if (Level >= 5 && distance < 1.8f && Time.time >= nextNova)
            {
                nextNova = Time.time + 9f;
                Weapons.Wave(from + new Vector2(0f, 0.4f), 2.4f, new Color(0.6f, 0.9f, 1f), 0.45f);
                Weapons.HitAround(from + new Vector2(0f, 0.4f), 2.4f, Damage);
                AudioManager.Play(Sfx.Spirit);
                return true;
            }
            if (Level < 2 || distance < 1.2f || Time.time < nextIce) return false;
            nextIce = Time.time + (Level >= 8 ? 1.6f : 2.6f);
            Vector2 hand = from + new Vector2(0f, 0.5f);
            Projectile.Shoot(PlusArt.Ice(), hand, (Vector2)target.transform.position + new Vector2(0f, 0.4f) - hand, 11f, 6f, Damage, pierce: S.rimuruChapter >= 3);
            AudioManager.Play(Sfx.Swing);
            return true;
        }

        // ------------------------------------------------------------------ Les chapitres

        /// <summary>Ce qu'il faut faire maintenant (pour le journal), ou null si l'histoire est finie.</summary>
        public static string Task
        {
            get
            {
                if (!LifeManager.State.rimuruArrived) return null;
                switch (S.rimuruChapter)
                {
                    case 0: return RimuruNpc.Hearts >= 3 ? "Demande à Rimuru de raconter son histoire." : "Deviens ami avec Rimuru (3 cœurs) pour connaître son histoire.";
                    case 1: return "Retrouve la garde de son sabre au hameau abandonné de l'est (marqué sur la carte).";
                    case 2: return "Rapporte la garde à Rimuru, avec 3 lingots et 3 cristaux d'esprit.";
                    case 3: return Level >= 4 ? "Rimuru est prêt : parle-lui." : $"Combattez des yokai ensemble : Rimuru doit atteindre le niveau 4 ({LevelText}).";
                    case 4: return RimuruNpc.Hearts >= 7 ? "Avec Rimuru, prends le sentier du sommet, près du temple de la montagne (au nord)." : "Deviens encore plus proche de Rimuru (7 cœurs) avant l'ascension.";
                    default: return null;
                }
            }
        }

        public static Vector2? Target => !LifeManager.State.rimuruArrived ? null : S.rimuruChapter == 1 ? ShardSpot : S.rimuruChapter == 4 && RimuruNpc.Hearts >= 7 ? (Vector2?)Zones.SummitGate : null;

        static readonly Cost[] SwordCost = { new Cost(ItemId.Lingot, 3), new Cost(ItemId.Cristal, 3) };

        static void Tell(params string[] lines) =>
            SceneUI.Play(new System.Collections.Generic.List<string>(lines).ConvertAll(l => new SceneUI.Line("Rimuru", l)), null, null);

        public static void Talk()
        {
            ShopUI.Instance?.Close();
            switch (S.rimuruChapter)
            {
                case 0:
                    if (RimuruNpc.Hearts < 3) { P.Say("Rimuru", "« Mon histoire ? … On se connaît encore trop peu. Un jour, promis. »", 5f); return; }
                    S.rimuruChapter = 1;
                    Tell("« Je viens d'un village dans la montagne, là où la neige ne fond jamais. On y forgeait des sabres de givre. »",
                        "« Un soir, une ombre est descendue du sommet. L'Ombre du Givre. Elle a amené la tempête… celle qui a tout détruit, ici aussi. »",
                        "« Mon sabre s'est brisé ce soir-là. En fuyant, j'ai perdu sa garde près du hameau abandonné, à l'est. »",
                        "« Sans elle, je ne suis qu'un garçon avec un morceau de métal. Tu m'aiderais à la retrouver ? »");
                    return;
                case 1: P.Say("Rimuru", "« La garde doit être au hameau de l'est. Elle brille un peu, bleue comme la glace. »", 5f); return;
                case 2:
                    if (!P.Inv.Pay(SwordCost)) { P.Say("Rimuru", $"« Ma garde ! Tu l'as retrouvée ! Pour reforger la lame, il faut encore : {P.Inv.MissingText(SwordCost)}. »", 6f); return; }
                    S.rimuruChapter = 3;
                    AudioManager.Play(Sfx.Build);
                    Skills.AddXp(15);
                    Tell("« Regarde bien. Chez nous, on ne forge pas avec le feu… on forge avec le froid. »", "(Les cristaux se posent sur la lame. L'air devient glacé. Une lumière bleue court le long du métal.)",
                        "« Le voilà. Mon sabre de givre. Tu sens comme l'air chante ? »", "« Entraînons-nous contre les yokai. Quand je serai prêt, on montera là-haut. Ensemble. »");
                    return;
                case 3:
                    if (Level < 4) { P.Say("Rimuru", $"« Pas encore. Je dois m'entraîner davantage. » ({LevelText}, il faut le niveau 4)", 5f); return; }
                    S.rimuruChapter = 4;
                    Tell("« Je le sens. Je n'ai plus peur. »", "« Le sentier du sommet part du temple de la montagne, tout au nord. L'Ombre du Givre y dort encore. »", "« Je ne te demande pas de te battre à ma place. Juste… d'être là. »");
                    return;
                case 4: P.Say("Rimuru", RimuruNpc.Hearts >= 7 ? "« Le sentier part du temple de la montagne, au nord. Je te suis ! »" : "« Bientôt. Encore quelques repas ensemble, d'abord ! » (7 cœurs)", 5f); return;
                default: P.Say("Rimuru", "« Il ne neige plus là-haut, tu as vu ? … C'est grâce à toi. »", 5f); return;
            }
        }

        public static bool UseSummit()
        {
            if (S.rimuruChapter < 4) { P.Say("Sentier du sommet", "Le vent hurle et le chemin est couvert de glace. Ce n'est pas le moment d'y aller.", 4f); return true; }
            if (S.rimuruChapter >= 5) { P.Say("Sentier du sommet", "Le ciel est clair, là-haut. L'Ombre ne reviendra plus.", 4f); return true; }
            if (RimuruNpc.Hearts < 7 || !RimuruNpc.Following) { P.Say("Sentier du sommet", "Pas sans Rimuru : il faut 7 cœurs d'amitié, et qu'il se balade avec toi.", 5f); return true; }
            Zones.Enter(ZoneKind.Sommet);
            return true;
        }

        /// <summary>L'Ombre du Givre est vaincue.</summary>
        public static void Finish()
        {
            if (S.rimuruChapter >= 5) return;
            S.rimuruChapter = 5;
            S.frostSword = true;
            P.Inv.AddCoins(300);
            P.Give(ItemId.Cristal, 5);
            Skills.AddXp(80);
            RimuruNpc.AddFriendship(15);
            AudioManager.Play(Sfx.Spirit);
            SceneUI.Play(new System.Collections.Generic.List<SceneUI.Line>
            {
                new SceneUI.Line("", "L'Ombre du Givre se défait en flocons. Pour la première fois depuis des années, le soleil touche le sommet."),
                new SceneUI.Line("Rimuru", "« … C'est fini. C'est vraiment fini. »"),
                new SceneUI.Line("Rimuru", "« Mon maître disait : un sabre de givre, ça se partage en deux, le jour où on trouve quelqu'un à qui confier son dos. »"),
                new SceneUI.Line("Rimuru", "« Tiens. La moitié est à toi. »"),
                new SceneUI.Line("", "Tu reçois le sabre de givre ! (+1 dégât, et son coup spécial lance une lame de glace)\n+300 pièces, +5 cristaux d'esprit."),
            }, null, null);
        }

        // ------------------------------------------------------------------ La garde du sabre, au hameau de l'est

        void Update()
        {
            bool want = P.Started && S.rimuruChapter == 1 && LifeManager.State.rimuruArrived;
            if (want == (shard != null)) return;
            if (!want) { Destroy(shard); shard = null; return; }
            P.ClearAround(ShardSpot, 1.2f, true);
            var sr = P.Game.CreateSprite("Garde du sabre de givre", PlusArt.Ice(), ShardSpot + new Vector2(0f, 0.3f), transform, 0, lit: false);
            sr.gameObject.AddComponent<Story.Pulse>();
            shard = sr.gameObject;
            P.Prop(shard, p => "Ramasser la garde du sabre", p =>
            {
                S.rimuruChapter = 2;
                AudioManager.Play(Sfx.Spirit);
                P.Say("La garde du sabre", "Elle est froide comme la glace, et elle pulse doucement, comme un cœur. Rimuru va être fou de joie.", 6f);
                return true;
            }, 0.8f);
        }
    }
}
