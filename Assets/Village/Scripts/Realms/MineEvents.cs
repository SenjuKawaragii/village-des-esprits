using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;
using Village.UI;

namespace Village.Realms
{
    /// <summary>
    /// Ce qui arrive dans la mine, et jamais tous les jours au même endroit :
    /// une salle au trésor murée, un nid de monstres, un éboulement, et le wagonnet à conduire.
    /// </summary>
    public class MineEvents : MonoBehaviour
    {
        enum Sort { Tresor, Nid, Eboulement, Wagon }
        public static MineEvents Instance { get; private set; }

        int floor, digs, fallAt;
        Vector2 origin;
        Vector2? vault, nest;
        bool falling, awake, beaten;
        readonly List<RealmCreature> foes = new List<RealmCreature>();
        RealmArea area;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        // Un bit par étage et par sorte, remis à zéro chaque matin
        static int Bit(int floor, Sort s) => 1 << (floor * 4 + (int)s);
        static bool Done(int floor, Sort s)
        {
            if (P.S.mineEventDay != LifeManager.Day) { P.S.mineEventDay = LifeManager.Day; P.S.mineEvents = 0; }
            return (P.S.mineEvents & Bit(floor, s)) != 0;
        }
        static void Mark(int floor, Sort s) { Done(floor, s); P.S.mineEvents |= Bit(floor, s); }

        /// <summary>Choisit ce qui se passera à cet étage aujourd'hui, avant de creuser les grottes.</summary>
        public void Prepare(int floor, RealmArea area, Vector2 start, Vector2 shaft, bool last)
        {
            this.floor = floor;
            this.area = area;
            origin = area.origin;
            var rnd = new System.Random(P.Hash("surprise" + LifeManager.Day + "_" + floor));
            fallAt = rnd.Next(26, 70);
            bool wantVault = rnd.NextDouble() < (floor == 0 ? 0.6 : 0.5), wantNest = floor > 0 && !last && rnd.NextDouble() < 0.6;
            Vector2? Free(Vector2? other)
            {
                for (int i = 0; i < 60; i++)
                {
                    var at = new Vector2(rnd.Next(6, MineArt.W - 6) + 0.5f, rnd.Next(8, MineArt.Top - 4) + 0.5f);
                    if (Vector2.Distance(at, start) < 8f || Vector2.Distance(at, shaft) < 7f || (other.HasValue && Vector2.Distance(at, other.Value) < 9f)) continue;
                    if (last && Mathf.Abs(at.y - 17f) < 8f) continue; // la grande salle du dernier étage
                    return at;
                }
                return null;
            }
            if (wantVault && !Done(floor, Sort.Tresor)) vault = Free(null);
            if (wantNest && !Done(floor, Sort.Nid)) nest = Free(vault);
        }

        static float Far(Vector2 cell, Vector2? at, float rx, float ry)
        {
            if (!at.HasValue) return 99f;
            Vector2 d = cell - at.Value;
            return d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry);
        }
        /// <summary>Ces cases sont vides : l'intérieur de la salle au trésor, et le nid.</summary>
        public bool Clear(int x, int y) { var c = new Vector2(x + 0.5f, y + 0.5f); return Far(c, vault, 2.1f, 1.7f) < 1f || Far(c, nest, 4f, 3f) < 1f; }
        /// <summary>Ces cases sont pleines : les murs de la salle au trésor.</summary>
        public bool Fill(int x, int y) { var c = new Vector2(x + 0.5f, y + 0.5f); float d = Far(c, vault, 2.1f, 1.7f); return d >= 1f && d < 3.4f; }

        /// <summary>Une fois l'étage creusé : le coffre, la lueur du nid, le wagonnet.</summary>
        public void Dress(SpriteRenderer cart)
        {
            if (vault.HasValue)
            {
                Vector2 at = origin + vault.Value;
                area.AddChest(at, p =>
                {
                    Mark(floor, Sort.Tresor);
                    int coins = 40 + 30 * floor;
                    P.Inv.AddCoins(coins);
                    P.Give(ItemId.LingotOr, 1 + floor / 2);
                    if (floor >= 3) P.Give(ItemId.Diamant, 1);
                    AudioManager.Play(Sfx.Pickup);
                    P.Say("La salle au trésor", $"Quelqu'un a muré cette pièce, et a oublié où. +{coins} pièces, +{1 + floor / 2} lingot(s) d'or{(floor >= 3 ? ", +1 diamant" : "")}, {Upgrades.Drop()} !", 6f);
                });
                area.Glow(at + new Vector2(0f, 0.6f), new Color(1f, 0.85f, 0.4f), 2.6f);
            }
            if (nest.HasValue) area.Glow(origin + nest.Value, new Color(0.85f, 0.35f, 0.9f), 4f);
            if (cart != null)
                P.Prop(cart.gameObject, _ => Done(floor, Sort.Wagon) ? null : "Conduire le wagonnet", p =>
                {
                    if (Done(floor, Sort.Wagon)) return false;
                    MineCart.Play(floor, (gold, ore) => Cargo(gold, ore));
                    return true;
                }, 1.1f);
            if (vault.HasValue) StartCoroutine(Hint());
        }

