using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Player;

namespace Village.Plus
{
    /// <summary>
    /// Les objets à usage unique fabriqués à l'établi : on les prend en main, puis bouton d'action.
    /// - Trois perles : le coup spécial d'une épée, même sans l'avoir.
    /// - Encens apaisant : les yokai alentour avancent au ralenti.
    /// - Fumigène : intouchable un instant.
    /// - Élixir de lune : tous les cœurs, et une courte protection.
    /// </summary>
    public static class Gadgets
    {
        static float next;

        public static bool Is(ItemId id) => id == ItemId.Tente || id == ItemId.ElixirLune || id == ItemId.Encens || id == ItemId.Fumigene || id == ItemId.PerleBraise || id == ItemId.PerleMaree || id == ItemId.PerleFoudre;

        /// <summary>Ce que fait l'objet, en quelques mots (établi et journal). Null = un objet ordinaire.</summary>
        public static string Effect(ItemId id)
        {
            switch (id)
            {
                case ItemId.Onigiri: return "soigne 2 cœurs et demi";
                case ItemId.Dango: return "soigne 4 cœurs";
                case ItemId.Soupe: return "soigne 3 cœurs";
                case ItemId.Ragout: return "soigne tous tes cœurs";
                case ItemId.Sushi: return "soigne 5 cœurs";
                case ItemId.ElixirLune: return "tous tes cœurs, et 3 secondes de protection";
                case ItemId.Encens: return "ralentit les yokai autour de toi pendant 8 secondes";
                case ItemId.Fumigene: return "intouchable pendant 3 secondes";
                case ItemId.PerleBraise: return "un anneau de feu";
                case ItemId.PerleMaree: return "une grande vague qui repousse tout";
                case ItemId.PerleFoudre: return "la foudre tombe sur quatre ennemis";
                case ItemId.Canne: return "pour pêcher à l'étang";
                case ItemId.Arc: return "touche de loin";
                case ItemId.Baton: return "un moulinet tout autour de toi";
                case ItemId.Eventail: return "une rafale qui repousse";
                case ItemId.OfudaFeu: return "se lance, et explose";
                case ItemId.FeuArtifice: return "à allumer dehors";
                case ItemId.Tente: return "à poser dehors : on y dort n'importe où, et il réchauffe";
                default: return null;
            }
        }

        public static void Use(PlayerInteractor p, ItemId item)
        {
            if (Time.time < next) return;
            if (item == ItemId.Tente) { next = Time.time + 0.6f; Camp.Pitch(p); return; } // il se garde : on le déplace autant qu'on veut
            var health = p.GetComponent<PlayerHealth>();
            Vector2 feet = p.transform.position, me = feet + new Vector2(0f, 0.5f);
            bool pearl = item == ItemId.PerleBraise || item == ItemId.PerleMaree || item == ItemId.PerleFoudre;
            if (pearl && Weapons.Nearest(feet, 6.5f) == null) { next = Time.time + 0.5f; P.Toast("Garde-la pour un combat : aucun ennemi ici."); return; }
            if (item == ItemId.ElixirLune && health != null && health.IsFull) { next = Time.time + 0.5f; P.Toast("Tu es déjà en pleine forme !"); return; }
            if (!p.Inventory.RemoveFromSelected(1)) return;
            next = Time.time + 0.6f;
            AudioManager.Play(Sfx.Spirit);
            switch (item)
            {
                case ItemId.ElixirLune:
                    health?.Heal(99);
                    health?.Protect(3f);
                    Weapons.Wave(me, 1.6f, new Color(0.75f, 0.82f, 1f), 0.6f);
                    Sparkles.Burst(me, new[] { new Color(0.75f, 0.82f, 1f), new Color(1f, 0.92f, 0.55f), Color.white }, 26, 3f, 1.2f, -2f);
                    break;
                case ItemId.Encens:
                    foreach (var y in Yokai.All) if (y != null && y.Alive && Vector2.Distance(feet, y.transform.position) < 7f) y.Chill(8f);
                    Weapons.Wave(me, 7f, new Color(0.6f, 0.95f, 0.8f, 0.8f), 1.2f);
                    Sparkles.Burst(me, new[] { new Color(0.8f, 1f, 0.9f), Color.white }, 24, 2f, 1.6f, -1.2f, 0.16f);
                    break;
                case ItemId.Fumigene:
                    health?.Protect(3f);
                    Sparkles.Burst(me, new[] { new Color(0.75f, 0.74f, 0.82f), new Color(0.55f, 0.53f, 0.64f), new Color(0.9f, 0.9f, 0.95f) }, 48, 4f, 1.5f, -0.6f, 0.3f);
                    P.Toast("Pouf ! Intouchable pendant 3 secondes.", 2f);
                    break;
                default:
                    int i = item == ItemId.PerleBraise ? 0 : item == ItemId.PerleMaree ? 1 : 2;
                    Blades.Special(Blades.All[i], p, me, p.Motor.Facing, Skills.RollDamage() + 1);
                    break;
            }
        }
    }
}
