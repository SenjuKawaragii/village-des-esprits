using UnityEngine;

namespace Village.Building
{
    /// <summary>Un bâtiment posé dans le monde.</summary>
    public class PlacedBuilding : MonoBehaviour
    {
        public BuildingId id;
        public Vector2Int origin;
        /// <summary>Meuble qui fait partie d'un intérieur (lit de l'auberge…) : ni sauvegardé ni démontable.</summary>
        public bool fixture;
        /// <summary>Son allure : le chiffre des unités est la couleur, +10 s'il est retourné.</summary>
        public int style;

        public int Colour => style % 10;
        public bool Flipped => style >= 10;
    }
}
