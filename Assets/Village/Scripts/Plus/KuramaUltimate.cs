using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Spirits;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// L'attaque ultime avec Kurama : tes coups, les ennemis vaincus et les parades remplissent une jauge.
    /// Pleine, la touche Espace (ou le bouton rond « Kurama » sur téléphone) libère l'esprit du renard :
    /// un immense renard de lumière apparaît derrière toi, et trois vagues frappent tous les ennemis autour (9 cases).
    /// Son élément suit la forme de Kurama (braise = feu, givre = glace), sinon celui de ton sabre. Plus Kurama a de queues, plus c'est fort.
    /// Pendant ce temps, tu es protégé.
    /// </summary>
    public static class KuramaUltimate
    {
        /// <summary>La jauge (0 à 100). Elle ne se garde pas d'une partie à l'autre.</summary>
        public static float Gauge;
        static bool told, busy;

        public static bool Ready => Gauge >= 100f && Kurama;
        static bool Kurama => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended;

        public static void Reset() { Gauge = 0f; told = false; busy = false; }

        public static void Add(float amount)
        {
            if (!Kurama || busy) return;
            Gauge = Mathf.Min(100f, Gauge + amount);
            if (Gauge >= 100f && !told)
            {
                told = true;
                AudioManager.Play(Sfx.Spirit);
                bool first = P.S != null && !P.S.ultimateTold;
                if (P.S != null) P.S.ultimateTold = true;
                if (first) P.Say("Kurama", "Kurama brille de toutes ses queues : son attaque ultime est prête ! Appuie sur Espace (ou le bouton « Kurama » sur téléphone).", 7f);
                else P.Toast("L'attaque ultime de Kurama est prête ! (Espace)", 2.5f);
            }
        }

        static Element Kind()
        {
            if (KitsuPowers.Is(1)) return Element.Feu;
            if (KitsuPowers.Is(6)) return Element.Glace;
            return Elements.Held(Blades.Held(P.Player));
        }

        static readonly string[] Titles = { "Le renard céleste", "Mille flammes du renard", "La grande marée du renard", "Le tonnerre aux neuf queues", "L'hiver du renard" };

        public static void Use()
        {
            var p = P.Player;
            if (p == null || VillageGame.UIBlocking || P.Busy || busy) return;
            if (!Kurama) { P.Toast("Il faut d'abord te lier d'amitié avec Kurama.", 2f); return; }
            if (Gauge < 100f) { P.Toast($"La jauge de Kurama n'est pas pleine ({Mathf.FloorToInt(Gauge)} %). Frappe, pare, et gagne des combats.", 2.5f); return; }
            if (Interiors.InteriorManager.Inside) { P.Toast("Pas à l'intérieur ! Kurama est bien trop grand.", 2f); return; }
            Gauge = 0f;
            told = false;
            PlusManager.Instance?.StartCoroutine(Unleash(p));
        }

        static IEnumerator Unleash(Village.Player.PlayerInteractor p)
        {
            busy = true;
            var e = Kind();
            Color color = e == Element.Aucun ? new Color(1f, 0.85f, 0.45f) : Elements.Colors[(int)e];
            Vector2 center = p.transform.position;
            p.GetComponent<PlayerHealth>()?.Protect(3f);
            p.GetComponent<Character.CharacterVisual>()?.PlayAttack(0.5f);
            P.Toast($"Kurama : {Titles[(int)e]} !", 2.5f);
            AudioManager.Play(Sfx.Drum);
            CombatFx.Stop(0.35f);
            CombatFx.Shake(0.35f);

            // L'esprit du renard, immense et transparent, derrière toi
            int tails = KitsuPowers.Tails;
            var fox = P.Game.CreateSprite("Esprit de Kurama", KuramaArt.Frame(KitsuPowers.Look, tails, KuramaArt.Idle), center + new Vector2(0f, 0.6f), null, 330, lit: false);
            fox.transform.localScale = Vector3.one * 5f;
            for (float t = 0f; t < 0.45f && fox != null; t += Time.deltaTime)
            {
                fox.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0f, 0.65f, t / 0.45f));
                fox.transform.position = center + new Vector2(0f, Mathf.Lerp(0.2f, 1.2f, t / 0.45f));
                yield return null;
            }

            int damage = 3 + Skills.Damage + tails / 2;
            for (int wave = 0; wave < 3; wave++)
            {
                if (P.Player != null) center = P.Player.transform.position;
                float radius = 4f + 2.5f * wave;
                Weapons.Wave(center, radius, color, 0.45f);
                Sparkles.Burst(center + new Vector2(0f, 1f), new[] { color, Color.white }, 40, 9f, 0.8f, 1f);
                CombatFx.Shake(0.2f);
                AudioManager.Play(wave == 2 ? Sfx.Drum : Sfx.Hit);
                Yokai.Heavy = true;
                foreach (var foe in Band.FoesNear(center, Mathf.Min(9f, radius + 1f)))
                {
                    int dmg = damage;
                    var theirs = Elements.Of(foe);
                    if (e != Element.Aucun && Elements.Beats(e, theirs)) dmg += Mathf.Max(1, dmg / 2);
                    else if (e != Element.Aucun && e == theirs) dmg = Mathf.Max(1, dmg / 2);
                    foe.TakeHit(dmg, center);
                    if (foe is IAfflicted a) { if (e == Element.Feu) a.Burn(3); else if (e == Element.Glace) a.Chill(3f); }
                }
                Yokai.Heavy = false;
                if (fox != null) fox.sprite = KuramaArt.Frame(KitsuPowers.Look, tails, KuramaArt.Run + wave % 4);
                yield return new WaitForSeconds(0.3f);
            }
            for (float t = 0f; t < 0.6f && fox != null; t += Time.deltaTime)
            {
                fox.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.65f, 0f, t / 0.6f));
                yield return null;
            }
            if (fox != null) Object.Destroy(fox.gameObject);
            busy = false;
        }
    }

    /// <summary>Le bouton rond de l'attaque ultime : la jauge s'y remplit ; il brille quand elle est pleine. (Espace au clavier.)</summary>
    public class UltimateButton : MonoBehaviour
    {
        GameObject root;
        RectTransform box;
        Image fill, ring;
        Text key;
        bool finger;

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("Attaque ultime", 6);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            var b = UIFactory.MakeButton(canvas.transform, null, KuramaUltimate.Use, 20, "Kurama");
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None; // la barre d'espace ne doit pas cliquer dessus
            b.navigation = nav;
            var img = b.GetComponent<Image>();
            img.sprite = UIArt.Round();
            img.type = Image.Type.Simple;
            img.color = new Color(0.25f, 0.15f, 0.3f, 0.92f);
            box = b.GetComponent<RectTransform>();
            fill = UIFactory.Panel(b.transform, "Jauge", new Color(1f, 0.6f, 0.25f, 0.85f));
            fill.sprite = UIArt.Round();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.raycastTarget = false;
            fill.rectTransform.Stretch(6f);
            ring = UIFactory.Panel(b.transform, "Lueur", new Color(1f, 0.9f, 0.5f, 0f));
            ring.sprite = UIArt.Round();
            ring.raycastTarget = false;
            ring.rectTransform.Stretch(-8f);
            var label = UIFactory.Label(b.transform, "Kurama", 20);
            label.raycastTarget = false;
            label.rectTransform.Stretch();
            key = UIFactory.Label(b.transform, "Espace", 14, TextAnchor.LowerRight);
            key.color = UIFactory.Gold;
            key.raycastTarget = false;
            key.rectTransform.Stretch(2f);
            Place(false);
        }

        void Place(bool touch)
        {
            finger = touch;
            box.Place(new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), touch ? new Vector2(-760f, 250f) : new Vector2(-340f, 116f), Vector2.one * (touch ? 130f : 80f));
            key.enabled = !touch;
        }

        void Update()
        {
            bool show = P.Started && P.Player != null && !VillageGame.UIBlocking && !P.Busy && SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended
                && !Interiors.InteriorManager.Inside && (BuildMode.Instance == null || !BuildMode.Instance.HasSelection);
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;
            bool touch = HUD.Instance != null && HUD.Instance.Touch;
            if (touch != finger) Place(touch);
            fill.fillAmount = KuramaUltimate.Gauge / 100f;
            ring.color = new Color(1f, 0.9f, 0.5f, KuramaUltimate.Ready ? 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 0f);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && KuramaUltimate.Ready) KuramaUltimate.Use(); // (sinon Espace sert ailleurs : pêche…)
        }
    }
}
