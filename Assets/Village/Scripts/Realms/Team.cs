using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Plus;
using Village.Spirits;

namespace Village.Realms
{
    /// <summary>La nature d'un esprit. Elle compte au combat (voir Team.Factor).</summary>
    public enum Kind { Esprit, Feu, Eau, Plante, Pierre, Glace, Vent, Foudre, Metal, Ombre, Lumiere }

    /// <summary>
    /// L'équipe : Kurama, toujours là, et jusqu'à cinq créatures capturées. Une seule se bat à tes côtés, les autres attendent.
    /// Les niveaux, la vie, l'attaque et la nature de chacune se calculent ici. (La fenêtre est dans TeamUI.)
    /// </summary>
    public static class Team
    {
        public const int Size = 5, MaxLevel = 50;

        // ------------------------------------------------------------------ La nature

        static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>
        {
            { "Boulotte", Kind.Plante }, { "Champidou", Kind.Plante }, { "Gobeflaque", Kind.Eau }, { "Noctille", Kind.Ombre }, { "Cailloupin", Kind.Pierre }, { "Plumeau", Kind.Vent },
            { "Rongecable", Kind.Foudre }, { "Boulon", Kind.Metal }, { "Givrelune", Kind.Glace }, { "Cornecristal", Kind.Pierre }, { "Neochat", Kind.Foudre }, { "Meduvolt", Kind.Foudre },
            { "Pinceroc", Kind.Pierre }, { "Ondulys", Kind.Eau }, { "Kagetsuki", Kind.Ombre }, { "Aurorelle", Kind.Lumiere }, { "Umbrave", Kind.Ombre }, { "Glaciaire", Kind.Glace },
            { "Kabutron", Kind.Metal }, { "Solyphee", Kind.Feu }, { "Tatsunami", Kind.Eau },
            { "Bullotin", Kind.Eau }, { "Corallin", Kind.Pierre }, { "Perlune", Kind.Lumiere }, { "Voilombre", Kind.Vent }, { "Lanterneau", Kind.Ombre },
            { "Taupignon", Kind.Pierre }, { "Lampyrion", Kind.Lumiere }, { "Gemmadon", Kind.Pierre },
            { "Braselin", Kind.Feu }, { "Cendreluve", Kind.Vent }, { "Scorilave", Kind.Feu }, { "Wanyudo", Kind.Feu },
            { "Kogumo", Kind.Plante }, { "Hitodama", Kind.Ombre }, { "Kuro", Kind.Ombre }, { "Mumei", Kind.Esprit },
            { "Tsuchigumo", Kind.Pierre }, { "YukiOnna", Kind.Glace }, { "Gashadokuro", Kind.Ombre }, { "Ryuzan", Kind.Feu }, { "Titan9", Kind.Metal }, { "Orochi", Kind.Esprit }, { "Umibozu", Kind.Eau }, { "Omukade", Kind.Pierre },
        };
        public static Kind KindOf(string id) => id != null && kinds.TryGetValue(id, out var k) ? k : Kind.Esprit;

        /// <summary>La nature de Kurama change avec sa forme.</summary>
        public static Kind KuramaKind
        {
            get
            {
                switch (KitsuPowers.Look)
                {
                    case 1: case 4: return Kind.Feu;
                    case 2: return Kind.Lumiere;
                    case 3: return Kind.Ombre;
                    case 5: return Kind.Plante;
                    case 6: return Kind.Glace;
                    default: return Kind.Esprit;
                }
            }
        }

        static readonly string[] kindNames = { "Esprit", "Feu", "Eau", "Plante", "Pierre", "Glace", "Vent", "Foudre", "Métal", "Ombre", "Lumière" };
        static readonly string[] kindColors = { "8a6ad0", "d8562a", "2f7fd0", "4a9a3a", "8a7458", "4aa8c8", "6aa890", "c89a1a", "6a7490", "4a3a70", "c8983a" };
        public static string KindName(Kind k) => kindNames[(int)k];
        public static Color KindColor(Kind k) => PixelCanvas.Hex(kindColors[(int)k]);

