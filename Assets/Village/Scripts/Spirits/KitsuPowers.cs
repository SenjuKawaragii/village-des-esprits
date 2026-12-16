using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Spirits
{
    /// <summary>
    /// Kurama grandit : de 1 à 9 queues, chacune débloque un pouvoir.
    /// Il gagne de la force (« esprit ») quand on lui offre à manger, qu'on le caresse chaque jour,
    /// qu'on bat des yokai près de lui et qu'on termine des quêtes.
    ///
    /// Les MÉCANIQUES sont ici, séparées de son APPARENCE : le petit éventail de queues dessiné
    /// derrière lui est dans KitsuTailsVisual (à remplacer ou couper avec ShowTailSprites = false
    /// quand Kurama aura ses nouvelles images).
    /// </summary>
    public static class KitsuPowers
    {
        /// <summary>Dessiner les queues en plus derrière Kurama (mettre à false avec les nouvelles images de Kurama).</summary>
        public static bool ShowTailSprites = true;

        static readonly int[] Thresholds = { 0, 15, 40, 75, 120, 175, 240, 320, 420 };

        static readonly string[] PowerNames =
        {
            "Esprit renard : te suit et t'aide à récolter",
            "Lueur protectrice : la nuit, sa lumière fait fuir les yokai",
            "Récolte bénie : il trouve bien plus souvent une ressource en plus",
            "Pas du vent : tu marches plus vite",
            "Kitsunebi : il lance des flammes de renard sur les yokai",
            "Pluie d'esprit : chaque matin, il arrose tes parcelles",
            "Voile : chaque jour, il annule un coup que tu prends",
            "Cœur de renard : un cœur de vie en plus",
            "Neuf queues : il te ramène au sanctuaire d'un bond, et brille d'or",
        };

        public static int Xp => LifeManager.State.kitsuXp;

        public static int Tails
        {
            get
            {
                int n = 1;
                for (int i = 1; i < Thresholds.Length; i++) if (Xp >= Thresholds[i]) n = i + 1;
                return n;
            }
        }

        public static bool Has(int tails) => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended && Tails >= tails;

        public static string NextText => Tails >= 9 ? "Kurama a atteint sa forme ultime !" : $"Esprit : {Xp}/{Thresholds[Tails]} avant la {Tails + 1}e queue";

        // Pour la fiche de Kurama (TeamUI)
        /// <summary>Le chemin vers la queue suivante, de 0 à 1.</summary>
        public static float Progress => Tails >= 9 ? 1f : Mathf.InverseLerp(Thresholds[Tails - 1], Thresholds[Tails], Xp);
        public static string NextShort => $"{Xp} / {Thresholds[Mathf.Min(8, Tails)]}";
        public static string PowerName(int i) => PowerNames[i];
        public static string FormPower(int look) => FormPowers[Mathf.Clamp(look, 0, FormPowers.Length - 1)];
        public static string CurrentLookName => LookName(Look);

        public static void AddXp(int amount, string why)
        {
            if (amount <= 0 || SpiritCompanion.Instance == null || !SpiritCompanion.Instance.Befriended) return;
            int before = Tails;
            LifeManager.State.kitsuXp += amount;
            int after = Tails;
            if (after > before)
            {
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.ShowDialogue("Kurama grandit !", $"Une nouvelle queue apparaît : Kurama en a maintenant {after} !\nNouveau pouvoir — {PowerNames[after - 1]}.", 8f);
                Apply();
            }
            else if (!string.IsNullOrEmpty(why)) HUD.Instance?.Toast($"{why} : Kurama gagne {amount} d'esprit ({NextText.ToLower()})", 3f);
        }

        // ------------------------------------------------------------------ Pouvoirs passifs

        static float baseSpeed = -1f;

        /// <summary>Applique les pouvoirs permanents (vitesse, cœur en plus, chance de récolte).</summary>
        public static void Apply()
        {
            var fox = SpiritCompanion.Instance;
            if (fox != null) fox.harvestBonusChance = (Has(3) ? 0.6f : 0.35f) + (Is(0) ? 0.25f : 0f);
            var p = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            if (p == null) return;
            var motor = p.Motor;
            if (motor != null)
            {
                if (baseSpeed < 0f) baseSpeed = motor.moveSpeed;
                motor.moveSpeed = baseSpeed * (Has(4) ? 1.2f : 1f) * (Is(3) && Dark ? 1.2f : 1f) * Plus.Skills.SpeedFactor * Mount.Speed;
            }
            var health = p.GetComponent<PlayerHealth>();
            if (health != null)
            {
                int want = (Has(8) ? 6 : 5) + Plus.Skills.ExtraHearts;
                if (health.maxHearts != want) { bool more = want > health.maxHearts; health.maxHearts = want; health.Heal(more ? 4 : 0); }
            }
        }

        /// <summary>La lueur de Kurama fait fuir les yokai (2 queues, la nuit).</summary>
        public static bool LightAt(Vector2 p, out Vector2 pos)
        {
            pos = default;
            var fox = SpiritCompanion.Instance;
            if (fox == null || !Has(2)) return false;
            var c = DayNightCycle.Instance;
            if (c == null || c.Darkness < 0.4f) return false;
            pos = fox.transform.position;
            return Vector2.Distance(p, pos) < 1.3f;
        }

        /// <summary>Le voile (7 queues) : annule un coup par jour.</summary>
        static bool Shield()
        {
            var s = LifeManager.State;
            if (!Has(7) || s.kitsuShieldDay == LifeManager.Day) return false;
            s.kitsuShieldDay = LifeManager.Day;
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.Toast("Le voile de Kurama t'a protégé de ce coup !", 3f);
            return true;
        }

        // ------------------------------------------------------------------ Menu de Kurama

        public static void OpenMenu(SpiritCompanion fox, PlayerInteractor p)
        {
            var inv = p.Inventory;
            var s = LifeManager.State;
            var entries = new List<ShopUI.Entry>
            {
                new ShopUI.Entry
                {
                    label = () => s.kitsuPetDay == LifeManager.Day ? "Caresser Kurama (déjà fait aujourd'hui)" : "Caresser Kurama",
                    onClick = () => { ShopUI.Instance?.Close(); fox.Pet(); if (s.kitsuPetDay != LifeManager.Day) { s.kitsuPetDay = LifeManager.Day; AddXp(3, "Une caresse"); } },
                },
                new ShopUI.Entry
                {
                    label = () => OfferValue(inv.SelectedItem) > 0 ? $"Lui offrir : {ItemDatabase.Name(inv.SelectedItem)} (+{OfferValue(inv.SelectedItem)} esprit)"
                        : "Lui offrir à manger (prends en main radis, soupe, poisson, fleur de lune…)",
                    onClick = () =>
                    {
                        int v = OfferValue(inv.SelectedItem);
                        if (v <= 0) { HUD.Instance?.Toast("Kurama n'en veut pas. Il aime les radis, fleurs de lune, soupes, poissons, sushis, âmes de yokai…"); return; }
                        inv.RemoveFromSelected(1);
                        AudioManager.Play(Sfx.Pickup);
                        fox.Feed();
                        AddXp(v, "Miam");
                    },
                },
                new ShopUI.Entry { label = () => $"Ses pouvoirs ({Tails} queue(s)) — {NextText}", onClick = ShowPowers },
            };
            entries.Add(new ShopUI.Entry { label = () => $"Se transformer (maintenant : {LookName(Look)})", onClick = () => { ShopUI.Instance?.Close(); OpenLooks(fox, p); } });
            entries.Add(new ShopUI.Entry { label = () => Mount.On ? "Descendre de son dos (Y)" : Tails >= Mount.TailsNeeded ? "Monter sur son dos (Y)" : $"Monter sur son dos (quand il aura {Mount.TailsNeeded} queues)", onClick = () => { ShopUI.Instance?.Close(); Mount.Toggle(); } });
            if (Has(9))
                entries.Add(new ShopUI.Entry
                {
                    label = () => "Bondir jusqu'au sanctuaire avec Kurama",
                    onClick = () => { ShopUI.Instance?.Close(); Leap(p); },
                });
            ShopUI.Instance?.Open($"Kurama — {Tails} queue(s)", entries);
        }

        // ------------------------------------------------------------------ Transformations

        /// <summary>Comment se débloque chaque forme (dans l'ordre de KuramaArt.Looks, à partir de la deuxième).</summary>
        static readonly (string hint, System.Func<bool> won)[] Forms =
        {
            ("fouille l'ancien temple et le temple de la montagne", () => Plus.P.S.ruinsSearched.Contains(9) && Plus.P.S.ruinsSearched.Contains(10)),
            ("sauve le village pendant une nuit rouge", () => Plus.P.S.redMoonDone > 0),
            ("fais grandir Kurama jusqu'à ses neuf queues", () => Tails >= 9),
            ("rends le village magnifique (beauté 60)", () => Building.BuildMode.Instance != null && BuildingDatabase.Beauty(Building.BuildMode.Instance.Buildings) >= 60),
            ("bats l'Ombre du Givre avec Rimuru, au sommet", () => Plus.P.S.rimuruChapter >= 5),
        };

        static int preview;
        static float previewUntil;

        /// <summary>Braise est là depuis le début, les autres se débloquent.</summary>
        static bool Unlocked(int look) => look <= 1 || LifeManager.State.kuramaForms.Contains(look);

        /// <summary>La forme affichée : 1 et plus = KuramaArt.Looks[n - 1], 0 = le petit renard d'origine.</summary>
        public static int Look
        {
            get
            {
                if (preview > 0 && Time.time < previewUntil) return preview;
                int l = LifeManager.State.kuramaLook;
                if (l < 0) return 0;
                return l == 0 || l > KuramaArt.Looks.Length || !Unlocked(l) ? 1 : l;
            }
        }

        static Color[] Colours(int look)
        {
            var k = KuramaArt.Looks[Mathf.Clamp(look, 1, KuramaArt.Looks.Length) - 1];
            return new Color[] { PixelCanvas.Hex(k.tip[1]), PixelCanvas.Hex(k.tip[2]), PixelCanvas.Hex(k.fur[1]), Color.white };
        }

        static void Flash(int look, int count)
        {
            var fox = SpiritCompanion.Instance;
            if (fox != null) fox.Cast(1.8f);
            if (fox != null) Building.Sparkles.Burst((Vector2)fox.transform.position + new Vector2(0f, 0.8f), Colours(look), count, 5f, 1.1f, -1.5f, 0.14f);
            AudioManager.Play(Sfx.Spirit);
        }

        /// <summary>Un événement vient-il de débloquer une forme ? Kurama la montre quelques secondes.</summary>
        public static void CheckForms()
        {
            if (Time.time < previewUntil || !Plus.P.Started || VillageGame.UIBlocking) return;
            for (int i = 0; i < Forms.Length; i++)
            {
                int look = i + 2;
                if (Unlocked(look) || !Forms[i].won()) continue;
                LifeManager.State.kuramaForms.Add(look);
                preview = look;
                previewUntil = Time.time + 7f;
                Flash(look, 50);
                HUD.Instance?.ShowDialogue("Kurama se transforme !", $"Nouvelle forme : {LookName(look)}, {KuramaArt.Looks[look - 1].about}. Son pouvoir — {FormPowers[look]}.\nParle à Kurama pour la choisir quand tu veux.", 7f);
                return;
            }
        }

        /// <summary>Le pouvoir de chaque forme (0 = le petit renard d'origine).</summary>
        static readonly string[] FormPowers =
        {
            "bon flair : il trouve plus souvent une ressource en plus",
            "griffes de braise : ton 3e coup de sabre explose en flammes",
            "bénédiction : un quart de cœur te revient toutes les 12 secondes",
            "pas de l'ombre : la nuit, tu cours plus vite et les yokai te voient de moins loin",
            "sagesse : ton coup spécial se recharge deux fois plus vite",
            "printemps : une récolte de plus sur chaque parcelle",
            "souffle glacé : les yokai près de lui avancent au ralenti",
        };

        /// <summary>Kurama est-il ton compagnon, sous cette forme ?</summary>
        public static bool Is(int look) => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended && Look == look;

        static bool Dark => DayNightCycle.Instance != null && DayNightCycle.Instance.Darkness > 0.4f;

        /// <summary>Minuit : les yokai te voient de moins loin.</summary>
        public static float SightFactor => Is(3) ? 0.6f : 1f;

        /// <summary>Givre : ce yokai est-il gelé par Kurama ?</summary>
        public static bool Chills(Vector2 p) => Is(6) && Vector2.Distance(p, SpiritCompanion.Instance.transform.position) < 3.2f;

        static float nextBless;
        static int applied = -1;

        /// <summary>Chaque seconde : les pouvoirs qui dépendent de la forme et de l'heure.</summary>
        public static void TickForm()
        {
            int now = Look * 2 + (Dark ? 1 : 0);
            if (now != applied) { applied = now; Apply(); }
            if (!Is(2) || Time.time < nextBless || !Plus.P.Started || Plus.P.Player == null) return;
            var health = Plus.P.Player.GetComponent<PlayerHealth>();
            if (health == null || health.IsFull || health.Quarters <= 0) return;
            nextBless = Time.time + 12f;
            health.Heal(1);
            Building.Sparkles.Burst((Vector2)Plus.P.Player.transform.position + new Vector2(0f, 0.9f), new[] { Color.white, new Color(1f, 0.6f, 0.7f) }, 6, 1.4f, 0.8f, -1.5f);
        }

        static string LookName(int look) => look <= 0 ? "Petit renard" : KuramaArt.Looks[look - 1].name;

        /// <summary>Le choix de la forme de Kurama (retenu dans la sauvegarde).</summary>
        public static void OpenLooks(SpiritCompanion fox, PlayerInteractor p)
        {
            preview = 0;
            var entries = new List<ShopUI.Entry>();
            for (int i = 1; i <= KuramaArt.Looks.Length + 1; i++)
            {
                int look = i > KuramaArt.Looks.Length ? 0 : i; // le renard d'origine, en dernier
                string about = look == 0 ? "celui d'avant" : KuramaArt.Looks[look - 1].about;
                entries.Add(new ShopUI.Entry
                {
                    label = () => Unlocked(look) ? (Look == look ? "✔ " : "") + $"{LookName(look)} : {about}\n<size=22><color=#ffd98a>{FormPowers[look]}</color></size>" : $"<color=#b8a8c4>??? : {Forms[look - 2].hint}</color>",
                    onClick = () =>
                    {
                        if (!Unlocked(look)) { AudioManager.Play(Sfx.Click); return; }
                        LifeManager.State.kuramaLook = look == 0 ? -1 : look;
                        Flash(Mathf.Max(1, look), 26);
                        Apply();
                    },
                });
            }
            ShopUI.Instance?.Open("Les formes de Kurama", entries);
        }

        static int OfferValue(ItemId id)
        {
            switch (id)
            {
                case ItemId.Radis: return 2;
                case ItemId.Poisson: return 4;
                case ItemId.Soupe: return 5;
                case ItemId.FleurDeLune: return 6;
                case ItemId.AmeYokai: return 3;
                case ItemId.Sushi: return 9;
                case ItemId.Ragout: return 12;
                case ItemId.Koi: return 15;
                case ItemId.Cristal: return 20;
                default: return 0;
            }
        }

        static void ShowPowers()
        {
            var lines = new List<string>();
            for (int i = 0; i < PowerNames.Length; i++)
                lines.Add((Tails > i ? "✔ " : "· ") + $"{i + 1} : " + PowerNames[i]);
            ShopUI.Instance?.Close();
            HUD.Instance?.ShowDialogue("Les pouvoirs de Kurama", string.Join("\n", lines), 14f);
        }

        static void Leap(PlayerInteractor p)
        {
            if (!Plus.P.Outside)
            {
                HUD.Instance?.Toast("Kurama ne peut bondir que dehors, au village.");
                return;
            }
            var fox = SpiritCompanion.Instance;
            Vector2 to = fox != null ? fox.homePosition + new Vector2(0f, -1f) : Vector2.zero;
            p.transform.position = to;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
            if (fox != null) fox.transform.position = to + new Vector2(-0.8f, 0f);
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.Toast("Hop ! Kurama t'a ramené au sanctuaire.");
        }

        // ------------------------------------------------------------------ Démarrage

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            PlayerHealth.TryShield = Shield;
            Yokai.Vanishing -= OnYokaiGone;
            Yokai.Vanishing += OnYokaiGone;
        }

        static void OnYokaiGone(Yokai y, bool defeated)
        {
            var fox = SpiritCompanion.Instance;
            if (!defeated || fox == null || !fox.Befriended) return;
            if (Vector2.Distance(fox.transform.position, y.transform.position) < 7f) { AddXp(2, null); fox.Cheer(1.2f); }
        }
    }

    /// <summary>
    /// Les pouvoirs « actifs » de Kurama (flammes, arrosage du matin) et le suivi des quêtes.
    /// Ajouté automatiquement sur Kurama.
    /// </summary>
    public class KitsuPowerRunner : MonoBehaviour
    {
        SpiritCompanion fox;
        float nextFire;
        int lastQuest = -1;
        bool hooked;

        float nextForm;
        void Awake() => fox = GetComponent<SpiritCompanion>();

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        void Update()
        {
            if (!hooked && DayNightCycle.Instance != null) { DayNightCycle.Instance.NewDay += OnNewDay; hooked = true; KitsuPowers.Apply(); }
            if (fox == null || !fox.Befriended) return;

            if (Time.time >= nextForm) { nextForm = Time.time + 1f; KitsuPowers.CheckForms(); KitsuPowers.TickForm(); }

            // Les quêtes terminées rendent Kurama plus fort
            int q = Story.StoryManager.State.quest;
            if (lastQuest >= 0 && q > lastQuest) KitsuPowers.AddXp(10 * (q - lastQuest), "Quête terminée");
            lastQuest = q;

            // Kitsunebi (5 queues)
            if (KitsuPowers.Has(5) && Time.time >= nextFire)
            {
                Yokai best = null;
                float bestD = 5f;
                foreach (var y in Yokai.All)
                {
                    if (y == null || !y.Alive || y.puppet) continue;
                    float d = Vector2.Distance(transform.position, y.transform.position);
                    if (d < bestD) { bestD = d; best = y; }
                }
                if (best != null)
                {
                    nextFire = Time.time + 2.2f;
                    fox.Cast(0.5f);
                    StartCoroutine(Fire(best));
                }
            }
        }

        IEnumerator Fire(Yokai target)
        {
            Vector2 start = (Vector2)transform.position + new Vector2(0f, 0.5f);
            var sr = VillageGame.Instance.CreateSprite("Kitsunebi", LifeArt.FoxFire(), start, null, 350, lit: false);
            AudioManager.Play(Sfx.Spirit);
            for (float t = 0f; t < 1.2f && sr != null; t += Time.deltaTime)
            {
                if (target == null || !target.Alive) break;
                Vector2 to = (Vector2)target.transform.position + new Vector2(0f, 0.4f);
                Vector2 p = Vector2.MoveTowards(sr.transform.position, to, 9f * Time.deltaTime);
                sr.transform.position = p;
                if (Vector2.Distance(p, to) < 0.2f)
                {
                    target.TakeHit(1, start);
                    break;
                }
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        void OnNewDay(int day)
        {
            if (KitsuPowers.Has(6) && !Network.NetSession.IsClientOnly) StartCoroutine(WaterAll());
        }

        IEnumerator WaterAll()
        {
            yield return null; // après la remise à zéro de l'arrosage du matin
            var bm = Building.BuildMode.Instance;
            if (bm == null) yield break;
            int n = 0;
            foreach (var b in bm.Buildings)
            {
                var c = b != null ? b.GetComponent<CropPlot>() : null;
                if (c == null || c.IsEmpty || c.Watered) continue;
                c.WaterFromWell();
                n++;
            }
            if (n > 0) HUD.Instance?.Toast($"Kurama a fait pleuvoir sur {n} parcelle(s) pendant la nuit.", 3f);
        }
    }

    /// <summary>
    /// L'APPARENCE des queues : un petit éventail derrière Kurama, et une aura dorée à 9 queues.
    /// Entièrement séparé des pouvoirs : on peut supprimer ce composant ou mettre
    /// KitsuPowers.ShowTailSprites = false sans rien casser.
    /// </summary>
    public class KitsuTailsVisual : MonoBehaviour
    {
        readonly List<SpriteRenderer> tails = new List<SpriteRenderer>();
        SpriteRenderer fox;
        UnityEngine.Rendering.Universal.Light2D aura;

        void Start() => fox = GetComponent<SpriteRenderer>();

        void LateUpdate()
        {
            int extra = KitsuPowers.ShowTailSprites && KitsuPowers.Look <= 0 && SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended ? KitsuPowers.Tails - 1 : 0;
            while (tails.Count < extra)
            {
                var sr = VillageGame.Instance.CreateSprite("Queue", LifeArt.Tail(), transform.position, transform);
                tails.Add(sr);
            }
            bool flip = fox != null && fox.flipX;
            for (int i = 0; i < tails.Count; i++)
            {
                var sr = tails[i];
                sr.enabled = i < extra;
                if (!sr.enabled) continue;
                float spread = extra <= 1 ? 0f : (i / (float)(extra - 1) - 0.5f) * 110f;
                float sway = Mathf.Sin(Time.time * 2.2f + i * 0.7f) * 6f;
                sr.transform.localPosition = new Vector3(flip ? 0.25f : -0.25f, 0.3f, 0f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, (flip ? -1f : 1f) * (35f + spread * 0.5f) + spread * 0.4f + sway);
                sr.sortingOrder = (fox != null ? fox.sortingOrder : 0) - 1;
                sr.color = KitsuPowers.Tails >= 9 ? new Color(1f, 0.88f, 0.5f) : Color.white;
            }

            if (KitsuPowers.Tails >= 9 && KitsuPowers.ShowTailSprites && aura == null)
            {
                aura = new GameObject("Aura dorée").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                aura.transform.SetParent(transform, false);
                aura.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                aura.color = new Color(1f, 0.8f, 0.35f);
                aura.pointLightOuterRadius = 1.6f;
                aura.intensity = 0.7f;
            }
        }
    }
}
