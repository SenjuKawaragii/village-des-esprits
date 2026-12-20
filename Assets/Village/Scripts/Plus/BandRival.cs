using System.Collections;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Decor;
using Village.Life;

namespace Village.Plus
{
    /// <summary>
    /// Kaguro, le rival : un ronin à l'écharpe rouge qui veut prouver qu'il est plus fort que ta bande.
    /// Dès que tu as un coéquipier, il apparaît de temps en temps quand tu explores loin du village, en journée.
    /// Il marque le sol de cercles rouges (comme les grands monstres) : il faut s'écarter, puis le frapper.
    /// Chaque victoire le fait revenir plus fort (plus de vie, des attaques en ligne puis en cercle) quelques jours plus tard.
    /// Si tu t'éloignes, si tu tombes ou si ça dure trop, il s'en va et revient deux jours après.
    /// </summary>
    public class BandRival : MonoBehaviour, IDamageable, IStunnable
    {
        public static BandRival Current { get; private set; }
        const string Name = "Kaguro";
        static PlusState S => P.S;
        static int Level => S != null ? S.rivalWins + 1 : 1;
        static float nextTry;

        SpriteRenderer body, barBack, barFill;
        CharacterVisual visual;
        Rigidbody2D rb;
        int hp, max;
        float until, nextCast, flashUntil, side = 1f, nextSide;
        bool leaving;

        public bool Alive => hp > 0 && !leaving;
        int Damage => Mathf.Min(6, 2 + Level / 2);

        static readonly string[] Hello =
        {
            "« Alors c'est toi, celui qui reconstruit le village avec sa petite bande ? Je suis Kaguro. Montrez-moi ce que vous valez ! »",
            "« Je me suis entraîné jour et nuit. Cette fois, je ne perdrai pas ! »",
            "« Encore toi ! Ta bande a grandi… moi aussi. En garde ! »",
        };
        static readonly string[] Lost =
        {
            "« Pas mal… pour un bâtisseur. Je reviendrai plus fort. »",
            "« Encore ?! … Ta bande se bat comme une seule lame. Je trouverai comment la briser. »",
            "« Hmph. Ce n'est pas si désagréable, de perdre contre toi. … Je reviendrai quand même ! »",
            "« Un jour, je te battrai. Et ce jour-là, on boira un thé ensemble. »",
        };

        public static string Status => S == null ? "" : S.rivalWins == 0
            ? "<b>Un rival ?</b>\n<size=19>Quelqu'un observe ta bande de loin, quand tu explores…</size>"
            : $"<b>Kaguro, ton rival</b> (niveau {Level})\n<size=19>Vaincu {S.rivalWins} fois. Il revient te défier quand tu explores loin du village, en journée.</size>";

        public static void Clear()
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
        }

