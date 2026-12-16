using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Player;
using Village.UI;

namespace Village.Life
{
    /// <summary>Un étang : avec une canne à pêche dans le sac, on peut y pêcher.</summary>
    public class FishingSpot : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => p.Inventory.Has(ItemId.Canne, 1)
            ? "Pêcher" : "Un étang (il faudrait une canne à pêche : fabrique-la à l'établi)";

        public bool Interact(PlayerInteractor p)
        {
            if (!p.Inventory.Has(ItemId.Canne, 1))
            {
                HUD.Instance?.Toast("Il te faut une canne à pêche (établi : 2 planches + 1 papier).", 4f);
                return false;
            }
            Fishing.Instance?.Begin(p, p.TargetPoint);
            return true;
        }
    }

    /// <summary>
    /// La pêche : on lance, on attend… le bouchon plonge : vite, « Ferrer ! » (Action, Espace ou le bouton).
    /// Trop tôt ou trop tard, le poisson s'échappe. La pluie et la nuit font mordre les koïs dorés.
    /// </summary>
    public class Fishing : MonoBehaviour
    {
        public static Fishing Instance { get; private set; }
        public bool Active { get; private set; }

        GameObject ui;
        Text label;
        bool pressed;

        void Awake() => Instance = this;

        public void Begin(PlayerInteractor p, Vector2 where)
        {
            if (Active) return;
            StartCoroutine(Session(p, where));
        }

        void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("Pêche", 60);
            canvas.transform.SetParent(transform, false);
            ui = canvas.gameObject;
            label = UIFactory.Label(canvas.transform, "", 36);
            label.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(1200f, 80f));
            var strike = UIFactory.MakeButton(canvas.transform, "Ferrer !", () => pressed = true, 40);
            strike.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(360f, 110f));
            var stop = UIFactory.MakeButton(canvas.transform, "Arrêter", () => { pressed = false; cancel = true; }, 28);
            stop.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(330f, 210f), new Vector2(200f, 80f));
        }

        bool cancel;

        bool StrikeInput()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool k = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            bool g = pad != null && pad.buttonSouth.wasPressedThisFrame;
            bool r = pressed;
            pressed = false;
            return k || g || r;
        }

        bool CancelInput()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); return true; }
            if (cancel) { cancel = false; return true; }
            return false;
        }

        IEnumerator Session(PlayerInteractor p, Vector2 where)
        {
            Active = true;
            if (ui == null) BuildUI();
            ui.SetActive(true);
            pressed = cancel = false;
            VillageGame.SetBlocking(this, true);

            var bob = VillageGame.Instance.CreateSprite("Bouchon", LifeArt.Bobber(false), where, transform, 300, lit: false);
            AudioManager.Play(Sfx.Water);
            label.text = "Tu lances ta ligne… attends que ça morde !";
            yield return null;

            bool done = false;
            while (!done)
            {
                // Attente : si on ferre trop tôt, le poisson file
                float wait = Random.Range(1.6f, 4.5f) * Plus.Jobs.BiteFactor;
                bool early = false;
                for (float t = 0f; t < wait; t += Time.deltaTime)
                {
                    bob.transform.position = where + new Vector2(0f, Mathf.Sin(t * 3f) * 0.03f);
                    if (CancelInput()) { done = true; break; }
                    if (StrikeInput()) { early = true; break; }
                    yield return null;
                }
                if (done) break;
                if (early)
                {
                    label.text = "Trop tôt ! Le poisson s'est enfui… On relance.";
                    yield return new WaitForSeconds(0.9f);
                    label.text = "Attends que le bouchon plonge…";
                    continue;
                }

                // Ça mord !
                bob.sprite = LifeArt.Bobber(true);
                label.text = "ÇA MORD ! Ferre vite !";
                AudioManager.Play(Sfx.Pickup);
                bool caught = false;
                int patience = Plus.Skills.Rank(Plus.Skill.Peche);
                float window = 0.85f + 0.3f * patience + Plus.Jobs.StrikeBonus;
                for (float t = 0f; t < window; t += Time.deltaTime)
                {
                    if (StrikeInput()) { caught = true; break; }
                    yield return null;
                }
                bob.sprite = LifeArt.Bobber(false);

                if (caught)
                {
                    var fish = Catch();
                    int left = p.Inventory.Add(fish, 1);
                    if (left > 0) LifeStorage.Put(fish, left);
                    AudioManager.Play(Sfx.Coin);
                    string species = Plus.PlusManager.OnFish(fish);
                    label.text = fish == ItemId.Koi ? $"INCROYABLE ! Un koï doré ! ({species})" : $"Un beau poisson ! ({species})";
                    label.text += Plus.Jobs.Fished(fish);
                    HUD.Instance?.Toast($"+1 {ItemDatabase.Name(fish)}" + (left > 0 ? " (sac plein : rangé dans le coffre)" : ""), 2.5f);
                    if (fish == ItemId.Koi && RimuruNpc.Following) RimuruNpc.AddFriendship(3);
                }
                else label.text = "Trop tard… Il a filé !";
                yield return new WaitForSeconds(1.1f);
                label.text = "Encore une ? Attends que ça morde… (Arrêter pour ranger la canne)";
            }

            Destroy(bob.gameObject);
            ui.SetActive(false);
            VillageGame.SetBlocking(this, false);
            Active = false;
        }

        static ItemId Catch()
        {
            float koi = 0.07f + 0.06f * Plus.Skills.Rank(Plus.Skill.Peche);
            if (LifeManager.Raining) koi += 0.06f;
            if (DayNightCycle_IsNight) koi += 0.05f;
            return Random.value < Plus.Jobs.Koi(koi) ? ItemId.Koi : ItemId.Poisson;
        }

        static bool DayNightCycle_IsNight => Farming.DayNightCycle.Instance != null && Farming.DayNightCycle.Instance.IsNight;
    }

    /// <summary>La fenêtre du coffre : à gauche ton sac, à droite le coffre. Un clic déplace toute la pile.</summary>
    public static class StorageUI
    {
        static GameObject root;
        static RectTransform left, right;
        static PlayerInteractor player;

        public static void Open(PlayerInteractor p)
        {
            player = p;
            if (root == null) Build();
            root.SetActive(true);
            VillageGame.SetBlocking(root, true);
            Refresh();
        }

        static void Close()
        {
            if (root == null) return;
            root.SetActive(false);
            VillageGame.SetBlocking(root, false);
        }

        static void Build()
        {
            var canvas = UIFactory.CreateCanvas("Coffre", 42);
            root = canvas.gameObject;
            root.AddComponent<StorageCloser>();
            UIFactory.Veil(canvas);
            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1270f, 890f));
            var title = UIFactory.Label(panel.transform, "Coffre de rangement — clique une pile pour la déplacer", 34);
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(1180f, 56f));
            UIFactory.Label(panel.transform, "Ton sac", 30).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -80f), new Vector2(560f, 44f));
            UIFactory.Label(panel.transform, "Le coffre (partagé par tous les coffres)", 30).rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -80f), new Vector2(560f, 44f));
            left = UIFactory.Rect("Sac", panel.transform);
            left.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -130f), new Vector2(560f, 600f));
            right = UIFactory.Rect("Coffre", panel.transform);
            right.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -130f), new Vector2(560f, 600f));
            var all = UIFactory.MakeButton(panel.transform, "Tout ranger", () =>
            {
                var inv = player.Inventory;
                for (int i = 0; i < Inventory.TotalSlots; i++)
                {
                    var s = inv.GetSlot(i);
                    if (s.IsEmpty || Plus.Weapons.IsTool(s.id)) continue;
                    int n = inv.Count(s.id);
                    inv.Remove(s.id, n);
                    LifeStorage.Put(s.id, n);
                }
                Refresh();
            }, 28);
            all.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(44f, 36f), new Vector2(300f, 76f));
            var close = UIFactory.MakeButton(panel.transform, "Fermer", Close, 30);
            close.GetComponent<RectTransform>().Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-44f, 36f), new Vector2(300f, 76f));
            root.SetActive(false);
        }

        static void Refresh()
        {
            foreach (Transform c in left) Object.Destroy(c.gameObject);
            foreach (Transform c in right) Object.Destroy(c.gameObject);
            var inv = player.Inventory;

            // Le sac : une ligne par sorte d'objet
            var seen = new List<ItemId>();
            for (int i = 0; i < Inventory.TotalSlots; i++)
            {
                var s = inv.GetSlot(i);
                if (s.IsEmpty || seen.Contains(s.id)) continue;
                seen.Add(s.id);
            }
            for (int i = 0; i < seen.Count; i++)
            {
                var id = seen[i];
                Line(left, i, seen.Count, id, inv.Count(id), () => { int n = inv.Count(id); inv.Remove(id, n); LifeStorage.Put(id, n); Refresh(); });
            }

            var stored = new List<ItemStack>(LifeStorage.All);
            stored.Sort((a, b) => a.id.CompareTo(b.id));
            for (int i = 0; i < stored.Count; i++)
            {
                var id = stored[i].id;
                Line(right, i, stored.Count, id, stored[i].count, () =>
                {
                    int n = LifeStorage.Take(id, ItemDatabase.MaxStack);
                    int left2 = inv.Add(id, n);
                    if (left2 > 0) { LifeStorage.Put(id, left2); HUD.Instance?.Toast("Ton sac est plein !"); }
                    Refresh();
                });
            }
        }

        static void Line(RectTransform parent, int i, int total, ItemId id, int count, System.Action click)
        {
            // Deux colonnes ; trois, et plus serrées, quand il y a beaucoup de sortes d'objets
            int cols = total > 16 ? 3 : 2, col = i % cols, row = i / cols;
            float w = 568f / cols, step = Mathf.Min(70f, 600f / Mathf.Ceil(total / (float)cols)), h = step - 8f;
            var b = UIFactory.MakeButton(parent, null, () => click(), 24);
            b.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(col * w, -row * step), new Vector2(w - 8f, h));
            var icon = UIFactory.Icon(b.transform, "Icône", ItemDatabase.Icon(id));
            icon.raycastTarget = false;
            icon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(h - 14f, h - 14f));
            var t = UIFactory.Label(b.transform, $"{ItemDatabase.Name(id)} ×{count}", cols == 3 ? 17 : 22, TextAnchor.MiddleLeft);
            t.raycastTarget = false;
            t.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(h, 0f), new Vector2(w - h - 10f, h));
        }

        /// <summary>Échap ferme le coffre.</summary>
        class StorageCloser : MonoBehaviour
        {
            void Update()
            {
                var kb = Keyboard.current;
                var pad = Gamepad.current;
                if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
                {
                    VillageGame.ConsumeEscape();
                    Close();
                }
            }
        }
    }
}
