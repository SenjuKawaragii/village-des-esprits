using System;
using UnityEngine;
using Village.Audio;
using Village.Character;
using Village.Farming;
using Village.Player;
using Village.Spirits;
using Village.UI;

namespace Village.Combat
{
    /// <summary>Tout ce qui peut recevoir un coup de sabre.</summary>
    public interface IDamageable
    {
        bool Alive { get; }
        void TakeHit(int damage, Vector2 from);
    }

    /// <summary>Un ennemi qui peut brûler ou geler (armes spéciales).</summary>
    public interface IAfflicted : IDamageable
    {
        void Burn(int ticks);
        void Chill(float seconds);
        /// <summary>Ce qu'il lui reste de vie, de 0 à 1.</summary>
        float Life { get; }
    }

    /// <summary>
    /// La vie du joueur, en cœurs (chaque cœur = 4 quarts).
    /// - Un coup reçu : on clignote, on est repoussé, et on est intouchable une seconde.
    /// - Manger un radis rend un cœur.
    /// - Tous les cœurs reviennent chaque matin.
    /// - À zéro : on s'évanouit, Kurama nous ramène au village, on se réveille le matin en ayant perdu quelques pièces.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHearts = 5;
        public float invulnerableSeconds = 1f;
        public Vector2 respawnPoint = new Vector2(0f, -1f);

        public int Quarters { get; private set; }

        /// <summary>Coups adoucis (bain à l'onsen) : quarts en moins par coup, au moins 1.</summary>
        public static int DamageReduction;
        /// <summary>Un bouclier qui peut annuler un coup (voile de Kurama). Renvoie vrai si le coup est annulé.</summary>
        public static Func<bool> TryShield;
        public int MaxQuarters => maxHearts * 4;
        public bool IsFull => Quarters >= MaxQuarters;
        public event Action Changed;

