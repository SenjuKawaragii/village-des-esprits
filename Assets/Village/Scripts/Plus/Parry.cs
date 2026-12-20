using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;

namespace Village.Plus
{
    /// <summary>Ce qu'une parade peut étourdir.</summary>
    public interface IStunnable
    {
        bool Alive { get; }
        void Stun(float seconds);
    }

    /// <summary>
    /// La parade : donner un coup de sabre juste avant qu'un ennemi frappe (au corps à corps) annule son coup,
    /// et l'étourdit 2 secondes et demie (une seule pour les chefs). Un ennemi étourdi prend deux fois plus de dégâts.
    /// Pas de nouvelle touche : c'est le même bouton que l'attaque, au bon moment. Les tirs ne se parent pas.
    /// </summary>
    public static class Parry
    {
        /// <summary>Le coup doit être parti au plus tard ce temps-là avant d'être frappé.</summary>
        const float Window = 0.25f;
        static float lastSwing = -9f, next;

        /// <summary>Appelé par le sabre à chaque coup donné.</summary>
        public static void Swung() => lastSwing = Time.time;

        /// <summary>Appelé quand un coup va te toucher. Vrai = paré, tu ne prends rien.</summary>
        public static bool Try(Vector2 from)
        {
            if (Time.time - lastSwing > Window || Time.time < next || P.Player == null) return false;
            Vector2 me = P.Player.transform.position;
            IStunnable foe = null;
            Vector2 at = from;
            foreach (var d in Band.FoesNear(from, 1.8f))
                if (d is IStunnable s && Vector2.Distance(Foes.At(d), me) < 3.2f) { foe = s; at = Foes.At(d); break; }
            if (foe == null) return false;
            next = Time.time + 1.2f;
            foe.Stun(2.5f);
            Vector2 mid = Vector2.Lerp(me, at, 0.5f) + new Vector2(0f, 0.6f);
            Sparkles.Burst(mid, new[] { Color.white, new Color(1f, 0.9f, 0.5f) }, 20, 6f, 0.35f);
            Weapons.Wave(mid, 1.2f, Color.white, 0.2f);
            CombatFx.Stop(0.18f);
            CombatFx.Shake(0.12f);
            AudioManager.Play(Sfx.Drum);
            KuramaUltimate.Add(15f);
            Band.AddCharge(10f);
            if (P.S != null && P.S.parries++ < 3) P.Say("Parade !", "Tu as frappé juste avant son coup : il est étourdi, et prend deux fois plus de dégâts pendant un moment.", 5f);
            else P.Toast("Parade ! Il est étourdi.", 1.2f);
            return true;
        }
    }

    /// <summary>Les petites étoiles qui tournent au-dessus d'un ennemi étourdi.</summary>
    public class StunStars : MonoBehaviour
    {
        float until, height;
        readonly List<SpriteRenderer> stars = new List<SpriteRenderer>();

        public static void Show(Transform who, float seconds, float height)
        {
            if (who == null) return;
            var s = who.GetComponentInChildren<StunStars>(true);
            if (s == null)
            {
                var go = new GameObject("Étourdi");
                go.transform.SetParent(who, false);
                s = go.AddComponent<StunStars>();
                for (int i = 0; i < 3; i++) s.stars.Add(P.Game.CreateSprite("Étoile", Star(), who.position, go.transform, 400, lit: false));
            }
            s.until = Time.time + seconds;
            s.height = height;
            s.gameObject.SetActive(true);
        }

        void Update()
        {
            if (Time.time > until) { gameObject.SetActive(false); return; }
            for (int i = 0; i < stars.Count; i++)
            {
                float a = Time.time * 5f + i * 2.094f;
                stars[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 0.45f, height + Mathf.Sin(a) * 0.12f, 0f);
                stars[i].sortingOrder = Mathf.Sin(a) > 0f ? 399 : 401;
            }
        }

        static Sprite star;
        static Sprite Star()
        {
            if (star != null) return star;
            var c = new PixelCanvas(7, 7);
            var y = PixelCanvas.Hex("ffe066");
            c.Rect(3, 0, 1, 7, y).Rect(0, 3, 7, 1, y).Rect(2, 2, 3, 3, y).Set(3, 3, PixelCanvas.Hex("ffffff"));
            c.Outline(PixelCanvas.Hex("6a4a10"));
            return star = c.ToSprite("Étoile", new Vector2(0.5f, 0.5f));
        }
    }
}