        /// <summary>Contre quoi chaque nature est forte (dans l'ordre de Kind).</summary>
        static readonly Kind[][] strong =
        {
            new Kind[0], new[] { Kind.Plante, Kind.Glace, Kind.Metal }, new[] { Kind.Feu, Kind.Pierre }, new[] { Kind.Eau, Kind.Pierre }, new[] { Kind.Feu, Kind.Foudre },
            new[] { Kind.Plante, Kind.Vent }, new[] { Kind.Plante, Kind.Feu }, new[] { Kind.Eau, Kind.Metal }, new[] { Kind.Glace, Kind.Pierre }, new[] { Kind.Esprit, Kind.Lumiere }, new[] { Kind.Ombre, Kind.Esprit },
        };
        public static bool Beats(Kind a, Kind b) => System.Array.IndexOf(strong[(int)a], b) >= 0;
        public static float Factor(Kind a, Kind b) => Beats(a, b) == Beats(b, a) ? 1f : Beats(a, b) ? 1.5f : 0.75f;

        public static string StrongText(Kind k)
        {
            if (strong[(int)k].Length == 0) return "ni point fort ni point faible marqué";
            string s = "", weak = "";
            foreach (var o in strong[(int)k]) s += (s == "" ? "" : ", ") + KindName(o);
            for (int i = 0; i < strong.Length; i++) if (Beats((Kind)i, k)) weak += (weak == "" ? "" : ", ") + KindName((Kind)i);
            return "fort contre " + s + (weak == "" ? "" : " · faible contre " + weak);
        }

        // ------------------------------------------------------------------ Le niveau et les chiffres

        static int BaseLevel(Rarity r) => r == Rarity.Commune ? 3 : r == Rarity.Rare ? 8 : r == Rarity.TresRare ? 14 : 20;
        /// <summary>L'expérience à gagner pour monter de k niveaux.</summary>
        static int Total(int k) => 6 * k + 2 * k * k;
        static int Ups(int xp) => Mathf.FloorToInt((-6f + Mathf.Sqrt(36f + 8f * Mathf.Max(0, xp))) / 4f + 0.0001f);

        public static int Level(CapturedSave c)
        {
            var i = CreatureDatabase.Get(c.id);
            return Mathf.Min(MaxLevel, (i != null ? BaseLevel(i.rarity) : 1) + Ups(c.xp));
        }

        /// <summary>Le chemin vers le niveau suivant : ce qu'on a, et ce qu'il faut.</summary>
        public static (int have, int need) XpBar(CapturedSave c)
        {
            if (Level(c) >= MaxLevel) return (1, 1);
            int k = Ups(c.xp);
            return (c.xp - Total(k), Total(k + 1) - Total(k));
        }

        public static int MaxHp(CapturedSave c)
        {
            var i = CreatureDatabase.Get(c.id);
            return i == null ? 1 : Mathf.RoundToInt((4 + i.hp * (1f + 0.06f * Level(c))) * (c.evolved ? 1.3f : 1f));
        }
        public static int Hp(CapturedSave c) => Mathf.Clamp(MaxHp(c) - c.hurt, 0, MaxHp(c));
        public static int Attack(CapturedSave c)
        {
            var i = CreatureDatabase.Get(c.id);
            return i == null ? 1 : Mathf.Max(1, i.damage / 2 + 1 + Level(c) / 8) + (c.evolved ? 2 : 0);
        }
        public static int Defense(CapturedSave c)
        {
            var k = KindOf(c.id);
            return Level(c) / 12 + (k == Kind.Pierre || k == Kind.Metal ? 1 : 0);
        }
        public static int Speed(CapturedSave c)
        {
            var i = CreatureDatabase.Get(c.id);
            return i == null ? 1 : Mathf.RoundToInt(i.speed * 10f);
        }
        public static string NameOf(CapturedSave c) => !string.IsNullOrWhiteSpace(c.nick) ? c.nick : c.evolved && CreatureDatabase.Get(c.id) != null ? Evolution.NameOf(CreatureDatabase.Get(c.id)) : CreatureDatabase.Get(c.id)?.name ?? c.id;