        PlayerMotor motor;
        SpriteRenderer body;
        float invulnerableUntil;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            Quarters = MaxQuarters;
        }

        void Start()
        {
            var visual = GetComponent<CharacterVisual>();
            body = visual != null ? visual.target : GetComponentInChildren<SpriteRenderer>();
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            Changed?.Invoke();
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        void OnNewDay(int day) => Heal(MaxQuarters);

        void Update()
        {
            // Clignote pendant qu'on est intouchable
            if (body != null)
                body.enabled = Time.time >= invulnerableUntil || Mathf.FloorToInt(Time.time * 15f) % 2 == 0;
        }

        public void Heal(int quarters)
        {
            Quarters = Mathf.Min(MaxQuarters, Quarters + quarters);
            Changed?.Invoke();
        }

        /// <summary>Intouchable un court instant (esquive, coup spécial), sans clignoter.</summary>
        public void Protect(float seconds) => protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
        float protectedUntil, dodgeUntil;

        /// <summary>Une esquive : intouchable un instant. Si un coup arrivait à ce moment-là, elle est parfaite.</summary>
        public void Dodge(float seconds)
        {
            Protect(seconds);
            dodgeUntil = Time.time + seconds;
        }

        /// <returns>Vrai si le coup a porté.</returns>
        public bool Hurt(int quarters, Vector2 from)
        {
            if (Time.time < dodgeUntil && Quarters > 0 && !VillageGame.UIBlocking)
            {
                dodgeUntil = 0f;
                GetComponent<PlayerCombat>()?.PerfectDodge();
                return false;
            }
            if (Time.time < invulnerableUntil || Time.time < protectedUntil || Quarters <= 0 || VillageGame.UIBlocking) return false;
            if (Plus.Parry.Try(from)) { invulnerableUntil = Time.time + 0.4f; return false; } // paré au bon moment
            if (Plus.Arsenal.Dodges)
            {
                invulnerableUntil = Time.time + 0.5f;
                CombatFx.Ghosts(body);
                Plus.P.Toast("Le vent dévie le coup !", 1.2f);
                return false;
            }
            if (TryShield != null && TryShield())
            {
                invulnerableUntil = Time.time + invulnerableSeconds;
                return false;
            }
            quarters = Mathf.Max(1, quarters - DamageReduction - Plus.Skills.Rank(Plus.Skill.Garde) - (Plus.Roles.Is(Plus.Role.Gardien) ? 1 : 0) - Plus.Arsenal.Absorb() - Plus.Band.Guard - Plus.Elements.Resist(from));

            Quarters = Mathf.Max(0, Quarters - quarters);
            invulnerableUntil = Time.time + invulnerableSeconds;
            Vector2 away = ((Vector2)transform.position - from).normalized;
            if (away == Vector2.zero) away = Vector2.down;
            motor.Knockback(away * 7f, 0.15f);
            AudioManager.Play(Sfx.Hurt);
            CombatFx.RedFlash();
            CombatFx.Shake(0.2f);
            CombatFx.Stop(0.06f);
            Changed?.Invoke();
            Plus.Upgrades.OnHurt(transform.position);

            if (Quarters <= 0 && !Plus.Techniques.TryRevive(this)) Faint();
            return true;
        }

        /// <summary>Le froid ou la chaleur : retire des quarts de cœur sans repousser, sans jamais descendre sous « keep ».</summary>
        public void Drain(int quarters, int keep = 1)
        {
            if (Quarters <= keep || VillageGame.UIBlocking) return;
            Quarters = Mathf.Max(keep, Quarters - quarters);
            CombatFx.RedFlash();
            Changed?.Invoke();
        }

        /// <summary>Mange l'objet en main s'il se mange et si on est blessé (ou s'il réchauffe ou rafraîchit quand on en a besoin).</summary>
        public bool TryEat(Inventory inv)
        {
            if (IsFull && !Decor.BiomeLife.WantsFood(inv.SelectedItem)) return false;
            int heal = inv.SelectedItem == ItemId.Radis ? 4 : inv.SelectedItem == ItemId.FleurDeLune ? 8
                : inv.SelectedItem == ItemId.Soupe ? 12 : inv.SelectedItem == ItemId.Ragout ? 40
                : inv.SelectedItem == ItemId.Sushi ? 20 : inv.SelectedItem == ItemId.Poisson ? 3
                : inv.SelectedItem == ItemId.Onigiri ? 10 : inv.SelectedItem == ItemId.Dango ? 16 : 0;
            if (heal == 0) return false;
            heal = Plus.Jobs.Eat(inv.SelectedItem, heal);

            var item = inv.SelectedItem;
            inv.RemoveFromSelected(1);
            Heal(heal);
            AudioManager.Play(Sfx.Pickup);
            HUD.Instance?.Toast($"Miam ! {ItemDatabase.Name(item)} : +{heal / 4f:0.#} cœur(s)");
            Decor.BiomeLife.Ate(item);
            return true;
        }

        void Faint()
        {
            var inv = GetComponent<Inventory>();
            int lost = inv != null ? Mathf.CeilToInt(inv.Coins * 0.1f) : 0;
            if (lost > 0) inv.SpendCoins(lost);

            // Évanoui dans le monde des esprits : on revient au village
            Realms.RealmManager.Instance?.OnPlayerFainted();
            Story.CaveDungeon.Instance?.OnPlayerFainted();
            Plus.Zones.Instance?.OnPlayerFainted();
            transform.position = respawnPoint;
            FindFirstObjectByType<CameraFollow2D>()?.Snap();
            var rb = GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = respawnPoint; rb.linearVelocity = Vector2.zero; }

            bool fox = SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended;
            // En coop, on ne fait pas lever le jour pour tout le monde : on se réveille seulement au village
            bool coop = Network.NetSession.Active;
            if (!coop) DayNightCycle.Instance?.SkipToMorning(); // le matin, les cœurs reviennent
            Heal(MaxQuarters);
            invulnerableUntil = Time.time + (coop ? 4f : 2f);

            string who = fox ? "Kurama t'a ramené au village" : "Des villageois t'ont ramené au village";
            string when = coop ? "Tu te réveilles près du sanctuaire" : "Tu te réveilles au matin";
            HUD.Instance?.ShowDialogue("Évanoui…", $"{who}. {when}{(lost > 0 ? $", avec {lost} pièce(s) en moins" : "")}.", 6f);
        }
    }
}
