using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Player;
using Village.UI;

namespace Village.Building
{
    /// <summary>
    /// Mode construction (touche B, bouton "Construire", bouton Select/View de la manette).
    /// 1. On choisit une construction dans le catalogue. Il se range, et une petite barre le remplace.
    /// 2. Un "fantôme" suit la souris (ou se place devant le perso à la manette, ou là où on touche l'écran).
    /// 3. Clic ou Action pour poser. En gardant le clic, on trace des chemins, des haies, des ruisseaux…
    /// Outils : déplacer, copier, démolir, annuler. R : retourner, C : couleur, U : annuler, clic droit ou Échap : retour.
    /// </summary>
    public class BuildMode : MonoBehaviour
    {
        public static BuildMode Instance { get; private set; }

        public PlayerInteractor player;

        enum Tool { None, Place, Move, Copy, Remove }
        Tool tool;

        public bool MenuOpen => menu != null && menu.activeSelf;
        /// <summary>Un outil est en main : Action sert à construire.</summary>
        public bool HasSelection => tool != Tool.None;
        /// <summary>Tient-on cette construction, prête à être posée ?</summary>
        public bool Holding(BuildingId id) => tool == Tool.Place && selected != null && selected.id == id;

        // Cases occupées par un bâtiment
        readonly Dictionary<Vector2Int, PlacedBuilding> occupied = new Dictionary<Vector2Int, PlacedBuilding>();

        BuildingInfo selected;
        int style;                  // couleur (unités) et retourné (+10)
        PlacedBuilding moving;      // ce qu'on est en train de déplacer
        Vector2Int origin;
        bool valid;
        string why;                 // pourquoi on ne peut pas poser ici
        SpriteRenderer ghost, grid, spot, ring;
        Transform buildingsRoot;

        readonly Collider2D[] overlap = new Collider2D[24];

        static readonly Color GhostOk = new Color(0.75f, 1f, 0.75f, 0.8f);
        static readonly Color GhostBad = new Color(1f, 0.45f, 0.45f, 0.6f);

        void Awake()
        {
            Instance = this;
            buildingsRoot = new GameObject("Constructions").transform;
        }

        void Start()
        {
            var game = VillageGame.Instance;
            grid = game.CreateSprite("Grille de construction", BuildArt.GridCell(), Vector3.zero, null, 445, lit: false);
            grid.drawMode = SpriteDrawMode.Tiled;
            grid.size = new Vector2(41f, 25f);
            spot = game.CreateSprite("Emplacement", BuildArt.SpotCell(), Vector3.zero, null, 446, lit: false);
            spot.drawMode = SpriteDrawMode.Tiled;
            ring = game.CreateSprite("Portée", Plus.PlusArt.Ring(), Vector3.zero, null, 446, lit: false);
            ring.color = new Color(0.5f, 0.85f, 1f, 0.35f);
            ghost = game.CreateSprite("Fantôme de construction", null, Vector3.zero, null, 447, lit: false);
            HideGuides();
            BuildMenu();
            menu.SetActive(false);
        }

        void HideGuides() => ghost.enabled = grid.enabled = spot.enabled = ring.enabled = false;

        // ------------------------------------------------------------------ Où l'on vise

        bool useMouse;
        Vector2? pinned;            // point touché sur l'écran tactile
        float ignoreUntil;          // le doigt vient de choisir un endroit : ce toucher-là ne pose rien

