using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Villagers
{
    /// <summary>Quelqu'un qu'on peut accueillir : touche H, ou bouton « Accueillir » au téléphone. (La touche Action reste libre.)</summary>
    public interface IWelcome
    {
        /// <summary>Ce que fera la touche H (null = rien).</summary>
        string WelcomeHint { get; }
        void Welcome(PlayerInteractor p);
    }

    /// <summary>
    /// Un futur villageois : il attend devant une maison vide.
    /// Il ne s'installe que si on l'accueille (touche H). On peut aussi lui dire non, avec la touche Action.
    /// </summary>
    public class Newcomer : MonoBehaviour, IInteractable, IWelcome
    {
        public PlacedBuilding house;
        public string fullName;
        public CharacterAppearance look;
        public VillagerJob job;
        SpriteRenderer mark;

        static readonly string[] Hellos =
        {
            "« Bonjour… Cette maison, elle est à quelqu'un ? J'ai marché trois jours, et elle me sourit. »",
            "« On m'a dit qu'un village se réveillait par ici. Il reste une petite place ? »",
            "« Je sais travailler, je mange peu, et je ronfle à peine. Alors ? »",
            "« Je passais. Enfin, non. J'espérais que tu viendrais me voir. »",
        };

        public static Newcomer Create(PlacedBuilding house, string fullName, VillagerJob job, CharacterAppearance look, Transform parent)
        {
            var size = BuildingDatabase.Get(house.id).size;
            var at = new Vector2(house.origin.x + size.x / 2f + 1.1f, house.origin.y - 0.7f);
            var go = new GameObject("Nouveau venu : " + fullName);
            go.transform.SetParent(parent);
            go.transform.position = at;
            var body = VillageGame.Instance.CreateSprite("Corps", null, at, go.transform);
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = body;
            visual.external = true;
            look.name = fullName;
            visual.Apply(look);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; // il ne bloque jamais la porte
            col.radius = 0.4f;
            col.offset = new Vector2(0f, 0.3f);
            var n = go.AddComponent<Newcomer>();
            n.house = house;
            n.fullName = fullName;
            n.job = job;
            n.look = look;
            n.mark = VillageGame.Instance.CreateSprite("Alerte", CombatFx.Mark(), at + new Vector2(0f, 1.35f), go.transform, 455, lit: false);
            return n;
        }

        void Update()
        {
            mark.transform.localPosition = new Vector3(0f, 1.35f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 4f)), 0f);
            var p = Plus.P.Player;
            if (p == null) return;
            Vector2 d = p.transform.position - transform.position;
            GetComponent<CharacterVisual>().externalFacing = d.magnitude < 3f ? d : Vector2.down; // il te regarde arriver
        }

        public string WelcomeHint => $"Accueillir {fullName} ({Villager.JobName(job)}) au village";
        public void Welcome(PlayerInteractor p) => VillageManager.Instance?.WelcomeGuest();

        public string Hint(PlayerInteractor p) => $"Parler à {fullName}";

        public bool Interact(PlayerInteractor p)
        {
            ShopUI.Instance?.Open($"{fullName}, {Villager.JobName(job)}", new List<ShopUI.Entry>
            {
                new ShopUI.Entry { label = () => "Discuter", onClick = () => { ShopUI.Instance.Close(); HUD.Instance?.ShowDialogue(fullName, Hellos[Random.Range(0, Hellos.Length)] + "\n(H : l'accueillir au village)", 6f); } },
                new ShopUI.Entry { label = () => "« Désolé, pas cette fois. »\n<size=19>Quelqu'un d'autre passera dans trois jours</size>", onClick = () => { ShopUI.Instance.Close(); VillageManager.Instance?.SendGuestAway(); } },
            });
            return true;
        }
    }
}