        /// <summary>Appelé par la bande : est-ce le moment qu'il apparaisse ?</summary>
        public static void Tick()
        {
            if (Current != null || Time.time < nextTry || P.Player == null || S == null) return;
            nextTry = Time.time + 20f;
            if (Band.Members.Count == 0 || !P.Outside || P.Busy || VillageGame.UIBlocking || RedMoon.Active) return;
            if (S.rivalDay < 0) { S.rivalDay = LifeManager.Day + 2; return; } // il commence à te suivre deux jours après ta première recrue
            if (LifeManager.Day < S.rivalDay || LifeManager.Hour < 8f || LifeManager.Hour > 19f) return;
            Vector2 p = P.Player.transform.position;
            if (VillageZone.Contains(p, 8f) || Random.value > 0.35f) return;
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + Random.Range(0f, 30f)) * Mathf.Deg2Rad;
                Vector2 at = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6f;
                if (BiomeMap.Blocked(at) || BiomeMap.Wet(at)) continue;
                Spawn(at);
                return;
            }
        }

        static void Spawn(Vector2 at)
        {
            var go = new GameObject("Kaguro, le rival");
            go.transform.position = at;
            var sr = P.Game.CreateSprite("Corps", null, at, go.transform);
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = sr;
            visual.external = true;
            visual.Apply(new CharacterAppearance
            {
                name = Name, style = CharacterAppearance.StyleCustom,
                skin = 1, hair = 1, outfit = 6, accent = 2,
                hairStyle = 3 % CharacterArt.HairStyles.Length, headwear = 0,
                outfitType = 2 % CharacterArt.Outfits.Length, accessory = 1 % CharacterArt.Accessories.Length,
            });
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(0.7f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);

            var r = go.AddComponent<BandRival>();
            r.body = sr;
            r.visual = visual;
            r.rb = rb;
            r.max = r.hp = 30 + 18 * (Level - 1);
            r.until = Time.time + 120f;
            r.nextCast = Time.time + 2.5f;
            r.barBack = P.Game.CreateSprite("Vie (fond)", BandArt.Pixel(), at + new Vector2(-0.75f, 1.9f), go.transform, 395, lit: false);
            r.barBack.color = new Color(0.1f, 0.05f, 0.1f, 0.85f);
            r.barBack.transform.localScale = new Vector3(24f, 3f, 1f);
            r.barFill = P.Game.CreateSprite("Vie", BandArt.Pixel(), at + new Vector2(-0.75f, 1.9f), go.transform, 396, lit: false);
            r.barFill.color = new Color(1f, 0.35f, 0.3f);
            Current = r;

            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { new Color(0.75f, 0.15f, 0.15f), new Color(0.2f, 0.15f, 0.2f) }, 24, 4f, 0.7f, 1f);
            AudioManager.Play(Sfx.Drum);
            P.Say($"{Name} (niveau {Level})", Hello[Mathf.Min(S.rivalWins, Hello.Length - 1)] + (S.rivalWins >= Hello.Length ? $" (Il a gagné en force : niveau {Level}.)" : ""), 6f);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Update()
        {
            var player = P.Player;
            if (player == null) { Destroy(gameObject); return; }
            Vector2 p = player.transform.position, pos = transform.position;
            body.color = Time.time < flashUntil ? new Color(1f, 0.4f, 0.4f) : Color.white;
            barFill.transform.localScale = new Vector3(24f * Mathf.Clamp01((float)hp / Mathf.Max(1, max)), 3f, 1f);
            if (leaving || VillageGame.UIBlocking || P.Busy) { visual.externalMoving = false; return; }

            var health = player.GetComponent<PlayerHealth>();
            if (health != null && health.Quarters <= 0) { Leave("« Trop faible. Reviens quand ta bande sera prête. »"); return; }
            float d = Vector2.Distance(pos, p);
            if (Time.time > until || d > 22f || !P.Outside) { Leave("« Tch… On reprendra ça une autre fois ! »"); return; }

            // Il tourne autour de toi, à quelques pas
            Vector2 to = p - pos;
            if (Time.time > nextSide) { nextSide = Time.time + Random.Range(1.5f, 3f); side = -side; }
            Vector2 move = d > 4.5f ? to.normalized : d < 2f ? -to.normalized : new Vector2(-to.y, to.x).normalized * side * 0.6f;
            if (d > 7f && Random.value < 0.01f)
            {
                // il disparaît et réapparaît près de toi
                CombatFx.Ghosts(body);
                pos = p - to.normalized * 3f;
                move = Vector2.zero;
            }
            if (Time.time < stunUntil) move = Vector2.zero;
            Vector2 next = pos + move * (3.4f + 0.15f * Level) * Time.deltaTime;
            if (BiomeMap.Blocked(next)) next = pos;
            rb.position = next;
            transform.position = next;
            visual.externalMoving = move.sqrMagnitude > 0.01f;
            visual.externalFacing = to;

            if (Time.time > nextCast && Time.time > stunUntil) Cast(p, pos);
        }

        /// <summary>Ses attaques : des cercles rouges, puis des lignes, puis des anneaux.</summary>
        void Cast(Vector2 p, Vector2 pos)
        {
            nextCast = Time.time + Mathf.Max(1.2f, 2.4f - 0.12f * Level);
            visual.PlayAttack(0.3f);
            AudioManager.Play(Sfx.Swing);
            var red = new Color(0.85f, 0.2f, 0.2f);
            int pattern = Level >= 4 ? Random.Range(0, 3) : Level >= 2 ? Random.Range(0, 2) : 0;
            switch (pattern)
            {
                case 0:
                    Danger(p, 1.3f, 0.8f, red);
                    break;
                case 1:
                    Vector2 dir = (p - pos).sqrMagnitude > 0.01f ? (p - pos).normalized : Vector2.down;
                    for (int i = -1; i <= 1; i++) Danger(p + dir * 1.6f * i, 1.1f, 0.75f + 0.15f * (i + 1), red);
                    break;
                default:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Danger(pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.2f, 1f, 0.9f, red);
                    }
                    Danger(p, 1.2f, 1.1f, red);
                    break;
            }
        }

        void Danger(Vector2 at, float radius, float delay, Color color)
        {
            var d = Realms.Danger.Circle(at, radius, delay, Damage, color);
            if (d != null) d.transform.SetParent(null, true); // on est dehors : pas dans un autre monde
            foreach (var m in Band.Mates) if (m != null && Vector2.Distance(m.transform.position, at) < radius + 0.3f) m.Hurt(2);
        }

        float stunUntil;
        public void Stun(float seconds)
        {
            if (!Alive) return;
            stunUntil = Time.time + seconds;
            nextCast = Mathf.Max(nextCast, stunUntil + 0.5f);
            StunStars.Show(transform, seconds, 1.9f);
        }

        public void TakeHit(int damage, Vector2 from)
        {
            if (!Alive) return;
            if (Time.time < stunUntil) damage *= 2;
            hp -= damage;
            flashUntil = Time.time + 0.12f;
            CombatFx.Hit(transform.position, damage, damage > 3);
            Vector2 away = ((Vector2)transform.position - from).normalized;
            Vector2 next = (Vector2)transform.position + away * 0.3f;
            if (!BiomeMap.Blocked(next)) { transform.position = next; rb.position = next; }
            if (hp <= 0) Defeat();
        }

        void Defeat()
        {
            hp = 0;
            leaving = true;
            int lv = Level;
            S.rivalWins++;
            S.rivalDay = LifeManager.Day + 4 + Random.Range(0, 3);
            int coins = 120 * lv;
            P.Inv?.AddCoins(coins);
            P.Give(ItemId.AmeYokai, 3 + lv);
            if (lv % 3 == 0) P.Give(lv >= 6 ? ItemId.LingotOr : ItemId.Cristal, 2);
            Skills.AddXp(60 * lv);
            Band.Credit(5);
            CombatFx.Stop(0.15f);
            CombatFx.Shake(0.3f);
            AudioManager.Play(Sfx.Drum);
            P.Say(Name, Lost[Mathf.Min(S.rivalWins - 1, Lost.Length - 1)] + $" (+{coins} pièces)", 7f);
            StartCoroutine(Vanish());
        }

        void Leave(string line)
        {
            leaving = true;
            S.rivalDay = LifeManager.Day + 2;
            P.Say(Name, line, 5f);
            StartCoroutine(Vanish());
        }

        IEnumerator Vanish()
        {
            barBack.enabled = barFill.enabled = false;
            visual.externalMoving = false;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            yield return new WaitForSeconds(1.2f);
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { new Color(0.4f, 0.35f, 0.4f), new Color(0.75f, 0.15f, 0.15f) }, 26, 4f, 0.8f, 1f);
            Destroy(gameObject);
        }
    }
}