        static bool OverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        static Vector2 World(Vector2 screen)
        {
            var cam = Camera.main;
            return cam != null ? (Vector2)cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)) : Vector2.zero;
        }

        /// <summary>Vise un point précis (écran tactile).</summary>
        public void AimAt(Vector2 world) { pinned = world; useMouse = false; }

        void ReadPointer()
        {
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            var touch = Touchscreen.current;
            if (pad != null && !IsVirtual(pad) && (pad.leftStick.ReadValue().sqrMagnitude > 0.2f || pad.dpad.ReadValue().sqrMagnitude > 0.2f)) { useMouse = false; pinned = null; }
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                if (PlayerInteractor.OverUI(touch.primaryTouch.position.ReadValue())) return;
                var at = World(touch.primaryTouch.position.ReadValue());
                bool again = pinned.HasValue && VillageGame.Cell(pinned.Value) == VillageGame.Cell(at);
                AimAt(at);
                if (!again) ignoreUntil = Time.unscaledTime + 0.3f; // premier toucher : on montre ; deuxième au même endroit : on pose
            }
            else if (mouse != null && (touch == null || !touch.primaryTouch.press.isPressed) && (mouse.delta.ReadValue().sqrMagnitude > 0.5f || mouse.leftButton.wasPressedThisFrame)) { useMouse = true; pinned = null; }
        }

        /// <summary>Le joystick de l'écran imite une manette : il ne compte pas comme une vraie.</summary>
        static bool IsVirtual(Gamepad pad) => HUD.Instance != null && HUD.Instance.Touch;

        bool Pointing => useMouse || pinned.HasValue;
        Vector2 AimPoint => useMouse && Mouse.current != null ? World(Mouse.current.position.ReadValue()) : pinned ?? player.TargetPoint;

        /// <summary>L'emplacement : centré sous la souris, ou collé devant le perso.</summary>
        Vector2Int ComputeOrigin(BuildingInfo b)
        {
            int w = b.size.x, h = b.size.y;
            var cell = VillageGame.Cell(AimPoint);
            if (Pointing) return new Vector2Int(cell.x - (w - 1) / 2, cell.y);
            Vector2 f = player.Motor.Facing;
            if (Mathf.Abs(f.x) > Mathf.Abs(f.y))
                return new Vector2Int(f.x > 0 ? cell.x : cell.x - (w - 1), cell.y - (h - 1) / 2);
            return new Vector2Int(cell.x - (w - 1) / 2, f.y > 0 ? cell.y : cell.y - (h - 1));
        }

        /// <summary>La construction visée : sa case, ou n'importe quel bout de son image (un toit, une branche).</summary>
        PlacedBuilding Aimed()
        {
            if (player == null) return null;
            var p = AimPoint;
            if (occupied.TryGetValue(VillageGame.Cell(p), out var b) && b != null) return b;
            if (!Pointing) return null;
            PlacedBuilding best = null;
            foreach (var o in placed)
            {
                if (o == null) continue;
                var sr = o.GetComponent<SpriteRenderer>();
                var box = sr.bounds;
                if (p.x < box.min.x + 0.15f || p.x > box.max.x - 0.15f || p.y < box.min.y || p.y > box.max.y - 0.15f) continue;
                if (best == null || o.origin.y < best.origin.y) best = o;
            }
            return best;
        }

        // ------------------------------------------------------------------ Chaque image

        bool stroke;                // on trace en gardant le clic
        Vector2Int strokeFrom;

        void Update()
        {
            if (VillageGame.UIBlocking)
            {
                HideGuides();
                stroke = false;
                return;
            }

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            if ((kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame))
                Toggle();
            if (((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame) || (HasSelection && mouse != null && mouse.rightButton.wasPressedThisFrame))
                && (MenuOpen || HasSelection))
            {
                VillageGame.ConsumeEscape();
                Cancel();
            }

            if (!MenuOpen) { HideGuides(); return; }
            RefreshCosts();
            if (!HasSelection) { HideGuides(); return; }

            ReadPointer();
            if (Plus.P.Pressed("r") || (pad != null && pad.rightTrigger.wasPressedThisFrame)) Flip();
            if (Plus.P.Pressed("c") || (pad != null && pad.buttonNorth.wasPressedThisFrame && tool == Tool.Place)) NextColour();
            if (Plus.P.Pressed("u") || (pad != null && pad.leftTrigger.wasPressedThisFrame)) Undo();

            bool over = useMouse && OverUI();
            Vector2 aim = AimPoint;
            grid.enabled = true;
            grid.transform.position = new Vector3(Mathf.Floor(aim.x) - 20f, Mathf.Floor(aim.y) - 12f, 0f);

            // Outils qui visent une construction déjà posée
            if (selected == null)
            {
                var target = over ? null : Aimed();
                ghost.enabled = spot.enabled = target != null;
                ring.enabled = false;
                if (target == null) return;
                var info = BuildingDatabase.Get(target.id);
                var from = target.GetComponent<SpriteRenderer>();
                ghost.sprite = from.sprite;
                ghost.flipX = from.flipX;
                ghost.transform.position = target.transform.position;
                ghost.color = tool == Tool.Remove ? new Color(1f, 0.35f, 0.35f, 0.75f) : new Color(0.6f, 0.85f, 1f, 0.75f);
                ShowSpot(target.origin, info.size, ghost.color);
                return;
            }

            origin = ComputeOrigin(selected);
            valid = CanPlace(selected, origin, out why);
            ghost.enabled = !over;
            spot.enabled = !over;
            ShowGhostSprite();
            var at = new Vector3(origin.x + selected.size.x / 2f, origin.y, 0f);
            ghost.transform.position = Vector3.Distance(ghost.transform.position, at) > 4f ? at : Vector3.Lerp(ghost.transform.position, at, Time.unscaledDeltaTime * 30f);
            ghost.color = valid ? GhostOk : GhostBad;
            ShowSpot(origin, selected.size, valid ? new Color(0.5f, 1f, 0.5f, 0.55f) : new Color(1f, 0.35f, 0.35f, 0.55f));
            float range = selected.id == BuildingId.Puits ? WellWater.Radius : 0f;
            ring.enabled = range > 0f && !over;
            if (ring.enabled)
            {
                ring.transform.position = at + new Vector3(0f, 0.4f, 0f);
                ring.transform.localScale = Vector3.one * (range * 2f / ring.sprite.bounds.size.x);
            }

            // Garder le clic : on trace
            if (stroke && (mouse == null || !mouse.leftButton.isPressed)) { stroke = false; BuilderGoals.Check(); }
            if (stroke && !over && origin != strokeFrom) PaintTo(origin);
        }

        void ShowSpot(Vector2Int o, Vector2Int size, Color color)
        {
            spot.transform.position = new Vector3(o.x, o.y, 0f);
            spot.size = size;
            spot.color = new Color(color.r, color.g, color.b, 0.55f);
        }

        void ShowGhostSprite()
        {
            ghost.sprite = BuildArt.Group(selected.id) > 0 ? BuildArt.Tile(selected.id, MaskAt(selected.id, origin), style % 10) : BuildingFactory.SpriteFor(selected, style);
            ghost.flipX = style >= 10;
        }

        static bool Paintable(BuildingInfo b) => b.size.x == 1 && b.size.y == 1 && !b.Furniture && (b.walkable || BuildArt.Group(b.id) > 0);

        /// <summary>Remplit toutes les cases entre la dernière et celle-ci (même si la souris va vite).</summary>
        void PaintTo(Vector2Int to)
        {
            int steps = Mathf.Max(Mathf.Abs(to.x - strokeFrom.x), Mathf.Abs(to.y - strokeFrom.y));
            var from = strokeFrom;
            strokeFrom = to;
            for (int i = 1; i <= steps; i++)
            {
                var c = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, i / (float)steps)), Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, i / (float)steps)));
                if (!CanPlace(selected, c, out _)) continue;
                if (!CanAfford(selected.cost)) { HUD.Instance?.Toast("Il manque : " + MissingText(selected.cost)); stroke = false; return; }
                PlaceNew(c);
            }
        }

        // ------------------------------------------------------------------ Ouvrir, fermer, choisir

        public void Toggle()
        {
            if (MenuOpen) { Close(); return; }
            menu.SetActive(true);
            FirstLook();
            // Dedans : seulement les meubles. Dehors : tout sauf les meubles.
            bool inside = Interiors.InteriorManager.Inside;
            if (inside != (tab == BuildCategory.Meubles)) { page = 0; ShowTab(inside ? BuildCategory.Meubles : BuildCategory.Village); }
            else Reshow();
            SetTool(Tool.None);
        }

        /// <summary>Échap : d'abord on range l'outil et le catalogue revient, puis on ferme.</summary>
        public void Cancel()
        {
            if (tool == Tool.Move && moving != null) { SetTool(Tool.Move); return; } // on repose ce qu'on tenait
            if (HasSelection) SetTool(Tool.None);
            else if (MenuOpen) Close();
        }

        public void Close()
        {
            SetTool(Tool.None);
            menu.SetActive(false);
        }

        void SetTool(Tool t)
        {
            if (moving != null) Fade(moving, 1f);
            moving = null;
            selected = null;
            stroke = false;
            tool = t;
            if (t != Tool.None) pinned = null;
            if (catalogue != null) RefreshPanels();
        }

        static void Fade(PlacedBuilding b, float a)
        {
            var sr = b != null ? b.GetComponent<SpriteRenderer>() : null;
            if (sr != null) sr.color = new Color(1f, 1f, 1f, a);
        }

        /// <summary>Prend une construction en main.</summary>
        public void Select(BuildingInfo info, int withStyle = 0)
        {
            if (info == null) { SetTool(Tool.None); return; }
            if (!Unlocked(info))
            {
                if (!RankOk(info)) HUD.Instance?.Toast($"{info.name} : se débloque quand le village devient {Plus.Town.Names[Plus.Town.RankFor(info.id)].ToLower()} (Maison du conseil).", 4f);
                else HUD.Instance?.Toast($"{info.name} : se débloque plus tard dans l'histoire ({Story.StoryManager.QuestTitle(info.unlockQuest)}).", 4f);
                return;
            }
            SetTool(Tool.Place);
            selected = info;
            style = withStyle;
            RefreshPanels();
            var fan = Villagers.Wishes.WhoWants(info.id);
            if (fan != null) HUD.Instance?.Toast($"C'est le souhait de {fan.villagerName} ! Pose-le dans le cercle, autour de sa maison.", 5f);
        }

        /// <summary>Débloqué par l'histoire ? (en coop chez un ami : tout est disponible)</summary>
        public static bool Unlocked(BuildingInfo info) =>
            !info.hidden && (info.unlockQuest <= 0 || Network.NetSession.IsClientOnly || Story.StoryManager.State.quest >= info.unlockQuest) && RankOk(info);

        /// <summary>Le village a-t-il le rang qu'il faut ? (voir Plus/Town)</summary>
        static bool RankOk(BuildingInfo info) => Network.NetSession.IsClientOnly || Plus.Town.RankFor(info.id) <= Plus.Town.Rank;

        /// <summary>Pourrait-on poser ça ici, avec « margin » cases libres tout autour ? (pour les demandes des habitants)</summary>
        public bool CanBuildAt(BuildingInfo b, Vector2Int o, int margin)
        {
            var around = new Vector2Int(margin, margin);
            for (int x = -margin; x < b.size.x + margin; x++)
                for (int y = -margin; y < b.size.y + margin; y++)
                    if (occupied.ContainsKey(new Vector2Int(o.x + x, o.y + y))) return false;
            if (!CanPlace(b, o, out _)) return false;
            var center = new Vector2(o.x + b.size.x / 2f, o.y + b.size.y / 2f);
            return Physics2D.OverlapBox(center, (Vector2)(b.size + around * 2) - new Vector2(0.2f, 0.2f), 0f) == null;
        }

        void Flip()
        {
            if (selected == null || BuildArt.Group(selected.id) > 0) return;
            style = style >= 10 ? style - 10 : style + 10;
            Audio.AudioManager.Play(Audio.Sfx.Click);
        }

        void NextColour()
        {
            var list = selected != null ? BuildArt.Colours(selected.id) : null;
            if (list == null) return;
            int n = (style % 10 + 1) % list.Length;
            style = style / 10 * 10 + n;
            Audio.AudioManager.Play(Audio.Sfx.Click);
            RefreshPanels();
        }

        // ------------------------------------------------------------------ Payer (le sac, puis le coffre partagé)

        int Have(ItemId id) => player.Inventory.Count(id) + Life.LifeStorage.Count(id);

        bool CanAfford(Cost[] cost)
        {
            foreach (var c in cost) if (Have(c.item) < c.amount) return false;
            return true;
        }

        string MissingText(Cost[] cost)
        {
            var parts = new List<string>();
            foreach (var c in cost) if (Have(c.item) < c.amount) parts.Add($"{c.amount - Have(c.item)} {ItemDatabase.Name(c.item)}");
            return string.Join(", ", parts);
        }

        void Pay(Cost[] cost)
        {
            foreach (var c in cost)
            {
                int bag = Mathf.Min(c.amount, player.Inventory.Count(c.item));
                if (bag > 0) player.Inventory.Remove(c.item, bag);
                if (bag < c.amount) Life.LifeStorage.Take(c.item, c.amount - bag);
            }
        }

        // ------------------------------------------------------------------ Le bouton d'action

        public void TryPlace()
        {
            if (Time.unscaledTime < ignoreUntil) return;
            if (tool == Tool.Remove) { TryRemove(); return; }
            if (selected == null)
            {
                var b = Aimed();
                if (b == null) { HUD.Instance?.Toast(tool == Tool.Move ? "Vise une construction à déplacer." : "Vise une construction à copier."); return; }
                var info = BuildingDatabase.Get(b.id);
                if (tool == Tool.Copy)
                {
                    if (info.hidden) HUD.Instance?.Toast($"{info.name} : il n'y en a qu'une seule !");
                    else Select(info, b.style);
                    return;
                }
                if (!CanMove(b, info, out var no)) { HUD.Instance?.Toast(no, 4f); return; }
                moving = b;
                selected = info;
                style = b.style;
                Fade(b, 0.3f);
                RefreshPanels();
                return;
            }

            if (!valid) { HUD.Instance?.Toast(why ?? "Impossible de construire ici."); return; }
            if (moving != null) { FinishMove(); return; }
            if (selected.id == BuildingId.Bonhomme && Life.LifeManager.CurrentSeason != Life.Season.Hiver)
            {
                HUD.Instance?.Toast("Pas de neige, pas de bonhomme ! Reviens en hiver.");
                return;
            }
            if (!CanAfford(selected.cost))
            {
                HUD.Instance?.Toast("Il manque : " + MissingText(selected.cost));
                return;
            }

            PlaceNew(origin);
            if (Paintable(selected))
            {
                // Le clic reste enfoncé : on continue à tracer
                if (useMouse && Mouse.current != null && Mouse.current.leftButton.isPressed) { stroke = true; strokeFrom = origin; return; }
            }
            else HUD.Instance?.Toast($"{selected.name} : c'est construit !");
            BuilderGoals.Check();
        }

        struct Step { public PlacedBuilding b; public int replaced, replacedStyle; }
        readonly List<Step> history = new List<Step>();

        void PlaceNew(Vector2Int o)
        {
            Pay(selected.cost);
            var step = new Step { replaced = -1 };
            if (occupied.TryGetValue(o, out var old) && old != null && Replaces(selected.id, old.id))
            {
                step.replaced = (int)old.id;
                step.replacedStyle = old.style;
                Remove(old);
            }
            step.b = Place(selected, o, false, style);
            Remember(selected.id);
            history.Add(step);
            if (history.Count > 40) history.RemoveAt(0);
            Celebrate(step.b, selected);
            if (!selected.walkable) Villagers.VillageNews.Built(selected.id);
            Plus.Town.Built(selected, o);
            if (Plus.Roles.Is(Plus.Role.Batisseur))
                foreach (var c in selected.cost) if (c.amount >= 4) Plus.P.Give(c.item, c.amount / 4);
        }

        /// <summary>Petit rebond, poussière et coups de marteau.</summary>
        void Celebrate(PlacedBuilding b, BuildingInfo info)
        {
            Audio.AudioManager.Play(Audio.Sfx.Build);
            if (!info.walkable && info.id != BuildingId.Ruisseau) b.gameObject.AddComponent<Decor.PopIn>();
            var at = new Vector2(b.origin.x + info.size.x / 2f, b.origin.y + 0.2f);
            Sparkles.Burst(at, Sparkles.Dust, Paintable(info) ? 4 : 8 + info.size.x * 4, 1.6f + info.size.x * 0.5f, 0.5f, 3f, 0.14f);
        }

        /// <summary>Défait la dernière pose, et rend tout ce qu'elle a coûté.</summary>
        public void Undo()
        {
            while (history.Count > 0 && history[history.Count - 1].b == null) history.RemoveAt(history.Count - 1);
            if (history.Count == 0) { HUD.Instance?.Toast("Rien à annuler."); return; }
            var step = history[history.Count - 1];
            var info = BuildingDatabase.Get(step.b.id);
            if (!CanRemove(step.b, info, out var no)) { HUD.Instance?.Toast(no, 4f); return; }
            history.RemoveAt(history.Count - 1);
            var o = step.b.origin;
            if (step.b == moving) SetTool(Tool.Move);
            Remove(step.b);
            bool builder = Plus.Roles.Is(Plus.Role.Batisseur); // le bâtisseur avait déjà reçu un quart en posant
            foreach (var c in info.cost) Plus.P.Give(c.item, builder && c.amount >= 4 ? c.amount - c.amount / 4 : c.amount);
            if (step.replaced >= 0) Place(BuildingDatabase.Get((BuildingId)step.replaced), o, true, step.replacedStyle);
            Audio.AudioManager.Play(Audio.Sfx.Pickup);
            HUD.Instance?.Toast($"Annulé : {info.name}. Tout t'est rendu.");
        }

        // ------------------------------------------------------------------ Déplacer

        static bool IsStory(PlacedBuilding b)
        {
            foreach (var s in Story.StoryWorld.Sites) if (s.origin == b.origin && s.result == b.id) return true;
            return false;
        }

        bool CanMove(PlacedBuilding b, BuildingInfo info, out string no)
        {
            no = null;
            if (info.hidden || IsStory(b)) no = $"{info.name} fait partie de l'histoire du village : sa place est ici.";
            else if (Network.NetSession.Active) no = "On ne peut pas encore déplacer en coop.";
            return no == null;
        }

        void FinishMove()
        {
            var b = moving;
            var info = selected;
            var from = b.origin;
            int look = style;
            moving = null;
            Fade(b, 1f);

            // Ce qu'elle contient la suit : culture, meubles, habitant
            var plot = b.GetComponent<Farming.CropPlot>();
            int crop = plot != null ? plot.CropIndex : -1, growth = plot != null ? plot.Growth : 0;
            bool watered = plot != null && plot.Watered;
            var inside = new List<(BuildingId id, Vector2Int at, int style)>();
            var room = info.Enterable ? Interiors.InteriorManager.RoomOf(b) : null;
            if (room != null)
                foreach (var f in Interiors.InteriorManager.FurnitureIn(room))
                {
                    inside.Add((f.id, f.origin - new Vector2Int(room.floor.x, room.floor.y), f.style));
                    Remove(f);
                }

            int step = history.FindIndex(h => h.b == b);
            Remove(b);
            var now = Place(info, origin, true, look);
            if (step >= 0) { var s = history[step]; s.b = now; s.replaced = -1; history[step] = s; }
            if (plot != null) now.GetComponent<Farming.CropPlot>().RestoreState(crop, growth, watered);
            var newRoom = info.Enterable ? Interiors.InteriorManager.RoomOf(now) : null;
            if (newRoom != null)
                foreach (var f in inside) Place(BuildingDatabase.Get(f.id), f.at + new Vector2Int(newRoom.floor.x, newRoom.floor.y), true, f.style);
            if (info.house) Villagers.VillageManager.Instance?.MoveHome(from, origin);

            Celebrate(now, info);
            SetTool(Tool.Move);
            HUD.Instance?.Toast($"{info.name} : c'est déplacé !");
        }

        // ------------------------------------------------------------------ Poser et retirer

        /// <summary>Appelé à chaque bâtiment posé (true = recréé depuis une sauvegarde, réparé ou déplacé).</summary>
        public event System.Action<PlacedBuilding, bool> BuildingPlaced;

        readonly List<PlacedBuilding> placed = new List<PlacedBuilding>();
        public IReadOnlyList<PlacedBuilding> Buildings => placed;

        PlacedBuilding Place(BuildingInfo info, Vector2Int o, bool fromSave, int look = 0)
        {
            var b = BuildingFactory.Spawn(info, o, buildingsRoot, look);
            for (int x = 0; x < info.size.x; x++)
                for (int y = 0; y < info.size.y; y++)
                    occupied[new Vector2Int(o.x + x, o.y + y)] = b;
            placed.Add(b);
            if (BuildArt.Group(info.id) > 0) LinkAround(o);
            BuildingPlaced?.Invoke(b, fromSave);
            return b;
        }

        /// <summary>Recrée un bâtiment sauvegardé ou posé par un autre joueur (sans payer).</summary>
        public PlacedBuilding Restore(BuildingId id, Vector2Int o, int look = 0) => Place(BuildingDatabase.Get(id), o, true, look);

        /// <summary>Un ami a posé quelque chose : il peut remplacer une case (passerelle sur un ruisseau…).</summary>
        public PlacedBuilding PlaceFromFriend(BuildingId id, Vector2Int o, int look)
        {
            if (occupied.TryGetValue(o, out var old) && old != null && Replaces(id, old.id)) Remove(old);
            return IsFree(id, o) ? Restore(id, o, look) : null;
        }

        // Les voisins de la même famille se rejoignent
        static readonly (int x, int y, int bit)[] around =
        {
            (0, 1, BuildArt.N), (1, 0, BuildArt.E), (0, -1, BuildArt.S), (-1, 0, BuildArt.W),
            (1, 1, BuildArt.NE), (1, -1, BuildArt.SE), (-1, -1, BuildArt.SW), (-1, 1, BuildArt.NW),
        };

        int MaskAt(BuildingId id, Vector2Int o)
        {
            int g = BuildArt.Group(id), mask = 0;
            foreach (var (x, y, bit) in around)
                if (occupied.TryGetValue(new Vector2Int(o.x + x, o.y + y), out var b) && b != null && BuildArt.Group(b.id) == g) mask |= bit;
            return mask;
        }

        void LinkAround(Vector2Int o)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (occupied.TryGetValue(new Vector2Int(o.x + x, o.y + y), out var b) && b != null && BuildArt.Group(b.id) > 0)
                        BuildingFactory.Link(b, MaskAt(b.id, b.origin));
        }

        /// <summary>Ce qu'on peut poser par-dessus autre chose.</summary>
        static bool Replaces(BuildingId now, BuildingId old) =>
            (now == BuildingId.Passerelle && old == BuildingId.Ruisseau) || (now == BuildingId.Portail && old == BuildingId.Cloture)
            || (now == BuildingId.Dalles && old == BuildingId.Chemin) || (now == BuildingId.Chemin && old == BuildingId.Dalles);

        /// <summary>Les cases sont-elles libres (aucun bâtiment) ?</summary>
        public bool IsFree(BuildingId id, Vector2Int o)
        {
            var info = BuildingDatabase.Get(id);
            for (int x = 0; x < info.size.x; x++)
                for (int y = 0; y < info.size.y; y++)
                    if (occupied.ContainsKey(new Vector2Int(o.x + x, o.y + y))) return false;
            return true;
        }

        /// <summary>Le bâtiment posé à cette origine (ou null).</summary>
        public PlacedBuilding At(Vector2Int o)
        {
            foreach (var b in placed)
                if (b != null && b.origin == o) return b;
            return null;
        }

        bool CanRemove(PlacedBuilding b, BuildingInfo info, out string no)
        {
            no = null;
            var plot = b.GetComponent<Farming.CropPlot>();
            if (info.hidden) no = $"{info.name} fait partie de l'histoire du village : on la garde !";
            else if (Network.NetSession.Active) no = "On ne peut pas encore démolir en coop.";
            else if (info.Enterable && Interiors.InteriorManager.FurnitureIn(Interiors.InteriorManager.RoomOf(b)).Count > 0)
                no = "Il y a des meubles dedans : démonte-les d'abord (entre, puis Construire → Démolir).";
            else if (info.house && Villagers.VillageManager.Instance != null && Villagers.VillageManager.Instance.IsInhabited(b.origin)) no = "Quelqu'un habite dans cette maison !";
            else if (plot != null && !plot.IsEmpty) no = "Récolte d'abord ce qui pousse sur cette parcelle.";
            return no == null;
        }

        void TryRemove()
        {
            var b = Aimed();
            if (b == null) { HUD.Instance?.Toast("Vise une construction pour la démolir."); return; }
            var info = BuildingDatabase.Get(b.id);
            if (!CanRemove(b, info, out var no)) { HUD.Instance?.Toast(no, 4f); return; }

            // On rend la moitié des matériaux (au moins 1)
            var refund = new List<string>();
            foreach (var c in info.cost)
            {
                int n = Mathf.Max(1, c.amount / 2);
                Plus.P.Give(c.item, n);
                refund.Add($"{n} {ItemDatabase.Name(c.item)}");
            }
            Sparkles.Burst(new Vector2(b.origin.x + info.size.x / 2f, b.origin.y + 0.4f), Sparkles.Dust, 8 + info.size.x * 5, 3f, 0.6f, 6f, 0.15f);
            Remove(b);
            Audio.AudioManager.Play(Audio.Sfx.Chop);
            HUD.Instance?.Toast($"{info.name} : c'est démoli. Récupéré : {string.Join(", ", refund)}");
        }

        public event System.Action<PlacedBuilding> BuildingRemoved;

        public void Remove(PlacedBuilding b)
        {
            if (b == null) return;
            var info = BuildingDatabase.Get(b.id);
            for (int x = 0; x < info.size.x; x++)
                for (int y = 0; y < info.size.y; y++)
                {
                    var cell = new Vector2Int(b.origin.x + x, b.origin.y + y);
                    if (occupied.TryGetValue(cell, out var o) && o == b) occupied.Remove(cell);
                }
            placed.Remove(b);
            if (BuildArt.Group(b.id) > 0) LinkAround(b.origin);
            BuildingRemoved?.Invoke(b);
            foreach (var c in b.GetComponentsInChildren<Collider2D>()) c.enabled = false; // la place est libre tout de suite
            Destroy(b.gameObject);
        }

        bool CanPlace(BuildingInfo b, Vector2Int o, out string no)
        {
            no = null;
            if (b.Furniture)
            {
                // Les meubles : seulement sur le sol d'une pièce
                if (!Interiors.InteriorManager.CanFurnish(o, b.size)) { no = "Les meubles se posent sur le sol d'une pièce."; return false; }
            }
            else
            {
                float half = VillageGame.Instance.mapHalfSize;
                if (o.x < -half || o.y < -half || o.x + b.size.x > half || o.y + b.size.y > half) { no = "C'est hors du village."; return false; }
                // Les limites du village, qui reculent à chaque rang (voir Plus/Town)
                if (!Network.NetSession.IsClientOnly && !Plus.Town.Inside(o, b.size) && !(moving != null && moving.origin == o)) { no = Plus.Town.OutsideText; return false; }
                if (Plus.Town.Unique(b.id) && moving == null && Plus.Town.Count(b.id) > 0) { no = $"{b.name} : il n'y en a qu'un dans tout le village."; return false; }
            }

            for (int x = 0; x < b.size.x; x++)
                for (int y = 0; y < b.size.y; y++)
                    if (occupied.TryGetValue(new Vector2Int(o.x + x, o.y + y), out var there) && there != null && there != moving && !Replaces(b.id, there.id))
                    {
                        no = $"Il y a déjà quelque chose ici ({BuildingDatabase.Get(there.id).name}).";
                        return false;
                    }

            // Rien de solide sur l'emplacement (arbres, rochers, joueur…)
            var center = new Vector2(o.x + b.size.x / 2f, o.y + b.size.y / 2f);
            int n = Physics2D.OverlapBox(center, (Vector2)b.size - new Vector2(0.15f, 0.15f), 0f, ContactFilter2D.noFilter, overlap);
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i];
                if (c.isTrigger || c.GetComponentInParent<Decor.DecorItem>() != null) continue; // le décor s'efface tout seul
                var other = c.GetComponentInParent<PlacedBuilding>();
                if (other != null && (other == moving || Replaces(b.id, other.id))) continue;
                if (b.walkable && c.attachedRigidbody != null) continue; // on peut paver sous les pieds de quelqu'un
                no = c.GetComponentInParent<Harvestable>() != null ? "Un arbre ou un rocher gêne : dégage la place d'abord."
                    : c.GetComponentInParent<PlayerInteractor>() != null ? "Tu es dans le passage ! Recule un peu." : "Quelque chose gêne ici.";
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ Le catalogue
        // Une grande fenêtre : les onglets à gauche (avec Récents, et Fabriquer qui ouvre l'établi), les constructions en cases
        // au milieu, et à droite la fiche de celle qu'on regarde : ce qu'elle apporte, ce qu'elle coûte, pourquoi elle est fermée.
        // Souris : survoler montre la fiche, cliquer construit. Au doigt : un appui montre la fiche, un deuxième construit.

        static readonly BuildCategory[] TabOrder = { BuildCategory.Village, BuildCategory.Maisons, BuildCategory.Nature, BuildCategory.Deco, BuildCategory.Loisirs, BuildCategory.Ferme, BuildCategory.Meubles };
        static readonly string[] TabNames = { "Village", "Maisons", "Nature", "Déco", "Loisirs", "Ferme", "Meubles" };
        const int Columns = 4, Rows = 3, PerPage = Columns * Rows, MaxRecent = 12;
        const float EntryW = 186f, EntryH = 196f, Gap = 10f, WinW = 1640f, WinH = 900f;
        const float TabX = 36f, GridX = 300f, CardX = 1098f, Top = -140f;
        static readonly Color TileColor = new Color(0.2f, 0.16f, 0.25f, 1f), TileChosen = new Color(0.45f, 0.3f, 0.26f, 1f),
            TabOn = new Color(0.86f, 0.55f, 0.32f), TabOff = new Color(0.42f, 0.3f, 0.3f), Green = new Color(0.36f, 0.62f, 0.34f), Grey = new Color(0.4f, 0.36f, 0.4f);

        int page;
        bool recents, onlyPossible;
        Button prevPage, nextPage, filterButton;
        Text pageText, beautyText, infoText, goalsText, filterText;
        BuildCategory tab = BuildCategory.Village;
        RectTransform gridRect, recentTab;
        readonly List<(BuildCategory cat, RectTransform rt, Image img)> tabButtons = new List<(BuildCategory, RectTransform, Image)>();
        Image recentImg;
        class Entry { public BuildingInfo info; public Image card, icon, mark; public Text cost, badge; }
        readonly List<Entry> entries = new List<Entry>();

        // La fiche de droite
        BuildingInfo focus;
        RectTransform sheet, sheetIcon;
        Text sheetTags, sheetLock;
        Button sheetBuild;
        readonly List<(Cost cost, Text text)> sheetCosts = new List<(Cost, Text)>();

        GameObject menu;
        Image catalogue, bar, barIcon;
        Text barTitle, barText;
        Button flipButton, colourButton;

        static Vector2 TL => new Vector2(0f, 1f);

        void BuildMenu()
        {
            var canvas = UIFactory.CreateCanvas("Menu construction", 20);
            canvas.transform.SetParent(transform, false);
            menu = canvas.gameObject;
            Vector2 mid = new Vector2(0.5f, 0.5f), topRight = new Vector2(1f, 1f), bottom = new Vector2(0.5f, 0f), left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f);

            catalogue = UIFactory.Panel(canvas.transform, "Catalogue", UIFactory.PanelColor);
            catalogue.rectTransform.Place(mid, mid, new Vector2(0f, 10f), new Vector2(WinW, WinH));
            var panel = catalogue.transform;

            // En-tête : le titre, l'état du village, les outils et les défis
            UIFactory.Icon(panel, "Marteau", UIArt.Icon("construire")).rectTransform.Place(TL, TL, new Vector2(34f, -24f), new Vector2(72f, 72f));
            var title = UIFactory.Label(panel, "Construction", 46, TextAnchor.MiddleLeft).AsTitle();
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(TL, TL, new Vector2(122f, -22f), new Vector2(460f, 60f));
            beautyText = UIFactory.Label(panel, "", 21, TextAnchor.MiddleLeft);
            beautyText.color = UIFactory.Gold;
            beautyText.horizontalOverflow = HorizontalWrapMode.Overflow;
            beautyText.rectTransform.Place(TL, TL, new Vector2(124f, -84f), new Vector2(500f, 32f));

            string[] names = { "Déplacer", "Copier", "Démolir", "Annuler (U)" };
            System.Action[] acts = { () => SetTool(Tool.Move), () => SetTool(Tool.Copy), () => SetTool(Tool.Remove), Undo };
            for (int i = 0; i < names.Length; i++)
                UIFactory.MakeButton(panel, names[i], acts[i], 23).GetComponent<RectTransform>().Place(TL, TL, new Vector2(640f + i * 160f, -30f), new Vector2(150f, 58f));
            var goals = UIFactory.MakeButton(panel, "Défis", BuilderGoals.Show, 23);
            goals.GetComponent<RectTransform>().Place(TL, TL, new Vector2(1280f, -30f), new Vector2(230f, 58f));
            goalsText = goals.GetComponentInChildren<Text>();
            UIFactory.MakeButton(panel, "X", Close, 32).GetComponent<RectTransform>().Place(topRight, topRight, new Vector2(-30f, -30f), new Vector2(70f, 70f));

            // Les onglets, à gauche
            recentTab = TabButton(panel, "Récents", UIArt.Icon("journal"), () => { page = 0; ShowRecents(); }, out recentImg);
            for (int i = 0; i < TabOrder.Length; i++)
            {
                var cat = TabOrder[i];
                BuildingInfo first = null;
                foreach (var info in BuildingDatabase.All) if (!info.hidden && info.category == cat) { first = info; break; }
                var rt = TabButton(panel, TabNames[i], first != null ? GameArt.Building(first.id) : null, () => { page = 0; ShowTab(cat); }, out var img);
                tabButtons.Add((cat, rt, img));
            }
            // Fabriquer : l'établi fait partie de la construction
            var craft = TabButton(panel, "Fabriquer (O)", UIArt.Icon("fabriquer"), () =>
            {
                var who = player != null ? player : Plus.P.Player;
                Close();
                Life.Workbench.Open(who);
            }, out var craftImg);
            craft.anchoredPosition = new Vector2(TabX, Top - 8 * 78f - 12f);
            craftImg.color = new Color(0.34f, 0.46f, 0.62f);

            // Au-dessus des cases : le filtre et les pages
            filterButton = UIFactory.MakeButton(panel, "Tout voir", () => { onlyPossible = !onlyPossible; page = 0; Reshow(); }, 21);
            filterButton.GetComponent<RectTransform>().Place(TL, TL, new Vector2(GridX, Top), new Vector2(300f, 52f));
            filterText = filterButton.GetComponentInChildren<Text>();
            prevPage = UIFactory.MakeButton(panel, "◀", () => { page--; Reshow(); }, 26);
            prevPage.GetComponent<RectTransform>().Place(TL, TL, new Vector2(GridX + 774f - 210f, Top), new Vector2(64f, 52f));
            pageText = UIFactory.Label(panel, "", 22);
            pageText.rectTransform.Place(TL, TL, new Vector2(GridX + 774f - 142f, Top), new Vector2(76f, 52f));
            nextPage = UIFactory.MakeButton(panel, "▶", () => { page++; Reshow(); }, 26);
            nextPage.GetComponent<RectTransform>().Place(TL, TL, new Vector2(GridX + 774f - 64f, Top), new Vector2(64f, 52f));

            gridRect = UIFactory.Rect("Grille", panel);
            gridRect.Place(TL, TL, new Vector2(GridX, Top - 64f), new Vector2(Columns * EntryW + (Columns - 1) * Gap, Rows * EntryH + (Rows - 1) * Gap));

            // Une ligne d'aide sous les cases
            infoText = UIFactory.Label(panel, "", 19);
            infoText.color = new Color(0.86f, 0.8f, 0.9f);
            infoText.rectTransform.Place(TL, TL, new Vector2(GridX, Top - 64f - Rows * EntryH - (Rows - 1) * Gap - 8f), new Vector2(774f, 56f));

            // La petite barre, quand on a un outil en main
            bar = UIFactory.Panel(canvas.transform, "Barre de construction", UIFactory.PanelColor);
            bar.rectTransform.Place(bottom, bottom, new Vector2(0f, 170f), new Vector2(1320f, 128f));
            var b2 = bar.transform;
            barIcon = UIFactory.Icon(b2, "Image", null);
            barIcon.rectTransform.Place(left, left, new Vector2(34f, 0f), new Vector2(84f, 84f));
            barTitle = UIFactory.Label(b2, "", 27, TextAnchor.LowerLeft);
            barTitle.color = UIFactory.AccentColor;
            barTitle.rectTransform.Place(left, new Vector2(0f, 0f), new Vector2(134f, 4f), new Vector2(500f, 38f));
            barText = UIFactory.Label(b2, "", 21, TextAnchor.UpperLeft);
            barText.rectTransform.Place(left, new Vector2(0f, 1f), new Vector2(134f, 0f), new Vector2(520f, 44f));
            flipButton = UIFactory.MakeButton(b2, "Retourner (R)", Flip, 21);
            flipButton.GetComponent<RectTransform>().Place(right, right, new Vector2(-506f, 0f), new Vector2(146f, 66f));
            colourButton = UIFactory.MakeButton(b2, "Couleur (C)", NextColour, 21);
            colourButton.GetComponent<RectTransform>().Place(right, right, new Vector2(-352f, 0f), new Vector2(146f, 66f));
            UIFactory.MakeButton(b2, "Annuler (U)", Undo, 21).GetComponent<RectTransform>().Place(right, right, new Vector2(-198f, 0f), new Vector2(146f, 66f));
            UIFactory.MakeButton(b2, "Catalogue", () => SetTool(Tool.None), 21).GetComponent<RectTransform>().Place(right, right, new Vector2(-34f, 0f), new Vector2(156f, 66f));

            ShowTab(BuildCategory.Village);
            RefreshPanels();
        }

        RectTransform TabButton(Transform panel, string label, Sprite icon, System.Action click, out Image img)
        {
            var b = UIFactory.MakeButton(panel, null, click, 22, "Onglet " + label);
            img = b.GetComponent<Image>();
            var rt = img.rectTransform.Place(TL, TL, new Vector2(TabX, Top), new Vector2(244f, 70f));
            UIFactory.Icon(b.transform, "Image", icon).rectTransform.Place(left2, left2, new Vector2(12f, 0f), new Vector2(50f, 50f));
            var t = UIFactory.Label(b.transform, label, 23, TextAnchor.MiddleLeft);
            t.rectTransform.Stretch(4f);
            t.rectTransform.offsetMin = new Vector2(72f, 4f);
            return rt;
        }
        static Vector2 left2 => new Vector2(0f, 0.5f);

        /// <summary>Le catalogue quand on choisit, la petite barre quand on construit (on voit mieux le village).</summary>
        void RefreshPanels()
        {
            catalogue.gameObject.SetActive(tool == Tool.None);
            bar.gameObject.SetActive(tool != Tool.None);
            if (tool == Tool.None) return;
            barIcon.enabled = selected != null;
            barIcon.sprite = selected != null ? BuildingFactory.SpriteFor(selected, style) : null;
            var colours = selected != null ? BuildArt.Colours(selected.id) : null;
            flipButton.gameObject.SetActive(selected != null && BuildArt.Group(selected.id) == 0);
            colourButton.gameObject.SetActive(colours != null);
            if (selected != null)
            {
                barTitle.text = selected.name + (colours != null ? $"  ·  {colours[Mathf.Min(style % 10, colours.Length - 1)]}" : "");
                barText.text = moving != null ? "Clique à sa nouvelle place (gratuit)." : "";
                return;
            }
            barTitle.text = tool == Tool.Move ? "Déplacer" : tool == Tool.Copy ? "Copier" : "Démolir";
            barText.text = tool == Tool.Move ? "Clique sur une construction. Une maison garde ses meubles et son habitant."
                : tool == Tool.Copy ? "Clique sur une construction pour en poser une pareille." : "Clique sur une construction : la moitié des matériaux revient.";
        }

        void Reshow() { if (recents) ShowRecents(); else ShowTab(tab); }

        void ShowTab(BuildCategory cat)
        {
            tab = cat;
            recents = false;
            var list = new List<BuildingInfo>();
            foreach (var info in BuildingDatabase.All)
                if (!info.hidden && info.category == cat) list.Add(info);
            Fill(list, cat == BuildCategory.Meubles);
        }

        /// <summary>Les dernières constructions posées (meubles dedans, le reste dehors).</summary>
        void ShowRecents()
        {
            recents = true;
            bool inside = Interiors.InteriorManager.Inside;
            var list = new List<BuildingInfo>();
            var s = Plus.P.S;
            if (s != null && s.buildRecent != null)
                foreach (int id in s.buildRecent)
                {
                    var info = BuildingDatabase.Get((BuildingId)id);
                    if (info != null && !info.hidden && info.Furniture == inside) list.Add(info);
                }
            Fill(list, inside);
        }

        /// <summary>Ce qu'on peut poser tout de suite : débloqué, payable, et pas déjà unique au village.</summary>
        bool Possible(BuildingInfo info) => Unlocked(info) && CanAfford(info.cost) && !(Plus.Town.Unique(info.id) && Plus.Town.Count(info.id) > 0);

        void Fill(List<BuildingInfo> all, bool furnishing)
        {
            foreach (Transform child in gridRect) Destroy(child.gameObject);
            entries.Clear();

            // Le filtre, puis ce qui est ouvert d'abord (le reste garde son ordre)
            var open = new List<BuildingInfo>();
            var shut = new List<BuildingInfo>();
            foreach (var info in all)
            {
                if (onlyPossible && !Possible(info)) continue;
                (Unlocked(info) ? open : shut).Add(info);
            }
            open.AddRange(shut);
            var list = open;

            int pages = Mathf.Max(1, (list.Count + PerPage - 1) / PerPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            prevPage.gameObject.SetActive(pages > 1);
            nextPage.gameObject.SetActive(pages > 1);
            pageText.text = pages > 1 ? $"{page + 1}/{pages}" : "";
            prevPage.interactable = page > 0;
            nextPage.interactable = page < pages - 1;
            filterText.text = onlyPossible ? "Seulement les possibles ✓" : "Tout voir";
            filterButton.GetComponent<Image>().color = onlyPossible ? Green : UIFactory.ButtonColor;

            for (int k = page * PerPage; k < list.Count && k < (page + 1) * PerPage; k++)
            {
                var info = list[k];
                int i = k - page * PerPage, col = i % Columns, row = i / Columns;
                var btn = UIFactory.MakeButton(gridRect, null, () => Tap(info), 22, info.name);
                var card = btn.GetComponent<Image>().Skin(UIArt.Soft(), TileColor);
                card.rectTransform.Place(TL, TL, new Vector2(col * (EntryW + Gap), -row * (EntryH + Gap)), new Vector2(EntryW, EntryH));
                btn.gameObject.AddComponent<HoverInfo>().over = () => { if (HUD.Instance == null || !HUD.Instance.Touch) Focus(info); }; // au doigt, l'appui fait aussi « survoler »

                var e = new Entry { info = info, card = card };
                e.icon = UIFactory.Icon(btn.transform, "Image", GameArt.Building(info.id));
                e.icon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(132f, 92f));
                var name = UIFactory.Label(btn.transform, info.name, 19);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 13;
                name.resizeTextMaxSize = 19;
                name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(EntryW - 10f, 40f));
                e.cost = UIFactory.Label(btn.transform, "", 15);
                e.cost.resizeTextForBestFit = true;
                e.cost.resizeTextMinSize = 11;
                e.cost.resizeTextMaxSize = 15;
                e.cost.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(EntryW - 10f, 42f));
                e.mark = UIFactory.Panel(btn.transform, "Possible", new Color(0.66f, 0.91f, 0.6f));
                e.mark.sprite = UIArt.Round();
                e.mark.raycastTarget = false;
                e.mark.rectTransform.Place(TL, TL, new Vector2(12f, -12f), new Vector2(16f, 16f));
                e.badge = UIFactory.Label(btn.transform, "", 15, TextAnchor.UpperRight);
                e.badge.rectTransform.Place(Vector2.one, Vector2.one, new Vector2(-10f, -8f), new Vector2(120f, 26f));
                entries.Add(e);
            }

            // Les onglets : à l'intérieur, Récents et Meubles ; dehors, tout le reste
            int slot = 1;
            recentTab.anchoredPosition = new Vector2(TabX, Top);
            recentImg.color = recents ? TabOn : TabOff;
            foreach (var (cat, rt, img) in tabButtons)
            {
                bool shown = furnishing == (cat == BuildCategory.Meubles);
                rt.gameObject.SetActive(shown);
                if (shown) rt.anchoredPosition = new Vector2(TabX, Top - slot++ * 78f);
                img.color = !recents && cat == tab ? TabOn : TabOff;
            }

            infoText.text = list.Count == 0
                ? (recents ? "Rien encore : ce que tu poses apparaîtra ici." : "Rien de possible ici pour l'instant. Touche « Tout voir » pour voir ce qu'il manque.")
                : furnishing ? "Survole un meuble pour voir sa fiche, clique pour le poser dans la pièce. Au doigt : un appui pour voir, un deuxième pour poser."
                : "Survole pour voir la fiche, clique pour construire. Au doigt : un appui pour voir, un deuxième pour construire. Les matériaux du coffre comptent aussi.";

            // La fiche garde ce qu'on regardait s'il est encore là, sinon la première case
            BuildingInfo keep = null;
            foreach (var e in entries) if (e.info == focus) keep = focus;
            nextCosts = 0f;
            Focus(keep ?? (entries.Count > 0 ? entries[0].info : null), true);
        }

        /// <summary>Un appui sur une case : la première fois on regarde, la deuxième on la prend en main.</summary>
        void Tap(BuildingInfo info)
        {
            if (focus == info) Select(info);
            else Focus(info);
        }

        /// <summary>Remplit la fiche de droite.</summary>
        void Focus(BuildingInfo info, bool force = false)
        {
            if (info == focus && !force && sheet != null) return;
            focus = info;
            sheetCosts.Clear();
            if (sheet != null) Destroy(sheet.gameObject);
            sheet = null;
            sheetIcon = null;
            if (info == null) return;
            Seen(info.id);

            var card = UIFactory.Card(catalogue.transform, "Fiche", new Color(0.15f, 0.11f, 0.19f, 1f));
            sheet = card.rectTransform;
            sheet.Place(TL, TL, new Vector2(CardX, Top), new Vector2(506f, 732f));
            Vector2 top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f);

            var slot = UIFactory.Panel(sheet, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
            slot.raycastTarget = false;
            slot.rectTransform.Place(top, top, new Vector2(0f, -18f), new Vector2(240f, 190f));
            sheetIcon = UIFactory.Icon(slot.transform, "Image", GameArt.Building(info.id)).rectTransform;
            sheetIcon.Stretch(18f);

            var name = UIFactory.Label(sheet, info.name, 32);
            name.fontStyle = FontStyle.Bold;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 20;
            name.resizeTextMaxSize = 32;
            name.rectTransform.Place(top, top, new Vector2(0f, -216f), new Vector2(470f, 44f));
            sheetTags = UIFactory.Label(sheet, "", 19);
            sheetTags.color = UIFactory.Gold;
            sheetTags.rectTransform.Place(top, top, new Vector2(0f, -262f), new Vector2(470f, 28f));
            var about = UIFactory.Label(sheet, info.description ?? "", 21);
            about.color = new Color(0.86f, 0.8f, 0.9f);
            about.resizeTextForBestFit = true;
            about.resizeTextMinSize = 15;
            about.resizeTextMaxSize = 21;
            about.rectTransform.Place(top, top, new Vector2(0f, -294f), new Vector2(470f, 82f));
            var stats = UIFactory.Label(sheet, Stats(info), 19);
            stats.color = new Color(0.72f, 0.86f, 1f);
            stats.rectTransform.Place(top, top, new Vector2(0f, -380f), new Vector2(470f, 30f));

            int n = Mathf.Min(info.cost != null ? info.cost.Length : 0, 4);
            for (int i = 0; i < n; i++)
            {
                var c = info.cost[i];
                var row = UIFactory.Card(sheet, "Coût", new Color(0.25f, 0.19f, 0.3f, 1f));
                row.raycastTarget = false;
                row.rectTransform.Place(top, top, new Vector2(0f, -420f - i * 60f), new Vector2(470f, 54f));
                UIFactory.Icon(row.transform, "Matière", ItemDatabase.Icon(c.item)).rectTransform.Place(left2, left2, new Vector2(12f, 0f), new Vector2(40f, 40f));
                var what = UIFactory.Label(row.transform, ItemDatabase.Name(c.item), 22, TextAnchor.MiddleLeft);
                what.rectTransform.Stretch(4f);
                what.rectTransform.offsetMin = new Vector2(64f, 2f);
                var have = UIFactory.Label(row.transform, "", 24, TextAnchor.MiddleRight);
                have.rectTransform.Stretch(4f);
                have.rectTransform.offsetMax = new Vector2(-16f, -2f);
                sheetCosts.Add((c, have));
            }
            if (n == 0)
            {
                var free = UIFactory.Label(sheet, "Gratuit !", 24);
                free.color = new Color(0.66f, 0.91f, 0.6f);
                free.rectTransform.Place(top, top, new Vector2(0f, -420f), new Vector2(470f, 54f));
            }

            sheetLock = UIFactory.Label(sheet, "", 19);
            sheetLock.rectTransform.Place(bottom, bottom, new Vector2(0f, 110f), new Vector2(470f, 46f));
            sheetBuild = UIFactory.MakeButton(sheet, info.Furniture ? "Poser" : "Construire", () => Select(focus), 32);
            sheetBuild.GetComponent<RectTransform>().Place(bottom, bottom, new Vector2(0f, 22f), new Vector2(400f, 82f));
            nextCosts = 0f;
        }

        /// <summary>« 2×2 · Beauté +5 · 3 couleurs · Un habitant peut y vivre »</summary>
        static string Stats(BuildingInfo info)
        {
            var parts = new List<string> { $"Taille {info.size.x}×{info.size.y}" };
            if (info.comfort > 0) parts.Add($"Confort +{info.comfort}");
            if (info.beauty > 0) parts.Add($"Beauté +{info.beauty}");
            var colours = BuildArt.Colours(info.id);
            if (colours != null) parts.Add($"{colours.Length} couleurs");
            if (info.house) parts.Add("Un habitant peut y vivre");
            else if (info.Enterable) parts.Add("On peut y entrer");
            else if (info.walkable) parts.Add("On marche dessus");
            return string.Join("  ·  ", parts);
        }

        /// <summary>Pourquoi on ne peut pas (ou rien si c'est possible).</summary>
        string Blocked(BuildingInfo info)
        {
            if (!RankOk(info)) return $"Se débloque quand le village devient {Plus.Town.Names[Plus.Town.RankFor(info.id)].ToLower()} (Maison du conseil).";
            if (!Unlocked(info)) return $"Se débloque plus tard dans l'histoire : {Story.StoryManager.QuestTitle(info.unlockQuest)}.";
            if (Plus.Town.Unique(info.id) && Plus.Town.Count(info.id) > 0) return "Il n'y en a qu'un dans tout le village, et il est déjà construit.";
            if (!CanAfford(info.cost)) return "Il manque : " + MissingText(info.cost);
            return null;
        }

        // ------------------------------------------------------------------ Nouveautés et récents (gardés dans la sauvegarde)

        static bool IsSeen(BuildingId id) { var s = Plus.P.S; return s == null || s.buildSeen == null || s.buildSeen.Contains((int)id); }

        static void Seen(BuildingId id)
        {
            var s = Plus.P.S;
            if (s == null || s.buildSeen == null || s.buildSeen.Contains((int)id)) return;
            if (!Unlocked(BuildingDatabase.Get(id))) return; // une construction fermée reste « nouvelle » jusqu'à son ouverture
            s.buildSeen.Add((int)id);
        }

        /// <summary>La première fois : tout ce qui est déjà ouvert compte comme vu (seules les vraies nouveautés brillent).</summary>
        static void FirstLook()
        {
            var s = Plus.P.S;
            if (s == null || s.buildSeenInit) return;
            if (s.buildSeen == null) s.buildSeen = new List<int>();
            foreach (var info in BuildingDatabase.All)
                if (!info.hidden && Unlocked(info) && !s.buildSeen.Contains((int)info.id)) s.buildSeen.Add((int)info.id);
            s.buildSeenInit = true;
        }

        static void Remember(BuildingId id)
        {
            var s = Plus.P.S;
            if (s == null) return;
            if (s.buildRecent == null) s.buildRecent = new List<int>();
            s.buildRecent.Remove((int)id);
            s.buildRecent.Insert(0, (int)id);
            if (s.buildRecent.Count > MaxRecent) s.buildRecent.RemoveRange(MaxRecent, s.buildRecent.Count - MaxRecent);
        }

        /// <summary>« 12/20 Bois » : ce qu'on a (sac et coffre) sur ce qu'il faut.</summary>
        string CostLine(BuildingInfo info)
        {
            var parts = new List<string>();
            foreach (var c in info.cost)
            {
                int have = Have(c.item);
                parts.Add($"<color={(have >= c.amount ? "#b2ffb2" : "#ff9a9a")}>{Mathf.Min(have, 999)}/{c.amount} {ItemDatabase.Name(c.item)}</color>");
            }
            return string.Join("  ", parts);
        }

        float nextCosts;

        void RefreshCosts()
        {
            if (tool != Tool.None)
            {
                if (selected != null && moving == null) barText.text = CostLine(selected) + (Paintable(selected) ? "   (garde le clic pour tracer)" : "");
                return;
            }
            // La molette tourne les pages quand la souris est sur la fenêtre
            var mouse = Mouse.current;
            if (mouse != null && OverUI())
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel > 0.1f && prevPage.gameObject.activeSelf && prevPage.interactable) { page--; Reshow(); }
                else if (wheel < -0.1f && nextPage.gameObject.activeSelf && nextPage.interactable) { page++; Reshow(); }
            }
            // La fiche respire un peu
            if (sheetIcon != null) sheetIcon.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2.4f));

            if (Time.unscaledTime < nextCosts) return;
            nextCosts = Time.unscaledTime + 0.25f;
            foreach (var e in entries)
            {
                bool open = Unlocked(e.info);
                e.icon.color = open ? Color.white : new Color(0.15f, 0.15f, 0.2f, 0.8f);
                e.cost.text = open ? (e.info.cost.Length == 0 ? "<color=#b2ffb2>Gratuit</color>" : CostLine(e.info))
                    : !RankOk(e.info) ? $"<color=#c0b4cc>Rang : {Plus.Town.Names[Plus.Town.RankFor(e.info.id)]}</color>" : "<color=#c0b4cc>Plus tard dans l'histoire</color>";
                e.mark.enabled = Possible(e.info);
                e.card.color = e.info == focus ? TileChosen : TileColor;
                var fan = open ? Villagers.Wishes.WhoWants(e.info.id) : null;
                e.badge.text = fan != null ? "<color=#ff9ab8>♥ Souhait</color>" : open && !IsSeen(e.info.id) ? "<color=#ffd973>Nouveau !</color>"
                    : Plus.Town.Count(e.info.id) > 0 ? $"<color=#c8bcd0>x{Plus.Town.Count(e.info.id)}</color>" : "";
            }
            goalsText.text = "Défis " + BuilderGoals.Summary;
            var room = Interiors.InteriorManager.Current;
            beautyText.text = room != null ? $"Confort de la pièce : {Interiors.InteriorManager.Comfort(room)}"
                : $"{Plus.Town.RankName}  ·  Beauté {BuildingDatabase.Beauty(placed)}  ·  {placed.Count} constructions";

            // La fiche : ce qu'on a de chaque matière, les étiquettes, et pourquoi c'est fermé
            if (focus == null || sheet == null) return;
            foreach (var (cost, text) in sheetCosts)
            {
                int have = Have(cost.item);
                text.text = $"{Mathf.Min(have, 999)} / {cost.amount}";
                text.color = have >= cost.amount ? new Color(0.66f, 0.91f, 0.6f) : new Color(1f, 0.69f, 0.6f);
            }
            var tags = new List<string>();
            var who = Unlocked(focus) ? Villagers.Wishes.WhoWants(focus.id) : null;
            if (who != null) tags.Add($"♥ Souhait de {who.villagerName}");
            if (Unlocked(focus) && !IsSeen(focus.id)) tags.Add("Nouveau");
            if (Plus.Town.Unique(focus.id)) tags.Add("Unique");
            int built = Plus.Town.Count(focus.id);
            tags.Add(built > 0 ? $"Déjà {built} au village" : "Pas encore au village");
            sheetTags.text = string.Join("  ·  ", tags);
            string no = Blocked(focus);
            sheetLock.text = no == null ? "<color=#b2ffb2>Tout est prêt !</color>" : $"<color=#ff9a9a>{no}</color>";
            sheetBuild.GetComponent<Image>().color = no == null ? Green : Grey;
        }
    }

    /// <summary>Prévient quand la souris (ou la manette) passe sur un bouton.</summary>
    public class HoverInfo : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public System.Action over;
        public void OnPointerEnter(PointerEventData e) => over?.Invoke();
        public void OnSelect(BaseEventData e) => over?.Invoke();
    }
}
