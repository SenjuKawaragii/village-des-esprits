using System.Collections.Generic;
using UnityEngine;
using Village.Decor;
using Village.Life;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les buts du moment : tout ce qu'on peut faire tout de suite, en plus de l'histoire.
    /// - Le cadre « En ce moment », sous le suivi de l'histoire (en haut à droite), en montre les deux premiers.
    /// - S'il n'y a nulle part où aller pour l'histoire, la flèche (bleue) mène au premier but qui a un lieu.
    /// - Le journal (J, page Quêtes) les montre tous.
    /// Rangés du plus pressé au moins pressé.
    /// </summary>
    public static class Goals
    {
        public struct Goal
        {
            public Sprite icon;
            public string text;
            public Vector2? where;
        }

        static float cachedAt = -1f;
        static readonly List<Goal> cached = new List<Goal>();

        /// <summary>Les buts du moment (recalculés au plus deux fois par seconde).</summary>
        public static List<Goal> Now
        {
            get
            {
                if (Time.unscaledTime - cachedAt < 0.5f) return cached;
                cachedAt = Time.unscaledTime;
                cached.Clear();
                if (!P.Started || P.S == null) return cached;
                try { Gather(cached); }
                catch (System.Exception e) { Debug.LogWarning("[Buts] " + e.Message); } // un but cassé ne doit jamais bloquer le jeu
                return cached;
            }
        }

        /// <summary>Le premier but qui a un lieu (pour la flèche bleue), ou null.</summary>
        public static Vector2? FirstPlace
        {
            get
            {
                foreach (var g in Now) if (g.where.HasValue) return g.where;
                return null;
            }
        }

        static void Add(List<Goal> list, Sprite icon, string text, Vector2? where = null) => list.Add(new Goal { icon = icon, text = text, where = where });

        static void Gather(List<Goal> list)
        {
            var S = P.S;
            Vector2 me = P.Player != null ? (Vector2)P.Player.transform.position : Vector2.zero;
            bool outside = P.Outside;

            // 1. Ce qui se passe maintenant (avec un temps limité)
            string ev = GreatEvents.Now;
            if (ev != null) Add(list, UIArt.Icon("lune"), ev, outside ? GreatEvents.Target : null);

            // 2. La fête du jour
            if (BiomeFestivals.Where(out var fest, out _) && !BiomeFestivals.WonToday)
                Add(list, UIArt.Icon("soleil"), $"{BiomeFestivals.TodayName} : gagne le jeu de la fête{(outside ? " (" + Way(me, fest) + ")" : "")}", outside ? (Vector2?)fest : null);

            // 3. Des points à dépenser
            if (Skills.Points > 0) Add(list, JournalArt.SkillIcon(Skill.Esprit), $"{Skills.Points} point(s) de compétence à dépenser : journal (J), page Compétences.");

            // 4. Une quête finie : il reste à retourner voir la personne
            foreach (var (q, g) in SideQuests.Active())
                if (SideQuests.Progress(q) >= SideQuests.Target(q))
                {
                    Add(list, SideQuests.Portrait(g), $"« {q.title} » est fait : retourne voir {g.name}.");
                    break;
                }

            // 5. La chronique et la chasse au trésor
            string chron = GreatEvents.ChronicleNow;
            if (chron != null) Add(list, MapArt.Icon("rumeur"), chron);
            string clue = GreatEvents.Clue;
            if (clue != null) Add(list, ItemArt.Relic(19), "Chasse au trésor : " + clue.Replace("\n", " "));

            // 6. Les demandes des seigneurs (cités déjà découvertes)
            if (S.cityDay != LifeManager.Day || S.cityDone == 0)
                for (int i = 0; i < Cities.Centers.Length; i++)
                    if (Cities.Found(i) && !(i == 0 && War.GatesShut) && (S.cityDay != LifeManager.Day || (S.cityDone & (1 << i)) == 0))
                    {
                        Add(list, MapArt.Icon("lieu"), $"{Cities.Names[i]} : le seigneur a une demande pour aujourd'hui.");
                        break;
                    }

            // 7. Des quêtes de gens en cours
            int active = 0;
            SideQuest first = null;
            foreach (var (q, g) in SideQuests.Active()) { active++; if (first == null && SideQuests.Progress(q) < SideQuests.Target(q)) first = q; }
            if (first != null) Add(list, MapArt.Icon("quete"), $"{first.title} : {SideQuests.Goal(first)} ({SideQuests.Progress(first)}/{SideQuests.Target(first)})" + (active > 1 ? $"  · et {active - 1} autre(s)" : ""));

            // 8. Ce qu'il reste à découvrir
            if (War.Stage >= 1)
            {
                int found = 0, near = -1;
                float best = float.MaxValue;
                for (int i = 0; i < Cities.Centers.Length; i++)
                {
                    if (Cities.Found(i)) { found++; continue; }
                    float d = Vector2.Distance(me, Cities.Centers[i]);
                    if (d < best) { best = d; near = i; }
                }
                if (near >= 0) Add(list, MapArt.Icon("direction"), $"Grandes cités découvertes : {found}/{Cities.Centers.Length}. On en parle d'une {Way(me, Cities.Centers[near])}.");
            }
            int hamlets = 0;
            for (int i = 0; i < Hamlets.Centers.Length; i++) if (Hamlets.Found(i)) hamlets++;
            if (hamlets < Hamlets.Centers.Length) Add(list, MapArt.Icon("lieu"), $"Villages découverts : {hamlets}/{Hamlets.Centers.Length}. Suis les routes, au-delà du village.");
            if (Zones.BiomeDoneCount < 8) Add(list, ItemDatabase.Icon(ItemId.TropheePince), $"Donjons des biomes : {Zones.BiomeDoneCount}/8. Une entrée dans chaque biome.");
            if (S.festSeen.Count < BiomeFestivals.Grounds.Length) Add(list, UIArt.Icon("soleil"), $"Fêtes gagnées : {S.festSeen.Count}/{BiomeFestivals.Grounds.Length} (une fête un jour sur deux, dans un biome différent).");
        }

        // ------------------------------------------------------------------ Dire où c'est

        /// <summary>« à 120 pas, au sud-est »</summary>
        public static string Way(Vector2 from, Vector2 to)
        {
            var d = to - from;
            int steps = Mathf.RoundToInt(d.magnitude);
            if (steps < 6) return "tout près";
            return $"à {steps} pas, {Compass(d)}";
        }

        public static string Compass(Vector2 d)
        {
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            string[] names = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };
            return names[Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 45f) % 8];
        }
    }
}
