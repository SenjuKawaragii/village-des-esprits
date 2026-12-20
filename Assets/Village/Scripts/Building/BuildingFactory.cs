using UnityEngine;
using Village.Farming;

namespace Village.Building
{
    /// <summary>Fabrique les bâtiments : sprite, collision, et leurs fonctions (culture, lumière, puits, forge…).</summary>
    public static class BuildingFactory
    {
        static readonly Color Warm = new Color(1f, 0.78f, 0.45f);

        /// <summary>L'image d'une construction, avec sa couleur.</summary>
        public static Sprite SpriteFor(BuildingInfo info, int style) => BuildArt.Colours(info.id) != null ? BuildArt.Building(info.id, style % 10) : GameArt.Building(info.id);

        /// <summary>Raccorde un chemin, une clôture, un ruisseau… à ses voisins (image et partie solide).</summary>
        public static void Link(PlacedBuilding b, int mask)
        {
            b.GetComponent<SpriteRenderer>().sprite = BuildArt.Tile(b.id, mask, b.Colour);
            var box = b.GetComponent<BoxCollider2D>();
            if (box == null || BuildingDatabase.Get(b.id).walkable) return;
            bool n = (mask & BuildArt.N) != 0, e = (mask & BuildArt.E) != 0, w = (mask & BuildArt.W) != 0;
            bool water = b.id == BuildingId.Ruisseau;
            float thin = water ? 0.8f : 0.5f, left = w ? 0.5f : thin / 2f, right = e ? 0.5f : thin / 2f, top = n ? 1f : water ? 0.9f : 0.5f;
            box.size = new Vector2(left + right, top);
            box.offset = new Vector2((right - left) / 2f, top / 2f);
        }