        /// <summary>Épuisée : elle doit retrouver la moitié de sa vie avant de revenir se battre.</summary>
        public static bool Tired(CapturedSave c) => c.tired && Hp(c) * 2 < MaxHp(c);

        // ------------------------------------------------------------------ Qui est dans l'équipe

        static RealmSave Data => CreatureCollection.Data;
        public static bool In(CapturedSave c) => c != null && (c.role == CreatureRole.Compagnon || c.role == CreatureRole.Equipe);

        /// <summary>Les créatures de l'équipe, dans l'ordre choisi (sans Kurama).</summary>
        public static List<CapturedSave> Members
        {
            get
            {
                var list = new List<CapturedSave>();
                foreach (var id in Data.team)
                {
                    var c = CreatureCollection.Find(id);
                    if (In(c)) list.Add(c);
                }
                return list;
            }
        }
        public static CapturedSave Out => Data.creatures.Find(c => c.role == CreatureRole.Compagnon);
        public static bool Full => Members.Count >= Size;

        /// <summary>Remet la liste d'accord avec les rôles (vieilles sauvegardes comprises).</summary>
        public static void Fix()
        {
            if (Data.team == null) Data.team = new List<string>();
            Data.creatures.RemoveAll(c => c == null || CreatureDatabase.Get(c.id) == null);
            var seen = new HashSet<string>();
            Data.team.RemoveAll(id => !In(CreatureCollection.Find(id)) || !seen.Add(id));
            foreach (var c in Data.creatures)
            {
                if (!In(c) || Data.team.Contains(c.id)) continue;
                if (Data.team.Count < Size) Data.team.Add(c.id);
                else c.role = CreatureRole.Repos;
            }
            if (Data.teamReady) return;
            Data.teamReady = true; // une partie d'avant l'équipe : les créatures au repos la rejoignent
            foreach (var c in Data.creatures)
                if (c.role == CreatureRole.Repos && Data.team.Count < Size) { c.role = CreatureRole.Equipe; Data.team.Add(c.id); }
        }

        public static bool Join(CapturedSave c)
        {
            if (In(c)) return true;
            if (Full) { P.Toast("Ton équipe est pleine : Kurama et cinq créatures. Mets d'abord quelqu'un en réserve.", 4f); return false; }
            c.role = CreatureRole.Equipe;
            Data.team.Remove(c.id);
            Data.team.Add(c.id);
            return true;
        }

        public static void Leave(CapturedSave c, CreatureRole role)
        {
            Data.team.Remove(c.id);
            c.role = role;
        }

        /// <summary>Cette créature sort se battre, la précédente rentre.</summary>
        public static bool Send(CapturedSave c)
        {
            if (Tired(c)) { P.Toast(NameOf(c) + " est encore trop fatigué."); return false; }
            if (!Join(c)) return false;
            var old = Out;
            if (old != null) old.role = CreatureRole.Equipe;
            c.role = CreatureRole.Compagnon;
            c.tired = false;
            AudioManager.Play(Sfx.Spirit);
            CreatureCollection.Instance?.Refresh();
            return true;
        }

        public static void Recall()
        {
            var old = Out;
            if (old == null) return;
            old.role = CreatureRole.Equipe;
            AudioManager.Play(Sfx.Click);
            CreatureCollection.Instance?.Refresh();
        }

        /// <summary>Touche Tab : la créature suivante en forme.</summary>
        public static void Next()
        {
            var list = Members;
            if (list.Count == 0) { P.Toast("Aucune créature dans ton équipe pour l'instant."); return; }
            int at = list.FindIndex(c => c.role == CreatureRole.Compagnon);
            for (int i = 1; i <= list.Count; i++)
            {
                var c = list[(at + i) % list.Count];
                if (c.role == CreatureRole.Compagnon || Tired(c)) continue;
                if (Send(c)) P.Toast(NameOf(c) + ", à toi !", 1.8f);
                return;
            }
            P.Toast(at >= 0 && list.Count == 1 ? "C'est ta seule créature." : "Les autres sont trop fatiguées.");
        }