        IEnumerator Hint()
        {
            yield return new WaitForSeconds(9f);
            if (vault.HasValue && !Done(floor, Sort.Tresor)) P.Toast("Toc, toc… Quelque part à cet étage, un mur sonne creux.", 4f);
        }

        void Cargo(int gold, int ore)
        {
            Mark(floor, Sort.Wagon);
            int coins = gold * (3 + floor);
            P.Inv.AddCoins(coins);
            var item = floor == 0 ? ItemId.Charbon : floor == 1 ? ItemId.Minerai : floor < 4 ? ItemId.MineraiOr : ItemId.Diamant;
            int n = floor == 4 ? ore / 4 : ore / 2;
            if (n > 0) P.Give(item, n);
            Jobs.Gain(Job.Mine, 10 + ore + gold, 0);
            AudioManager.Play(Sfx.Coin);
            P.Say("Terminus !", $"Le wagonnet s'arrête tout seul. +{coins} pièces{(n > 0 ? $", +{n} {ItemDatabase.Name(item)}" : "")}.\nIl sera de nouveau prêt demain.", 5f);
        }

        // ------------------------------------------------------------------ Le nid

        void Update()
        {
            if (!nest.HasValue || beaten || P.Player == null || VillageGame.UIBlocking) return;
            Vector2 at = origin + nest.Value;
            if (!awake)
            {
                if (Vector2.Distance(P.Player.transform.position, at) > 4.2f) return;
                awake = true;
                P.Toast("Un nid ! Ils se réveillent tous en même temps !", 3.5f);
                AudioManager.Play(Sfx.Drum);
                CombatFx.Shake(0.2f);
                string[] who = { "Taupignon", "Lampyrion", "Kogumo" };
                for (int i = 0; i < 3 + floor; i++)
                {
                    float a = i * 2.4f;
                    var info = CreatureDatabase.Get(floor >= 3 && i == 0 ? "Gemmadon" : who[i % 3]);
                    var c = RealmCreature.Spawn(info, CreatureMode.Hostile, at + new Vector2(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 1.5f), area.root, 1.3f + 0.45f * floor, 1f + 0.2f * floor);
                    c.sight = 14f;
                    foes.Add(c);
                }
                return;
            }
            foreach (var c in foes) if (c != null && c.IsEnemy) return;
            beaten = true;
            Mark(floor, Sort.Nid);
            area.AddChest(at, p =>
            {
                int coins = 50 + 25 * floor;
                P.Inv.AddCoins(coins);
                P.Give(ItemId.AmeYokai, 2);
                P.Give(ItemId.Cristal, 2);
                AudioManager.Play(Sfx.Pickup);
                P.Say("Le trésor du nid", $"+{coins} pièces, +2 âmes de yokai, +2 cristaux d'esprit, {Upgrades.Drop()} !", 6f);
            });
            Sparkles.Burst(at + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 24, 5f, 0.9f);
            P.Toast("Le nid est vide. Ils gardaient un coffre !", 3.5f);
            Jobs.Gain(Job.Combat, 15, 0);
        }

        // ------------------------------------------------------------------ L'éboulement

        /// <summary>Un bloc vient d'être cassé.</summary>
        public void Dug()
        {
            if (++digs < fallAt || falling || Done(floor, Sort.Eboulement)) return;
            falling = true;
            Mark(floor, Sort.Eboulement);
            StartCoroutine(Collapse());
        }