        public static PlacedBuilding Spawn(BuildingInfo info, Vector2Int origin, Transform parent, int style = 0)
        {
            var pos = new Vector3(origin.x + info.size.x / 2f, origin.y, 0f);
            var sr = VillageGame.Instance.CreateSprite(info.name, SpriteFor(info, style), pos, parent);
            var go = sr.gameObject;

            var pb = go.AddComponent<PlacedBuilding>();
            pb.id = info.id;
            pb.origin = origin;
            pb.style = style;
            sr.flipX = style >= 10;

            if (info.walkable) sr.sortingOrder = -60; // posé au sol : derrière les persos et le reste
            else if (info.house) AddSolid(go, new Vector2(info.size.x - 0.2f, info.size.y - 0.3f), new Vector2(0f, info.size.y / 2f));
            else if (info.size.y >= 2) AddSolid(go, new Vector2(info.size.x - 0.25f, info.size.y - 0.4f), new Vector2(0f, info.size.y / 2f));
            else AddSolid(go, new Vector2(Mathf.Max(0.6f, info.size.x - 0.3f), 0.45f), new Vector2(0f, 0.22f));

            // Une ombre au sol, et de la fumée au-dessus des cuisines
            if (!info.walkable && !info.Furniture && BuildArt.Group(info.id) == 0) Decor.VillageDecor.AddShadow(go.transform, info.size.x, info.size.y >= 2 ? 0.2f : 0.1f);
            if (info.house || info.id == BuildingId.Echoppe || info.id == BuildingId.Auberge)
                go.AddComponent<Decor.ChimneySmoke>().from = new Vector2(info.size.x * 0.22f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.7f : 2.5f);

            if (info.house)
            {
                // fenêtres éclairées la nuit
                NightLight.Create(go.transform, new Vector3(-0.75f, 0.85f, 0f), Warm, 1.6f, 0.8f);
                NightLight.Create(go.transform, new Vector3(0.75f, 0.85f, 0f), Warm, 1.6f, 0.8f);
            }

            if (info.Enterable)
            {
                // La porte : un petit déclencheur devant le bâtiment (Action = entrer)
                var door = new GameObject("Porte");
                door.transform.SetParent(go.transform, false);
                door.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                var dz = door.AddComponent<BoxCollider2D>();
                dz.isTrigger = true;
                dz.size = new Vector2(1f, 0.5f);
                door.AddComponent<Interiors.BuildingDoor>().building = pb;
            }

            switch (info.id)
            {
                case BuildingId.Parcelle:
                    sr.sortingOrder = -50; // posée au sol : toujours derrière le reste
                    var trigger = go.AddComponent<BoxCollider2D>();
                    trigger.isTrigger = true; // on peut marcher dessus
                    trigger.size = new Vector2(0.9f, 0.9f);
                    trigger.offset = new Vector2(0f, 0.5f);
                    go.AddComponent<CropPlot>();
                    break;

                case BuildingId.Cloture:
                    ReplaceSolid(go, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
                    break;

                case BuildingId.Lanterne:
                    ReplaceSolid(go, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.2f));
                    NightLight.Create(go.transform, new Vector3(0f, 1.1f, 0f), Warm, 4f, 1.1f);
                    break;

                case BuildingId.LanternePapier:
                    ReplaceSolid(go, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.2f));
                    NightLight.Create(go.transform, new Vector3(0f, 0.9f, 0f), new Color(1f, 0.6f, 0.35f), 3f, 0.9f);
                    break;

                case BuildingId.StatueCristal:
                    NightLight.Create(go.transform, new Vector3(0f, 1.1f, 0f), new Color(0.5f, 0.75f, 1f), 3f, 1f);
                    break;

                case BuildingId.Fleurs:
                    sr.sortingOrder = 0; // les fleurs se trient comme le reste (on passe devant / derrière)
                    break;

                case BuildingId.Puits:
                    go.AddComponent<WellWater>();
                    break;

                case BuildingId.Etal:
                    go.AddComponent<MarketStall>();
                    break;

                case BuildingId.Echoppe: // les ramen se mangent à l'intérieur, au comptoir
                    NightLight.Create(go.transform, new Vector3(0f, 1.2f, 0f), Warm, 2.5f, 0.9f);
                    break;

                case BuildingId.Auberge: // on dort à l'intérieur, dans les lits de l'auberge
                    NightLight.Create(go.transform, new Vector3(0f, 1f, 0f), Warm, 2.5f, 0.9f);
                    break;

                // ---------------------------------------------------------- Meubles
                case BuildingId.LitSimple:
                case BuildingId.Futon:
                case BuildingId.LitRouge:
                case BuildingId.LitBleu:
                case BuildingId.LitVert:
                    go.AddComponent<Interiors.Bed>();
                    break;

                case BuildingId.Marmite:
                    go.AddComponent<Interiors.CookingPot>();
                    break;

                case BuildingId.Bibliotheque:
                case BuildingId.GrandeBibliotheque:
                    go.AddComponent<Interiors.Bookshelf>();
                    break;

                case BuildingId.Autel:
                    go.AddComponent<Interiors.Altar>();
                    NightLight.Create(go.transform, new Vector3(0f, 0.7f, 0f), new Color(1f, 0.7f, 0.4f), 1.5f, 0.7f);
                    break;

                case BuildingId.Andon:
                    NightLight.Create(go.transform, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.75f, 0.45f), 3.5f, 1f);
                    break;

                case BuildingId.Forge:
                    go.AddComponent<ForgeStation>();
                    // la forge dessinée en code : le feu danse, les étincelles sautent, la cheminée fume
                    var forge = go.AddComponent<FrameLoop>();
                    forge.frame = ForgeArt.Frame;
                    forge.count = ForgeArt.Frames;
                    forge.fps = 6f;
                    go.AddComponent<Decor.ChimneySmoke>().from = new Vector2(0.47f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.1f : 4f);
                    NightLight.Create(go.transform, new Vector3(0.45f, 1.1f, 0f), new Color(1f, 0.5f, 0.2f), 3.5f, 1.4f);
                    break;

