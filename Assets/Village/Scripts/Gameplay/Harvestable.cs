using System.Collections;
using UnityEngine;
using Village.Player;

namespace Village
{
    /// <summary>Tout ce avec quoi le joueur peut interagir en appuyant sur le bouton d'action.</summary>
    public interface IInteractable
    {
        /// <summary>Texte d'aide affiché à l'écran (ex : "Couper le cerisier"). null = rien à faire ici.</summary>
        string Hint(PlayerInteractor player);

        /// <summary>Fait l'action. Renvoie true si quelque chose s'est passé.</summary>
        bool Interact(PlayerInteractor player);
    }

    /// <summary>
    /// Ressource à récolter : arbre (bois), rocher (pierre)…
    /// Il faut plusieurs coups ; ensuite elle disparaît (ou laisse une souche) et repousse après un moment.
    /// </summary>
    public class Harvestable : MonoBehaviour, IInteractable
    {
        public string displayName = "Cerisier";
        public string verb = "Couper";

        [Min(1)] public int hitsNeeded = 3;

        [Header("Butin")]
        public ItemId drop = ItemId.Bois;
        public int dropMin = 2;
        public int dropMax = 4;
        [Tooltip("Objet bonus possible (ex : des graines).")]
        public ItemId bonusDrop = ItemId.None;
        [Range(0f, 1f)] public float bonusChance = 0f;

        [Header("Repousse")]
        [Tooltip("Secondes avant de repousser. 0 = ne repousse jamais.")]
        public float respawnSeconds = 120f;
        [Tooltip("Sprite laissé à la place (ex : une souche). Vide = l'objet disparaît complètement.")]
        public Sprite depletedSprite;
        [Tooltip("Laisser une souche (dessin temporaire) si aucun sprite n'est donné au-dessus.")]
        public bool leaveStump;

        SpriteRenderer sr;
        Collider2D col;
        Sprite fullSprite;
        int hits;
        bool depleted;
        Coroutine shake;

        public bool IsDepleted => depleted;

        /// <summary>Appelé quand une ressource est récoltée (l'esprit-renard s'en sert pour aider).</summary>
        public static event System.Action<Harvestable, PlayerInteractor> Harvested;

        /// <summary>Toutes les ressources de la carte (pour la sauvegarde).</summary>
        public static readonly System.Collections.Generic.List<Harvestable> All = new System.Collections.Generic.List<Harvestable>();

        /// <summary>Garde sa couleur toute l'année (ce qui pousse dans les biomes).</summary>
        [System.NonSerialized] public bool ownColor;
        float readyAt;

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            if (depleted && respawnSeconds > 0f) StartCoroutine(Respawn()); // endormi avec son carré de carte : il reprend où il en était
        }
        void OnDestroy() => All.Remove(this);

        /// <summary>La ressource posée à cet endroit (sauvegarde, coop).</summary>
        public static Harvestable At(Vector2 pos)
        {
            foreach (var h in All)
                if (h != null && Vector2.Distance(h.transform.position, pos) < 0.2f) return h; // 0.2 : il peut trembler
            return null;
        }

        /// <summary>Un autre joueur l'a récoltée (coop) : on la montre récoltée ici aussi.</summary>
        public void DepleteFromNetwork()
        {
            if (shake != null) StopCoroutine(shake);
            RestoreDepleted();
        }

        /// <summary>Remet la ressource à l'état "déjà récoltée" (chargement d'une sauvegarde).</summary>
        public void RestoreDepleted()
        {
            if (!depleted) Deplete();
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            col = GetComponent<Collider2D>();
            if (sr != null) fullSprite = sr.sprite;
            if (depletedSprite == null && leaveStump) depletedSprite = GameArt.Stump();
        }

        public string Hint(PlayerInteractor player) => depleted ? null : $"{verb} : {displayName}";

        /// <summary>Outils améliorés chez le forgeron : il faut moins de coups.</summary>
        public static int WoodHitBonus, StoneHitBonus;
        /// <summary>Avec la pioche de fer : chance de trouver du minerai en cassant un rocher.</summary>
        public static float OreChance;

        int HitsNeeded => Mathf.Max(1, hitsNeeded - (drop == ItemId.Bois ? WoodHitBonus : StoneHitBonus));

        public bool Interact(PlayerInteractor player)
        {
            if (depleted) return false;

            hits++;
            if (shake != null) StopCoroutine(shake);
            shake = StartCoroutine(Shake());
            Audio.AudioManager.Play(drop == ItemId.Bois ? Audio.Sfx.Chop : Audio.Sfx.Stone);

            if (hits < HitsNeeded) return true;
            Audio.AudioManager.Play(Audio.Sfx.Pickup);

            // Récolte !
            int amount = Random.Range(dropMin, dropMax + 1);
            int left = player.Inventory.Add(drop, amount);
            string msg = $"+{amount - left} {ItemDatabase.Name(drop)}";
            if (bonusDrop != ItemId.None && Random.value < bonusChance)
            {
                player.Inventory.Add(bonusDrop, 1);
                msg += $"  +1 {ItemDatabase.Name(bonusDrop)}";
            }
            if (drop == ItemId.Pierre && OreChance > 0f && Random.value < OreChance)
            {
                player.Inventory.Add(ItemId.Minerai, 1);
                msg += $"  +1 {ItemDatabase.Name(ItemId.Minerai)}";
            }
            if (left > 0) msg += "  (inventaire plein !)";
            UI.HUD.Instance?.Toast(msg);

            Deplete();
            Harvested?.Invoke(this, player);
            return true;
        }

        void Deplete()
        {
            depleted = true;
            hits = 0;
            if (depletedSprite != null)
            {
                sr.sprite = depletedSprite; // la souche garde son collider : on ne marche pas dessus
            }
            else
            {
                sr.enabled = false;
                if (col != null) col.enabled = false;
            }
            readyAt = Time.time + respawnSeconds;
            if (respawnSeconds > 0f && isActiveAndEnabled) StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, readyAt - Time.time));

            // On attend que personne ne soit dessus, sinon le joueur se retrouverait coincé.
            while (SomeoneInTheWay())
                yield return new WaitForSeconds(3f);

            depleted = false;
            sr.sprite = fullSprite;
            sr.enabled = true;
            if (col != null) col.enabled = true;
        }

        bool SomeoneInTheWay()
        {
            if (col == null) return false;
            var b = col.bounds;
            foreach (var hit in Physics2D.OverlapBoxAll(b.center, b.size, 0f))
                if (hit != col && hit.attachedRigidbody != null && hit.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                    return true;
            return false;
        }

        Vector3 restPosition;
        bool hasRest;

        IEnumerator Shake()
        {
            // On garde la vraie place : la coop retrouve la ressource par sa position
            if (!hasRest) { restPosition = transform.position; hasRest = true; }
            var basePos = restPosition;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                float x = Mathf.Sin(t * 90f) * 0.06f * (1f - t / 0.18f);
                transform.position = basePos + new Vector3(x, 0f, 0f);
                yield return null;
            }
            transform.position = basePos;
        }
    }
}