        /// <summary>Change la place d'une créature dans l'équipe.</summary>
        public static void Shift(CapturedSave c, int by)
        {
            int i = Data.team.IndexOf(c.id), to = i + by;
            if (i < 0 || to < 0 || to >= Data.team.Count) return;
            Data.team[i] = Data.team[to];
            Data.team[to] = c.id;
        }

        // ------------------------------------------------------------------ Se battre, apprendre, se reposer

        /// <summary>Un ennemi est vaincu : celle qui se bat apprend le plus, l'équipe un peu aussi.</summary>
        public static void Learn(int xp)
        {
            if (Out != null) Jobs.Gain(Job.Dressage, 2, 0);
            xp = Jobs.TeamXp(xp);
            foreach (var c in Members) Gain(c, c.role == CreatureRole.Compagnon ? xp : Mathf.Max(1, xp / 3));
        }

        public static void Gain(CapturedSave c, int xp)
        {
            int before = Level(c);
            c.xp += xp;
            int now = Level(c);
            if (now <= before) { Evolution.Check(c); return; } // (une créature déjà grande avant les évolutions)
            P.Toast($"{NameOf(c)} passe au niveau {now} !", 3f);
            AudioManager.Play(Sfx.Spirit);
            CreatureCollection.Instance?.LevelUp(c);
            Evolution.Check(c);
        }

        /// <summary>La créature qui se bat prend un coup. Vrai = elle n'en peut plus.</summary>
        public static bool Hurt(CapturedSave c, int damage)
        {
            c.hurt = Mathf.Min(MaxHp(c), c.hurt + Mathf.Max(1, damage));
            return Hp(c) <= 0;
        }

        public static void Heal(CapturedSave c, int hp)
        {
            c.hurt = Mathf.Max(0, c.hurt - hp);
            if (Hp(c) * 2 >= MaxHp(c)) c.tired = false;
        }

        public static void HealAll()
        {
            foreach (var c in Data.creatures) { c.hurt = 0; c.tired = false; }
        }

        static float nextRest;
        static int rest;
        /// <summary>Toutes les trois secondes, on récupère un peu (plus vite quand on attend son tour).</summary>
        public static void Tick()
        {
            if (Time.time < nextRest && nextRest - Time.time < 4f) return;
            nextRest = Time.time + 3f;
            rest++;
            foreach (var c in Data.creatures)
                if (c.hurt > 0 && (c.role != CreatureRole.Compagnon || rest % 3 == 0)) Heal(c, 1);
        }

        // ------------------------------------------------------------------ Les attaques, en mots

        public static (string name, string text) About(Move m)
        {
            switch (m)
            {
                case Move.Charge: return ("Charge", "fonce tout droit, sans réfléchir");
                case Move.Tir: return ("Tir", "lance une boule d'énergie");
                case Move.Eventail: return ("Éventail", "trois tirs d'un coup");
                case Move.Bond: return ("Bond", "saute et retombe lourdement");
                case Move.Onde: return ("Onde", "repousse tout autour");
                case Move.Ombre: return ("Pas d'ombre", "disparaît et réapparaît derrière");
                case Move.Pluie: return ("Pluie", "fait tomber le ciel");
                case Move.Appel: return ("Appel", "demande de l'aide");
                case Move.Souffle: return ("Souffle", "un grand souffle qui balaie");
                case Move.Toile: return ("Toile", "colle les pieds au sol");
                case Move.Spirale: return ("Spirale", "des tirs en tourbillon");
                case Move.Ligne: return ("Faille", "le sol éclate en ligne");
                case Move.Rayon: return ("Rayon", "un long trait de lumière");
                default: return ("Gel", "ralentit et glace");
            }
        }
    }
}