                case BuildingId.Transporteur:
                    // On passe sous l'arche : seuls les deux piliers sont solides
                    foreach (var c in go.GetComponents<Collider2D>()) Object.Destroy(c);
                    AddSolid(go, new Vector2(0.7f, 0.45f), new Vector2(-1.05f, 0.22f));
                    AddSolid(go, new Vector2(0.7f, 0.45f), new Vector2(1.05f, 0.22f));
                    var gate = new GameObject("Passage");
                    gate.transform.SetParent(go.transform, false);
                    var zone = gate.AddComponent<BoxCollider2D>();
                    zone.isTrigger = true;
                    zone.size = new Vector2(1.4f, 1f);
                    zone.offset = new Vector2(0f, 0.5f);
                    go.AddComponent<TransporterGate>();
                    break;

                // ---- Vie du village
                case BuildingId.Onsen:
                    go.AddComponent<Life.Onsen>();
                    NightLight.Create(go.transform, new Vector3(0f, 1f, 0f), new Color(0.6f, 0.9f, 1f), 3f, 0.6f);
                    break;

                case BuildingId.Etabli:
                    go.AddComponent<Life.Workbench>();
                    NightLight.Create(go.transform, new Vector3(sr.flipX ? -0.9f : 0.9f, 1.35f, 0f), Warm, 2.6f, 0.9f); // sa petite lanterne
                    break;

                case BuildingId.Etang:
                    go.AddComponent<Life.FishingSpot>();
                    break;

                case BuildingId.Coffre:
                    go.AddComponent<Life.StorageChest>();
                    break;

                // ---- Défenses, musée, courrier (voir Plus/)
                case BuildingId.TourGarde:
                    go.AddComponent<Plus.GuardTower>();
                    NightLight.Create(go.transform, new Vector3(0f, 2.4f, 0f), Warm, 2.5f, 0.8f);
                    break;

                case BuildingId.PiegeOfuda:
                    go.AddComponent<Plus.OfudaTrap>();
                    break;

                case BuildingId.Clochette:
                    go.AddComponent<Plus.AlarmBell>();
                    break;

                case BuildingId.Brasero:
                    NightLight.Create(go.transform, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.6f, 0.3f), 5f, 1.2f);
                    break;

                case BuildingId.Musee: // on expose ses trouvailles à l'intérieur, au comptoir
                    NightLight.Create(go.transform, new Vector3(0f, 1f, 0f), Warm, 3f, 0.8f);
                    break;

                case BuildingId.BoiteLettres:
                    go.AddComponent<Plus.Mailbox>();
                    break;

                // ---- Ce qui se raccorde, et les portes sous lesquelles on passe
                case BuildingId.Ruisseau:
                    sr.sortingOrder = -61;
                    break;

                case BuildingId.Passerelle:
                    sr.sortingOrder = -59;
                    break;

                case BuildingId.Portail:
                case BuildingId.Parterre:
                    sr.sortingOrder = 0;
                    break;

                case BuildingId.PetitTorii: Posts(go, sr, 0.82f, 0.3f); break;
                case BuildingId.PorteVillage: Posts(go, sr, 1.62f, 0.6f); Lamps(go, Warm, -1f, 1f); break;
                case BuildingId.ArcheLampions: Posts(go, sr, 1.22f, 0.25f); Lamps(go, new Color(1f, 0.7f, 0.42f), -0.8f, 0.8f); break;

                // ---- Ce qui bouge ou qui s'utilise (voir FunBuildings)
                case BuildingId.GrandArbre:
                    ReplaceSolid(go, new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
                    go.AddComponent<SeasonTree>();
                    break;

                case BuildingId.LanternePierre:
                    ReplaceSolid(go, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.2f));
                    NightLight.Create(go.transform, new Vector3(0f, 1.15f, 0f), Warm, 3.8f, 1.05f);
                    break;

                case BuildingId.Pagode:
                    foreach (float y in new[] { 0.9f, 2.4f, 3.7f }) NightLight.Create(go.transform, new Vector3(0f, y, 0f), Warm, 2.8f, 0.9f);
                    break;

                case BuildingId.Moulin: go.AddComponent<Mill>(); break;

