using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Player;
using Village.UI;

namespace Village.Farming
{
    /// <summary>
    /// Une parcelle de terre :
    /// - avec des graines en main → planter ;
    /// - plante pas encore arrosée aujourd'hui → arroser (la terre devient foncée) ;
    /// - plante mûre → récolter (et parfois récupérer des graines).
    /// Une plante arrosée grandit d'un cran à chaque nouveau jour.
    /// Les fleurs de lune brillent la nuit.
    /// </summary>
    public class CropPlot : MonoBehaviour, IInteractable
    {
        SpriteRenderer soil;
        SpriteRenderer plant;
        Light2D glow;

        CropInfo crop;
        int growth;     // nombre de jours où la plante a été arrosée
        bool watered;

        public bool IsEmpty => crop == null;
        public bool IsReady => crop != null && growth >= crop.daysToGrow;

        int Stage => crop == null ? -1 : IsReady ? 3 : Mathf.Min(2, growth * 3 / crop.daysToGrow);

        // Pour la sauvegarde
        public int CropIndex => crop == null ? -1 : (int)crop.id;
        public int Growth => growth;
        public bool Watered => watered;

        /// <summary>Le joueur d'ici a planté, arrosé ou récolté (la coop le dit aux autres).</summary>
        public static event System.Action<CropPlot> Changed;

        /// <summary>Fruits en plus à chaque récolte (automne).</summary>
        public static int HarvestBonus;

        public Vector2Int Origin
        {
            get
            {
                var b = GetComponent<Building.PlacedBuilding>();
                return b != null ? b.origin : VillageGame.Cell(transform.position);
            }
        }

        public void RestoreState(int cropIndex, int savedGrowth, bool savedWatered)
        {
            crop = cropIndex >= 0 ? CropDatabase.Get((CropId)cropIndex) : null;
            growth = savedGrowth;
            watered = savedWatered;
            if (soil != null) Refresh();
        }

        void Start()
        {
            soil = GetComponent<SpriteRenderer>();
            plant = VillageGame.Instance.CreateSprite("Plante", null, transform.position + new Vector3(0f, 0.12f, 0f), transform);

            var glowGo = new GameObject("Lueur");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            glow = glowGo.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(0.6f, 0.9f, 1f);
            glow.pointLightOuterRadius = 1.8f;
            glow.pointLightInnerRadius = 0.2f;
            glow.intensity = 0f;
            glow.enabled = false;

            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            Refresh();
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        void Update()
        {
            // Lueur magique des fleurs de lune, la nuit, quand elles ont bien poussé
            bool shine = crop != null && crop.glowsAtNight && Stage >= 2;
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            glow.intensity = shine ? 0.9f * dark * (0.85f + 0.15f * Mathf.Sin(Time.time * 2f)) : 0f;
            glow.enabled = glow.intensity > 0.01f;
        }

        public string Hint(PlayerInteractor player)
        {
            if (crop == null)
            {
                var seed = player.Inventory.SelectedItem;
                return CropDatabase.FromSeed(seed, out var c)
                    ? $"Planter : {c.name}"
                    : "Parcelle vide (prends des graines en main pour planter)";
            }
            if (IsReady) return $"Récolter : {crop.name}";
            if (!watered) return $"Arroser : {crop.name}";
            return $"{crop.name} arrosé(e) — reviens demain";
        }

        public bool Interact(PlayerInteractor player)
        {
            bool done = DoInteract(player);
            if (done) Changed?.Invoke(this);
            return done;
        }

        bool DoInteract(PlayerInteractor player)
        {
            var inv = player.Inventory;

            if (crop == null)
            {
                if (!CropDatabase.FromSeed(inv.SelectedItem, out var c))
                {
                    HUD.Instance?.Toast("Choisis des graines dans ta barre (touches 1 à 0) pour planter.");
                    return false;
                }
                inv.RemoveFromSelected(1);
                Audio.AudioManager.Play(Audio.Sfx.Plant);
                crop = c;
                growth = 0;
                watered = false;
                Refresh();
                return true;
            }

            if (IsReady)
            {
                int amount = Random.Range(1, 3) + HarvestBonus + Plus.PlusManager.CropBonus();
                Plus.P.Give(crop.product, amount); // ce qui ne rentre pas dans le sac va dans le coffre
                string msg = $"+{amount} {ItemDatabase.Name(crop.product)}";
                if (Random.value < Plus.Jobs.SeedChance)
                {
                    Plus.P.Give(crop.seed, Plus.Jobs.Seeds);
                    msg += $"  +{Plus.Jobs.Seeds} {ItemDatabase.Name(crop.seed)}";
                }
                HUD.Instance?.Toast(msg);
                Audio.AudioManager.Play(Audio.Sfx.Pickup);
                crop = null;
                watered = false;
                Refresh();
                return true;
            }

            if (!watered)
            {
                watered = true;
                if (Plus.P.S.ironCan || Plus.Jobs.WatersAround) WaterNeighbours(player);
                Audio.AudioManager.Play(Audio.Sfx.Water);
                Refresh();
                return true;
            }
            return false;
        }

        /// <summary>Le grand arrosoir : les deux parcelles de chaque côté sont arrosées aussi.</summary>
        void WaterNeighbours(PlayerInteractor player)
        {
            var bm = Building.BuildMode.Instance;
            if (bm == null) return;
            Vector2 f = player.Motor.Facing;
            var side = Mathf.Abs(f.x) > Mathf.Abs(f.y) ? Vector2Int.up : Vector2Int.right;
            foreach (int k in new[] { -1, 1 })
            {
                var b = bm.At(Origin + side * k);
                var plot = b != null ? b.GetComponent<CropPlot>() : null;
                if (plot != null) plot.WaterFromWell();
            }
        }

        /// <summary>Arrosée par un puits voisin (chaque matin). Renvoie vrai si elle avait besoin d'eau.</summary>
        public bool WaterFromWell()
        {
            if (crop == null || IsReady || watered) return false;
            watered = true;
            Refresh();
            Changed?.Invoke(this);
            return true;
        }

        void OnNewDay(int day)
        {
            // En coop, c'est l'hôte qui fait pousser les plantes (il envoie ensuite l'état des parcelles)
            if (Network.NetSession.IsClientOnly) return;
            if (crop != null && watered && !IsReady) growth++;
            if (crop != null && watered && !IsReady && Plus.Jobs.GrowsTwice) growth++;
            watered = false;
            Refresh();
        }

        void Refresh()
        {
            soil.sprite = GameArt.SoilSprite(watered);
            plant.sprite = crop != null ? GameArt.Crop(crop.id, Stage) : null;
        }
    }
}
