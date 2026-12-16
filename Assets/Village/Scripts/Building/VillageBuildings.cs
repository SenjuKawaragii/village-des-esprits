using System.Collections;
using UnityEngine;
using Village.Audio;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.Building
{
    /// <summary>Puits : chaque matin, il arrose les parcelles plantées autour de lui.</summary>
    public class WellWater : MonoBehaviour, IInteractable
    {
        public const float Radius = 4.5f;

        void Start() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay; }
        void OnDestroy() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay; }

        void OnNewDay(int day)
        {
            if (Network.NetSession.IsClientOnly) return;
            StartCoroutine(WaterSoon()); // après les parcelles, qui sèchent au lever du jour
        }

        IEnumerator WaterSoon()
        {
            yield return null;
            int n = 0;
            Vector2 me = transform.position;
            foreach (var plot in FindObjectsByType<CropPlot>())
                if (plot != null && Vector2.Distance(plot.transform.position, me) <= Radius && plot.WaterFromWell()) n++;
            if (n > 0) HUD.Instance?.Toast($"Le puits a arrosé {n} parcelle(s).", 3f);
        }

        public string Hint(PlayerInteractor p) => "Puits : il arrose chaque matin les parcelles proches";
        public bool Interact(PlayerInteractor p)
        {
            HUD.Instance?.ShowDialogue("Puits", "Chaque matin, le puits arrose tout seul les parcelles plantées autour de lui (environ 4 cases).", 5f);
            return true;
        }
    }

    /// <summary>Étal du marché : chaque matin, les villageois y vendent leurs produits et t'en donnent une part.</summary>
    public class MarketStall : MonoBehaviour, IInteractable
    {
        void Start() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay; }
        void OnDestroy() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay; }

        static int Income()
        {
            int people = Villagers.VillageManager.Instance != null ? Villagers.VillageManager.Instance.Residents.Count : 0;
            return Mathf.Min(20, people * 4);
        }

        void OnNewDay(int day)
        {
            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            int coins = Income();
            if (player == null || coins <= 0) return;
            player.Inventory.AddCoins(coins);
            HUD.Instance?.Toast($"Le marché t'a rapporté {coins} pièces.", 3f);
        }

        public string Hint(PlayerInteractor p) => $"Étal du marché : +{Income()} pièces chaque matin";
        public bool Interact(PlayerInteractor p)
        {
            HUD.Instance?.ShowDialogue("Étal du marché", "Les villageois y vendent leurs produits. Chaque matin, l'étal te rapporte 4 pièces par villageois (20 au plus).", 5f);
            return true;
        }
    }

    /// <summary>Le comptoir de l'échoppe de ramen (à l'intérieur) : un bol chaud rend tous les cœurs.</summary>
    public class RamenShop : MonoBehaviour, IInteractable
    {
        const int Price = 8;

        public string Hint(PlayerInteractor p) => $"Manger un bol de ramen ({Price} pièces) : rend tous tes cœurs";

        public bool Interact(PlayerInteractor p)
        {
            var health = p.GetComponent<Combat.PlayerHealth>();
            if (health == null) return false;
            if (health.IsFull) { HUD.Instance?.Toast("Tu n'as pas faim pour l'instant."); return false; }
            if (!p.Inventory.SpendCoins(Price)) { HUD.Instance?.Toast($"Il faut {Price} pièces."); return false; }
            health.Heal(health.MaxQuarters);
            AudioManager.Play(Sfx.Pickup);
            HUD.Instance?.Toast("Délicieux ! Tous tes cœurs sont revenus.");
            return true;
        }
    }

    /// <summary>La forge de Genzo : forger des lingots et améliorer ses outils.</summary>
    public class ForgeStation : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => "Utiliser la forge";
        public bool Interact(PlayerInteractor p) { Story.StoryManager.OpenForge(p); return true; }
    }

    /// <summary>Le Transporteur : l'ancienne porte de pierre vers le monde des esprits.</summary>
    public class TransporterGate : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => Story.StoryManager.TransporterHint(p);
        public bool Interact(PlayerInteractor p) => Story.StoryManager.UseTransporter(p);

        bool glowing;

        void Update()
        {
            // Le tourbillon apparaît quand le Transporteur est réveillé (et disparaît en nouvelle partie)
            bool awake = Story.StoryManager.State.transporterAwake;
            if (awake == glowing) return;
            glowing = awake;
            Story.StoryWorld.SetTransporterGlow(transform, awake);
        }
    }
}