        IEnumerator Collapse()
        {
            P.Toast("Le plafond craque… Attention, un éboulement !", 3f);
            AudioManager.Play(Sfx.Drum);
            CombatFx.Shake(0.5f);
            yield return new WaitForSeconds(1f);
            var dust = new Color(0.72f, 0.64f, 0.58f);
            for (int i = 0; i < 14; i++)
            {
                if (P.Player == null) yield break;
                Vector2 me = P.Player.transform.position;
                Danger.Circle(i % 3 == 0 ? me : me + Random.insideUnitCircle * 4.5f, 1f, 0.85f, 1 + floor / 2, dust, true);
                if (i % 4 == 0) CombatFx.Shake(0.15f);
                yield return new WaitForSeconds(0.24f);
            }
            yield return new WaitForSeconds(1f);
            // Le plafond a laissé tomber de bonnes choses
            if (P.Player == null || RealmManager.Instance == null) yield break;
            int kind = floor == 0 ? 1 : floor == 1 ? 2 : floor == 2 ? 3 : 4;
            for (int i = 0; i < 3; i++)
            {
                if (!RealmManager.Instance.Spot(P.Player.transform.position, 1.6f, out var at)) continue;
                var sr = P.Game.CreateSprite("Éboulis", MineArt.Block(kind, floor, 15, i), at, area.root);
                sr.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                var item = kind == 1 ? ItemId.Charbon : kind == 2 ? ItemId.Minerai : kind == 3 ? ItemId.MineraiOr : ItemId.Diamant;
                int n = kind == 4 ? 1 : 2 + floor;
                bool taken = false;
                P.Prop(sr.gameObject, _ => "Ramasser l'éboulis", p =>
                {
                    if (taken) return false;
                    taken = true;
                    P.Give(item, n);
                    Jobs.Gain(Job.Mine, 4, n);
                    AudioManager.Play(Sfx.Pickup);
                    P.Toast($"+{n} {ItemDatabase.Name(item)}", 2f);
                    Destroy(sr.gameObject);
                    return true;
                }, 0.9f);
                Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { MineBlock.Colors[kind], Color.white }, 12, 3f, 0.6f);
            }
            P.Toast("Tu t'en sors ! Et le plafond t'a laissé quelques cadeaux.", 4f);
        }
    }

    /// <summary>Le wagonnet : trois rails, des rochers à éviter, de l'or et du minerai à attraper. Haut et bas, ou un doigt.</summary>
    public class MineCart : MonoBehaviour
    {
        static MineCart instance;
        GameObject ui;
        RectTransform area;
        Text info;
        bool running, quit;

        class Thing { public Image img; public int lane, kind; public float x; public bool gone; } // 0 rocher, 1 or, 2 minerai

        public static void Play(int floor, System.Action<int, int> done)
        {
            if (instance == null) instance = new GameObject("Wagonnet").AddComponent<MineCart>();
            if (!instance.running) instance.StartCoroutine(instance.Run(floor, done));
        }

        void Awake()
        {
            var canvas = UIFactory.CreateCanvas("Wagonnet", 58);
            canvas.transform.SetParent(transform, false);
            ui = canvas.gameObject;
            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            var mid = new Vector2(0.5f, 0.5f);
            panel.rectTransform.Place(mid, mid, Vector2.zero, new Vector2(1240f, 760f));
            var title = UIFactory.Label(panel.transform, "Le wagonnet fou", 40);
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(1000f, 60f));
            info = UIFactory.Label(panel.transform, "", 27);
            info.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1180f, 70f));
            var close = UIFactory.MakeButton(panel.transform, "X", () => quit = true, 32);
            close.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(64f, 64f));
            var a = UIFactory.Panel(panel.transform, "Galerie", new Color(0.13f, 0.1f, 0.13f, 1f));
            area = a.rectTransform;
            area.Place(mid, mid, new Vector2(0f, 8f), new Vector2(1160f, 560f));
            area.gameObject.AddComponent<RectMask2D>();
            ui.SetActive(false);
        }

        void OnDestroy() => VillageGame.SetBlocking(this, false);

        Image Box(Color c, Vector2 pos, Vector2 size)
        {
            var i = UIFactory.Panel(area, "Décor", c);
            i.raycastTarget = false;
            i.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return i;
        }

        Image Pic(Sprite s, Vector2 pos, float size)
        {
            var i = UIFactory.Icon(area, "Image", s);
            i.raycastTarget = false;
            i.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            return i;
        }

        static float LaneY(float lane) => (1f - lane) * 170f - 20f;

        IEnumerator Run(int floor, System.Action<int, int> done)
        {
            running = true;
            quit = false;
            foreach (Transform c in area) Destroy(c.gameObject);
            ui.SetActive(true);
            VillageGame.SetBlocking(this, true);

            var ties = new List<Image>();
            for (int l = 0; l < 3; l++)
            {
                for (int i = 0; i < 11; i++) ties.Add(Box(new Color(0.36f, 0.24f, 0.16f), new Vector2(-600f + i * 120f, LaneY(l) - 44f), new Vector2(26f, 30f)));
                Box(new Color(0.5f, 0.5f, 0.6f), new Vector2(0f, LaneY(l) - 36f), new Vector2(1200f, 6f));
                Box(new Color(0.42f, 0.42f, 0.52f), new Vector2(0f, LaneY(l) - 52f), new Vector2(1200f, 6f));
            }
            var cart = Pic(MineArt.Cart(1), new Vector2(-430f, LaneY(1)), 120f);
            Sprite rock = MineArt.Block(0, floor, 15, 1), coin = ItemDatabase.Icon(ItemId.LingotOr);
            var oreItem = floor == 0 ? ItemId.Charbon : floor == 1 ? ItemId.Minerai : floor < 4 ? ItemId.MineraiOr : ItemId.Diamant;
            Sprite ore = ItemDatabase.Icon(oreItem);
            var things = new List<Thing>();
            var move = InputSystem.actions?.FindAction("Player/Move");
            int lane = 1, gold = 0, got = 0, lives = 3;
            float shown = 1f, nextRow = 0.6f, hurt = 0f, speed = 430f + floor * 40f;
            bool held = true;
            const float Length = 24f;
            yield return null;

            for (float t = 0f; t < Length && lives > 0 && !quit; t += Time.unscaledDeltaTime)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                var kb = Keyboard.current;
                var pad = Gamepad.current;
                if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); quit = true; }

                // Changer de rail
                int want = 0;
                float my = move != null ? move.ReadValue<Vector2>().y : 0f;
                if (Mathf.Abs(my) < 0.4f) held = false;
                else if (!held) { held = true; want = my > 0f ? -1 : 1; }
                var ptr = Pointer.current;
                if (ptr != null && ptr.press.wasPressedThisFrame && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, ptr.position.ReadValue(), null, out var at) && area.rect.Contains(at))
                    want = at.y > cart.rectTransform.anchoredPosition.y ? -1 : 1;
                if (want != 0) { int to = Mathf.Clamp(lane + want, 0, 2); if (to != lane) { lane = to; AudioManager.Play(Sfx.Click); } }
                shown = Mathf.MoveTowards(shown, lane, dt * 9f);
                cart.rectTransform.anchoredPosition = new Vector2(-430f, LaneY(shown) + Mathf.Abs(Mathf.Sin(t * 22f)) * 4f);
                cart.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (shown - lane) * 12f);
                cart.color = hurt > 0f && Mathf.FloorToInt(t * 16f) % 2 == 0 ? new Color(1f, 0.4f, 0.4f) : Color.white;
                hurt -= dt;

                float run = speed * (1f + t / Length * 0.75f);
                foreach (var tie in ties) { var p = tie.rectTransform.anchoredPosition; p.x -= run * dt; if (p.x < -640f) p.x += 11f * 120f; tie.rectTransform.anchoredPosition = p; }

                // Une rangée : toujours au moins un rail libre
                nextRow -= dt;
                if (nextRow <= 0f && t < Length - 2.5f)
                {
                    nextRow = Mathf.Lerp(1f, 0.6f, t / Length) * 430f / speed;
                    int open = Random.Range(0, 3);
                    for (int l = 0; l < 3; l++)
                    {
                        int kind = l == open ? (Random.value < 0.75f ? Random.Range(1, 3) : -1) : Random.value < 0.6f ? 0 : Random.value < 0.35f ? 1 : -1;
                        if (kind < 0) continue;
                        things.Add(new Thing { lane = l, kind = kind, x = 660f, img = Pic(kind == 0 ? rock : kind == 1 ? coin : ore, new Vector2(660f, LaneY(l)), kind == 0 ? 104f : 78f) });
                    }
                }
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    var th = things[i];
                    th.x -= run * dt;
                    th.img.rectTransform.anchoredPosition = new Vector2(th.x, LaneY(th.lane) + (th.kind == 0 ? 0f : Mathf.Sin(t * 6f + th.x * 0.01f) * 6f));
                    if (!th.gone && Mathf.Abs(th.x + 430f) < 62f && Mathf.Abs(shown - th.lane) < 0.45f)
                    {
                        if (th.kind == 0)
                        {
                            if (hurt <= 0f) { lives--; hurt = 1.1f; AudioManager.Play(Sfx.Hurt); }
                            th.gone = true;
                        }
                        else
                        {
                            if (th.kind == 1) gold++; else got++;
                            AudioManager.Play(Sfx.Coin);
                            th.gone = true;
                            th.img.enabled = false;
                        }
                    }
                    if (th.x < -680f) { Destroy(th.img.gameObject); things.RemoveAt(i); }
                }
                info.text = $"Or : {gold}     {ItemDatabase.Name(oreItem)} : {got}     Wagonnet : {new string('♥', Mathf.Max(0, lives))}     Encore {Mathf.CeilToInt(Length - t)} s\n<size=21>Haut et bas pour changer de rail (ou touche au-dessus, en dessous du wagonnet)</size>";
                yield return null;
            }
            ui.SetActive(false);
            VillageGame.SetBlocking(this, false);
            running = false;
            if (!quit) done?.Invoke(gold, got);
        }
    }
}
