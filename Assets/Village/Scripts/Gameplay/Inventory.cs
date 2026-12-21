using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    [Serializable]
    public struct ItemStack
    {
        public ItemId id;
        public int count;

        public bool IsEmpty => id == ItemId.None || count <= 0;
        public ItemStack(ItemId id, int count) { this.id = id; this.count = count; }
    }

    /// <summary>
    /// Inventaire du joueur : une barre de 10 cases (touches 1 à 0, molette, gâchettes de la manette).
    /// Chaque case contient un type d'objet, jusqu'à 99 exemplaires.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        /// <summary>La barre du bas (touches 1 à 0).</summary>
        public const int SlotCount = 10;
        /// <summary>Une page du sac : 4 rangées de 10 (la première rangée de la première page, c'est la barre).</summary>
        public const int PageSlots = 40;
        /// <summary>Le nombre de pages au plus : celle du départ, puis une de plus par sac acheté.</summary>
        public const int MaxPages = 5;
        /// <summary>Toutes les cases possibles.</summary>
        public const int TotalSlots = PageSlots * MaxPages;
        /// <summary>Les cases ouvertes en ce moment : une page au départ, une de plus par sac.</summary>
        public int Capacity => Mathf.Clamp(PageSlots * (1 + Life.LifeManager.State.plus.bagLevel), PageSlots, TotalSlots);

        [Tooltip("Objets donnés au début de la partie.")]
        public List<ItemStack> startItems = new List<ItemStack>
        {
            new ItemStack(ItemId.GraineRadis, 6),
            new ItemStack(ItemId.GraineLune, 3),
            new ItemStack(ItemId.Bois, 5),
        };

        readonly ItemStack[] slots = new ItemStack[TotalSlots];

        public int Selected { get; private set; }
        public ItemStack SelectedStack => slots[Selected];
        public ItemId SelectedItem => slots[Selected].IsEmpty ? ItemId.None : slots[Selected].id;

        /// <summary>Appelé à chaque changement (pour mettre à jour la barre d'objets à l'écran).</summary>
        public event Action Changed;

        public ItemStack GetSlot(int i) => slots[i];

        /// <summary>Argent du joueur (gagné en vendant ses récoltes à la marchande).</summary>
        public int Coins { get; private set; }

        public void AddCoins(int amount)
        {
            Coins = Mathf.Max(0, Coins + amount);
            Changed?.Invoke();
        }

        public bool SpendCoins(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Copie du contenu, pour la sauvegarde.</summary>
        public List<ItemStack> Snapshot() => new List<ItemStack>(slots);

        /// <summary>Remplace tout le contenu (chargement d'une sauvegarde).</summary>
        public void Restore(List<ItemStack> saved, int coins, int selected)
        {
            for (int i = 0; i < TotalSlots; i++)
                slots[i] = saved != null && i < saved.Count ? saved[i] : default;
            Coins = Mathf.Max(0, coins);
            Selected = Mathf.Clamp(selected, 0, SlotCount - 1);
            Changed?.Invoke();
        }

        void Awake()
        {
            foreach (var s in startItems) Add(s.id, s.count);
        }

        /// <summary>Échange deux cases (ou complète la pile, si c'est le même objet).</summary>
        public void Swap(int a, int b)
        {
            if (a == b) return;
            if (!slots[a].IsEmpty && slots[a].id == slots[b].id)
            {
                int put = Mathf.Min(slots[a].count, ItemDatabase.MaxStack - slots[b].count);
                slots[b].count += put;
                slots[a].count -= put;
                if (slots[a].count <= 0) slots[a] = default;
            }
            else (slots[a], slots[b]) = (slots[b], slots[a]);
            Changed?.Invoke();
        }

        public void Select(int index)
        {
            Selected = ((index % SlotCount) + SlotCount) % SlotCount;
            Changed?.Invoke();
        }

        /// <summary>Ajoute des objets. Renvoie combien n'ont pas pu rentrer (inventaire plein).</summary>
        public int Add(ItemId id, int amount)
        {
            if (id == ItemId.None || amount <= 0) return 0;

            // 1) compléter les piles existantes
            for (int i = 0; i < TotalSlots && amount > 0; i++)
                if (slots[i].id == id && slots[i].count < ItemDatabase.MaxStack)
                {
                    int put = Mathf.Min(amount, ItemDatabase.MaxStack - slots[i].count);
                    slots[i].count += put;
                    amount -= put;
                }

            // 2) puis les cases vides
            for (int i = 0; i < Capacity && amount > 0; i++)
                if (slots[i].IsEmpty)
                {
                    int put = Mathf.Min(amount, ItemDatabase.MaxStack);
                    slots[i] = new ItemStack(id, put);
                    amount -= put;
                }

            Changed?.Invoke();
            return amount;
        }

        public int Count(ItemId id)
        {
            int n = 0;
            foreach (var s in slots) if (s.id == id) n += s.count;
            return n;
        }

        public bool Has(ItemId id, int amount) => Count(id) >= amount;

        /// <summary>Retire des objets (n'importe quelles cases). Renvoie false, sans rien retirer, s'il n'y en a pas assez.</summary>
        public bool Remove(ItemId id, int amount)
        {
            if (!Has(id, amount)) return false;
            for (int i = TotalSlots - 1; i >= 0 && amount > 0; i--)
            {
                if (slots[i].id != id) continue;
                int take = Mathf.Min(amount, slots[i].count);
                slots[i].count -= take;
                amount -= take;
                if (slots[i].count <= 0) slots[i] = default;
            }
            Changed?.Invoke();
            return true;
        }

        public bool RemoveFromSelected(int amount = 1)
        {
            if (slots[Selected].IsEmpty || slots[Selected].count < amount) return false;
            slots[Selected].count -= amount;
            if (slots[Selected].count <= 0) slots[Selected] = default;
            Changed?.Invoke();
            return true;
        }

        public bool CanAfford(Cost[] cost)
        {
            foreach (var c in cost) if (!Has(c.item, c.amount)) return false;
            return true;
        }

        public string MissingText(Cost[] cost)
        {
            var parts = new List<string>();
            foreach (var c in cost)
            {
                int missing = c.amount - Count(c.item);
                if (missing > 0) parts.Add($"{missing} {ItemDatabase.Name(c.item)}");
            }
            return string.Join(", ", parts);
        }

        public bool Pay(Cost[] cost)
        {
            if (!CanAfford(cost)) return false;
            foreach (var c in cost) Remove(c.item, c.amount);
            return true;
        }
    }
}