                // ---- La ville qui grandit (voir Plus/Town)
                case BuildingId.CabaneBande:
                    go.AddComponent<Plus.BandHut>();
                    NightLight.Create(go.transform, new Vector3(0f, 0.8f, 0f), Warm, 2.2f, 0.8f);
                    break;
                case BuildingId.MaisonConseil:
                    go.AddComponent<Plus.CouncilHall>();
                    foreach (float x in new[] { -1.2f, 1.2f }) NightLight.Create(go.transform, new Vector3(x, 0.9f, 0f), Warm, 2.2f, 0.8f);
                    break;
                case BuildingId.GrandMarche:
                    go.AddComponent<Plus.GrandMarket>();
                    foreach (float x in new[] { -1.6f, 1.6f }) NightLight.Create(go.transform, new Vector3(x, 1.4f, 0f), Warm, 2.5f, 0.9f);
                    break;
                case BuildingId.TourGuet:
                    go.AddComponent<Plus.Watchtower>();
                    NightLight.Create(go.transform, new Vector3(0f, 2.9f, 0f), Warm, 3f, 0.9f);
                    break;
                case BuildingId.Chateau:
                    go.AddComponent<Plus.Castle>();
                    foreach (var at in new[] { new Vector3(-2f, 2.4f, 0f), new Vector3(2f, 2.4f, 0f), new Vector3(0f, 4.2f, 0f), new Vector3(0f, 6f, 0f) }) NightLight.Create(go.transform, at, Warm, 3f, 0.9f);
                    break;
                case BuildingId.Balancoire: go.AddComponent<SwingRide>(); break;
                case BuildingId.Taiko: go.AddComponent<TaikoDrum>(); break;
                case BuildingId.ArbreVoeux: go.AddComponent<WishTree>(); break;
                case BuildingId.Confettis: go.AddComponent<ConfettiCannon>(); break;

                case BuildingId.BorneRenard:
                    go.AddComponent<FoxStone>();
                    NightLight.Create(go.transform, new Vector3(0f, 0.7f, 0f), new Color(0.5f, 0.95f, 1f), 2f, 0.9f);
                    break;

                case BuildingId.Koinobori:
                    int carps = style % 10;
                    var wind = go.AddComponent<FrameLoop>();
                    wind.frame = i => BuildArt.Carps(carps, i);
                    break;

                case BuildingId.FeuDeCamp:
                    go.AddComponent<CampfireRest>();
                    var fire = go.AddComponent<FrameLoop>();
                    fire.frame = BuildArt.Campfire;
                    fire.fps = 8f;
                    NightLight.Create(go.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.6f, 0.3f), 4f, 1.2f);
                    break;

                case BuildingId.Fontaine:
                    go.AddComponent<WishFountain>();
                    go.AddComponent<FrameLoop>().frame = BuildArt.Fountain;
                    break;

                case BuildingId.Aquarium:
                    NightLight.Create(go.transform, new Vector3(0f, 0.8f, 0f), new Color(0.5f, 0.85f, 1f), 1.6f, 0.6f);
                    break;
            }
            return pb;
        }

        /// <summary>Une porte : seuls ses deux piliers sont solides, on passe au milieu.</summary>
        static void Posts(GameObject go, SpriteRenderer sr, float x, float width)
        {
            sr.sortingOrder = 0;
            AddSolid(go, new Vector2(width, 0.35f), new Vector2(-x, 0.18f));
            AddSolid(go, new Vector2(width, 0.35f), new Vector2(x, 0.18f));
        }

        static void Lamps(GameObject go, Color color, params float[] xs)
        {
            foreach (float x in xs) NightLight.Create(go.transform, new Vector3(x, 2f, 0f), color, 2.7f, 1f);
        }

        static void AddSolid(GameObject go, Vector2 size, Vector2 offset)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset;
        }

        static void ReplaceSolid(GameObject go, Vector2 size, Vector2 offset)
        {
            var box = go.GetComponent<BoxCollider2D>();
            if (box == null) box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset;
        }
    }
}
