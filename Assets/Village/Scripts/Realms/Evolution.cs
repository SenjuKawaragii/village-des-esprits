using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Plus;
using Village.UI;

namespace Village.Realms
{
    /// <summary>
    /// Les évolutions : à un certain niveau, une créature grandit et change de forme. Nouveau nom, nouvelle allure,
    /// plus de vie, plus d'attaque, et une attaque spéciale qui dépend de sa nature.
    /// Les dessins sont tirés de ceux de la créature : couleurs poussées vers sa nature, crête, épines et aura.
    /// </summary>
    public static class Evolution
    {
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "Boulotte", "Forêtonne" }, { "Champidou", "Champiroi" }, { "Gobeflaque", "Avalétang" }, { "Noctille", "Nocturnis" }, { "Cailloupin", "Rocolièvre" }, { "Plumeau", "Plumorage" },
            { "Rongecable", "Rongefoudre" }, { "Boulon", "Grandboulon" }, { "Givrelune", "Hiverlune" }, { "Cornecristal", "Cornéternelle" }, { "Neochat", "Néofauve" }, { "Meduvolt", "Médutonnerre" },
            { "Pinceroc", "Pincemont" }, { "Ondulys", "Torrentys" }, { "Kagetsuki", "Kagetsuki Minuit" }, { "Aurorelle", "Auroreine" }, { "Umbrave", "Umbrasombre" }, { "Glaciaire", "Glacéternel" },
            { "Kabutron", "Shogutron" }, { "Solyphee", "Solyphée Zénith" }, { "Tatsunami", "Tatsunami Déluge" }, { "Bullotin", "Bullocéan" }, { "Corallin", "Corallion" }, { "Perlune", "Perlastre" },
            { "Voilombre", "Voilabysse" }, { "Lanterneau", "Lanternoir" }, { "Taupignon", "Taupignac" }, { "Lampyrion", "Lampyroi" }, { "Gemmadon", "Gemmatitan" }, { "Braselin", "Brasedrac" },
            { "Cendreluve", "Cendréreine" }, { "Scorilave", "Scorivolcan" },
        };

        public static string NameOf(CreatureInfo i) => Names.TryGetValue(i.id, out var n) ? n : "Grand " + i.name;
        public static int LevelFor(Rarity r) => r == Rarity.Commune ? 15 : r == Rarity.Rare ? 22 : r == Rarity.TresRare ? 30 : 38;
        public static bool Ready(CapturedSave c) { var i = CreatureDatabase.Get(c.id); return i != null && !c.evolved && Team.Level(c) >= LevelFor(i.rarity); }

        /// <summary>Elle est prête : elle évolue tout de suite, avec une petite scène.</summary>
        public static void Check(CapturedSave c)
        {
            if (!Ready(c)) return;
            var info = CreatureDatabase.Get(c.id);
            string before = Team.NameOf(c);
            c.evolved = true;
            c.hurt = 0;
            c.tired = false;
            AudioManager.Play(Sfx.Spirit);
            Jobs.Gain(Job.Dressage, 40);
            CreatureCollection.Instance?.Evolved(c);
            P.Say("Une évolution !", $"{before} se met à briller… et devient {NameOf(info)} !\nPlus de vie, plus d'attaque, et une nouvelle attaque : {SpecialName(Team.KindOf(c.id))}.", 8f);
        }

        // ------------------------------------------------------------------ L'attaque de la forme évoluée

        static readonly string[] Specials = { "Onde d'âme", "Brasier", "Grande marée", "Racines vives", "Chute de rochers", "Souffle de givre", "Tornade", "Orage", "Marteau d'acier", "Morsure d'ombre", "Éclat d'aurore" };
        public static string SpecialName(Kind k) => Specials[(int)k];
        public static string SpecialText(Kind k)
        {
            switch (k)
            {
                case Kind.Feu: return "tout brûle autour de l'ennemi";
                case Kind.Eau: return "une vague, qui te soigne un peu";
                case Kind.Plante: return "retient les ennemis, et te soigne un peu";
                case Kind.Pierre: return "un énorme choc, très large";
                case Kind.Glace: return "gèle les ennemis proches";
                case Kind.Vent: return "repousse et ralentit tout le monde";
                case Kind.Foudre: return "un éclair sur quatre ennemis à la fois";
                case Kind.Metal: return "un seul coup, mais terrible";
                case Kind.Ombre: return "frappe, et prend un peu de vie pour toi";
                case Kind.Lumiere: return "une explosion de lumière qui soigne";
                default: return "une grande onde autour de l'ennemi";
            }
        }

        public static void Special(RealmCreature c, Vector2 at, int damage)
        {
            var kind = Team.KindOf(c.info.id);
            Color color = Color.Lerp(Team.KindColor(kind), Color.white, 0.3f);
            float radius = kind == Kind.Pierre ? 3.2f : kind == Kind.Foudre ? 5f : kind == Kind.Metal ? 0.9f : 2.3f;
            int hit = kind == Kind.Metal ? damage * 4 : damage * 2, n = 0;
            foreach (var foe in Foes.Near(at, radius))
            {
                if (kind == Kind.Foudre && n >= 4 || kind == Kind.Metal && n >= 1) break;
                n++;
                Vector2 p = Foes.At(foe);
                var hurt = foe as IAfflicted;
                if (kind == Kind.Feu) hurt?.Burn(4);
                if (kind == Kind.Glace) hurt?.Chill(3f);
                if (kind == Kind.Vent || kind == Kind.Plante) hurt?.Chill(2f);
                if (kind == Kind.Foudre) Weapons.Wave(p, 1.1f, color, 0.35f);
                foe.TakeHit(hit, c.transform.position);
            }
            if (kind != Kind.Foudre) Weapons.Wave(at, Mathf.Max(1.6f, radius), color, 0.5f);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { color, c.info.color, Color.white }, 30, 6f, 0.8f, kind == Kind.Pierre ? 7f : 1f);
            CombatFx.Shake(kind == Kind.Pierre || kind == Kind.Metal ? 0.22f : 0.1f);
            AudioManager.Play(Sfx.Spirit);
            if (kind == Kind.Eau || kind == Kind.Plante || kind == Kind.Lumiere || kind == Kind.Ombre) P.Player?.GetComponent<PlayerHealth>()?.Heal(1);
        }

        // ------------------------------------------------------------------ Les images

        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        public static Sprite[] Frames(string id)
        {
            if (cache.TryGetValue(id, out var s) && s != null && s[0] != null) return s;
            var from = CreatureDatabase.Frames(id);
            if (from.Length == 0 || !from[0].texture.isReadable) return from;
            var made = new Sprite[from.Length];
            for (int i = 0; i < from.Length; i++) made[i] = Grow(from[i], Team.KindColor(Team.KindOf(id)), from.Length == 4);
            return cache[id] = made;
        }
        public static Sprite Portrait(string id) => Frames(id)[0];
        public static Sprite[] FramesOf(CapturedSave c) => c.evolved ? Frames(c.id) : CreatureDatabase.Frames(c.id);
        public static Sprite PortraitOf(CapturedSave c) => FramesOf(c)[0];

        const int Pad = 9;

        static Sprite Grow(Sprite from, Color kind, bool profile)
        {
            var r = from.rect;
            int w = (int)r.width, h = (int)r.height;
            var px = from.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var c = new PixelCanvas(w + Pad * 2, h + Pad * 2);
            Color.RGBToHSV(kind, out float kh, out float ks, out _);
            float big = Mathf.Max(0f, (Mathf.Max(w, h) - 24f) / 40f); // les grandes créatures ont de plus grandes épines
            int top = 0, low = h;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = px[y * w + x];
                    if (p.a < 0.5f) continue;
                    top = Mathf.Max(top, y);
                    low = Mathf.Min(low, y);
                    Color.RGBToHSV(p, out float ph, out float ps, out float pv);
                    if (pv > 0.24f && ps > 0.1f) // ni le contour, ni le blanc des yeux
                    {
                        float near = Mathf.Abs(Mathf.DeltaAngle(ph * 360f, kh * 360f)) / 360f;
                        float shift = near < 0.17f ? 0.55f : 0.14f;
                        ph = Mathf.Repeat(Mathf.LerpAngle(ph * 360f, kh * 360f, shift) / 360f, 1f);
                        p = Color.HSVToRGB(ph, Mathf.Clamp01(Mathf.Max(ps, ks * 0.45f) * 1.3f), Mathf.Clamp01(pv > 0.6f ? pv * 1.04f : pv * 0.8f));
                        p.a = 1f;
                    }
                    c.Set(x + Pad, y + Pad, p);
                }

            // Les épines de lumière : trois à six, le long du dos, les plus grandes au milieu
            Color hot = Color.HSVToRGB(kh, Mathf.Clamp(ks, 0.5f, 0.85f), 1f);
            Color32 dark = Color.HSVToRGB(Mathf.Repeat(kh - 0.04f, 1f), Mathf.Clamp(ks + 0.2f, 0.6f, 0.95f), 0.72f), mid = hot, tip = Color.Lerp(hot, Color.white, 0.7f);
            var ink = PixelCanvas.Hex("1a1020");
            int Top(int x) { if (x >= 0 && x < w) for (int k = h - 1; k >= 0; k--) if (px[k * w + x].a > 0.5f) return k; return -99; }
            var at = new List<Vector2Int>();
            int step = Mathf.RoundToInt(5f + big * 4f);
            for (int x = step; x < w - 3; x++)
            {
                int y = Top(x);
                if (y < low + (top - low) * 0.42f || (at.Count > 0 && x - at[at.Count - 1].x < step)) continue; // ni sur la queue, ni sur les pattes
                bool solid = Mathf.Abs(Top(x - 1) - y) <= 1 && Mathf.Abs(Top(x + 1) - y) <= 1; // ni sur une oreille ou une antenne
                for (int k = 1; k < 5 && solid; k++) solid = y - k >= 0 && px[(y - k) * w + x].a > 0.5f;
                if (solid) at.Add(new Vector2Int(x, y));
            }
            var spikes = new HashSet<Vector2Int>();
            for (int n = 0; n < at.Count; n++)
            {
                float tall = (4f + big * 3.5f) * (0.75f + 0.6f * Mathf.Sin((n + 0.5f) / at.Count * Mathf.PI)), wide = 1.5f + big * 1.1f;
                for (int i = -1; i <= tall; i++)
                {
                    float half = wide * (1f - Mathf.Max(0, i) / (tall + 0.5f)), cx = at[n].x + Pad - (profile ? i * i * 0.28f / wide : 0f);
                    for (int x = Mathf.CeilToInt(cx - half); x <= Mathf.FloorToInt(cx + half) || x == Mathf.CeilToInt(cx - half); x++)
                    {
                        int y = at[n].y + Pad + i;
                        c.Set(x, y, i > tall * 0.72f ? tip : x > cx + half * 0.3f || i < 0 ? dark : mid);
                        spikes.Add(new Vector2Int(x, y));
                    }
                }
            }
            foreach (var p in spikes)
                for (int i = 0; i < 4; i++)
                {
                    int x = p.x + (i == 0 ? -1 : i == 1 ? 1 : 0), y = p.y + (i == 2 ? -1 : i == 3 ? 1 : 0);
                    if (c.IsEmpty(x, y)) c.Set(x, y, ink);
                }
            // L'aura : un liseré de lumière tout autour
            var glow = new List<Vector2Int>();
            Color32 halo = new Color(mid.r / 255f, mid.g / 255f, mid.b / 255f, 0.55f);
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (c.IsEmpty(x, y) && (!c.IsEmpty(x - 1, y) || !c.IsEmpty(x + 1, y) || !c.IsEmpty(x, y - 1) || !c.IsEmpty(x, y + 1))) glow.Add(new Vector2Int(x, y));
            foreach (var g in glow) c.Set(g.x, g.y, halo);
            return c.ToSprite(from.name + "_evolue", new Vector2((from.pivot.x + Pad) / c.W, (from.pivot.y + Pad) / c.H));
        }
    }
}
