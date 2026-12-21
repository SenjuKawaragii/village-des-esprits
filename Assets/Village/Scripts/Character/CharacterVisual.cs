using System;
using UnityEngine;
using Village.Player;

namespace Village.Character
{
    /// <summary>
    /// Affiche un perso (joueur ou villageois) d'après son apparence, avec l'animation de marche dans 4 directions
    /// et un coup de sabre.
    /// - Styles "Ninja bleu" / "Samouraï bleu" : vrais graphismes du pack Ninja Adventure.
    /// - Style "Sur mesure" : perso dessiné par le jeu avec les formes et couleurs choisies.
    /// </summary>
    public class CharacterVisual : MonoBehaviour
    {
        public SpriteRenderer target;
        public PlayerMotor motor;

        [Tooltip("Images par seconde de l'animation de marche.")]
        public float walkFps = 8f;

        public CharacterAppearance Current { get; private set; } = CharacterAppearance.Default;
        public event Action<CharacterAppearance> Changed;

        /// <summary>
        /// Direction regardée (voir CharacterArt.Dir) : 0 bas, 1 haut, 2 gauche, 3 droite,
        /// 4 bas-gauche, 5 bas-droite, 6 haut-gauche, 7 haut-droite.
        /// </summary>
        public int Dir { get; private set; }

        /// <summary>Le vecteur d'une direction (diagonales comprises).</summary>
        public static Vector2 DirVector(int d)
        {
            switch (d)
            {
                case 1: return Vector2.up;
                case 2: return Vector2.left;
                case 3: return Vector2.right;
                case 4: return new Vector2(-0.7071f, -0.7071f);
                case 5: return new Vector2(0.7071f, -0.7071f);
                case 6: return new Vector2(-0.7071f, 0.7071f);
                case 7: return new Vector2(0.7071f, 0.7071f);
                default: return Vector2.down;
            }
        }

        /// <summary>La direction la plus proche d'un vecteur, parmi les 8.</summary>
        public static int DirOf(Vector2 f)
        {
            if (f.sqrMagnitude < 0.0001f) return 0;
            // 8 parts de 45° ; 0° = droite, sens inverse des aiguilles d'une montre
            int sector = Mathf.RoundToInt(Mathf.Atan2(f.y, f.x) * Mathf.Rad2Deg / 45f);
            sector = ((sector % 8) + 8) % 8;
            int[] map = { 3, 7, 1, 6, 2, 4, 0, 5 }; // droite, haut-droite, haut, haut-gauche, gauche, bas-gauche, bas, bas-droite
            return map[sector];
        }

        Sprite[] sprites;      // dessins faits par le jeu (style sur mesure)
        Texture2D texture;
        Sprite[] packSheet;    // planche du pack (ne pas détruire : partagée)
        Sprite[] packDiagonals; // diagonales fabriquées à partir du pack
        float animTime;
        float attackUntil;

        void Awake()
        {
            if (target == null) target = GetComponentInChildren<SpriteRenderer>();
            if (motor == null) motor = GetComponent<PlayerMotor>();
            if (sprites == null && packSheet == null) Apply(Current);
        }

        public void Apply(CharacterAppearance appearance)
        {
            Current = appearance;
            Release();
            packSheet = null;
            packDiagonals = null;

            if (appearance.UsesPack)
            {
                var tex = appearance.IsPackVillager
                    ? PackArt.VillagerTexture(appearance.style - CharacterAppearance.StyleVillagerBase)
                    : PackArt.Instance.SheetTexture(appearance.style == 1 ? PackArt.Sheet.SamouraiBleu : PackArt.Sheet.NinjaBleu);
                tex = Plus.ArsenalArt.Dress(tex, armor);
                packSheet = PackArt.Instance.CharacterSheet(tex);
                packDiagonals = PackArt.Instance.DiagonalSheet(tex);
            }
            if (packSheet == null)
            {
                sprites = CharacterArt.BuildSheet(appearance, out texture);
                if (armor != null && texture != null)
                {
                    // Perso sur mesure : on peint l'armure directement sur sa planche
                    var px = texture.GetPixels32();
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        CharacterArt.SpriteInfo(i, out int d, out int f);
                        var r = sprites[i].rect;
                        int shift = CharacterArt.Bobbed(f) ? -1 : 0; // le corps descend d'un pixel : l'armure aussi
                        if (r.width == 16 && r.height == 16) Plus.ArsenalArt.Paint(px, texture.width, (int)r.x, (int)r.y, d < 4 ? d : d == 4 || d == 6 ? 2 : 3, shift, armor);
                    }
                    texture.SetPixels32(px);
                    texture.Apply();
                }
            }

            UpdateSprite();
            Changed?.Invoke(appearance);
        }

        int[] armor; // familles d'armure visibles : tête, corps, cape (null = rien)

        /// <summary>Met l'armure sur le dessin du personnage (-1 = pas de pièce à cet endroit).</summary>
        public void SetArmor(int head, int body, int cape)
        {
            var next = head < 0 && body < 0 && cape < 0 ? null : new[] { head, body, cape };
            if (next == null && armor == null) return;
            if (next != null && armor != null && next[0] == armor[0] && next[1] == armor[1] && next[2] == armor[2]) return;
            armor = next;
            Apply(Current);
        }

        /// <summary>Une planche à part, dessinée par le jeu (64x80 : 4 directions x 5 lignes, comme celles du pack).</summary>
        public void ApplySheet(Texture2D tex)
        {
            if (!PackArt.Has || tex == null) return;
            Release();
            packSheet = PackArt.Instance.CharacterSheet(tex);
            packDiagonals = PackArt.Instance.DiagonalSheet(tex);
            UpdateSprite();
        }

        /// <summary>Joue la pose d'attaque un court instant (coup de sabre, de hache…).</summary>
        public void PlayAttack(float duration = 0.25f) => attackUntil = Time.time + duration;
        public bool Attacking => Time.time < attackUntil;

        [Header("Piloté de l'extérieur (avatar d'un autre joueur en coop)")]
        public bool external;
        public Vector2 externalFacing = Vector2.down;
        public bool externalMoving;

        void Update()
        {
            bool moving = external ? externalMoving : motor != null && motor.IsMoving;
            animTime = moving ? animTime + Time.deltaTime : 0f;
            UpdateSprite();
            UpdateShadow();
        }

        // ------------------------------------------------------------------ La vie : l'ombre et la respiration

        [Tooltip("Une petite ombre sous les pieds (seulement si le dessin est sur un enfant).")]
        public bool shadow = true;
        SpriteRenderer shadowSr;
        float breath = -1f; // décalage : tout le monde ne respire pas en même temps

        static Sprite shadowSprite;
        static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            var c = new PixelCanvas(14, 5);
            c.Ellipse(7f, 2.5f, 7f, 2.5f, new Color32(16, 12, 34, 46)).Ellipse(7f, 2.5f, 5f, 1.6f, new Color32(16, 12, 34, 80));
            return shadowSprite = c.ToSprite("Ombre du perso", new Vector2(0.5f, 0.5f));
        }

        void UpdateShadow()
        {
            if (!shadow || target == null || target.transform == transform) return;
            if (shadowSr == null)
            {
                if (VillageGame.Instance == null) return;
                shadowSr = VillageGame.Instance.CreateSprite("Ombre du perso", ShadowSprite(), transform.position + new Vector3(0f, 0.08f, 0f), transform, -58);
            }
            bool show = target.enabled && target.sprite != null && target.color.a > 0.2f;
            if (shadowSr.enabled != show) shadowSr.enabled = show;
        }

        /// <summary>À l'arrêt, le perso respire : une image sur deux, toutes les 0,8 seconde (persos dessinés par le jeu).</summary>
        bool Breathing
        {
            get
            {
                if (sprites == null || sprites.Length <= CharacterArt.DirCount * CharacterArt.Frames) return false;
                if (breath < 0f) breath = UnityEngine.Random.value * 1.6f;
                return Mathf.Repeat(Time.time + breath, 1.6f) > 0.8f;
            }
        }

        void UpdateSprite()
        {
            if (target == null) return;

            Vector2 f = external ? externalFacing : motor != null ? motor.Facing : Vector2.down;
            Dir = DirOf(f);

            int frame = animTime > 0f ? Mathf.FloorToInt(animTime * walkFps) % CharacterArt.Frames : 0;
            var s = Attacking ? AttackFrame(Dir) : animTime <= 0f && Breathing ? sprites[CharacterArt.SpriteIndex(Dir, CharacterArt.Idle)] : WalkFrame(Dir, frame);
            if (s != null) target.sprite = s;
            target.flipX = false; // la vue de gauche est déjà dessinée
        }

        /// <summary>Planche du pack et colonne pour une direction (diagonales à part ; sinon la plus proche des 4).</summary>
        Sprite[] PackFor(int dir, out int col)
        {
            if (dir < 4) { col = dir; return packSheet; }
            if (packDiagonals != null) { col = dir - 4; return packDiagonals; }
            col = dir == 4 || dir == 6 ? 2 : 3; // repli : profil gauche ou droite
            return packSheet;
        }

        Sprite WalkFrame(int dir, int frame)
        {
            if (packSheet != null)
            {
                var sheet = PackFor(dir, out int col);
                return sheet[(frame % 4) * 4 + col];
            }
            if (sprites == null) return null;
            if (dir * CharacterArt.Frames >= sprites.Length) dir = 0;
            return sprites[dir * CharacterArt.Frames + (frame % CharacterArt.Frames)];
        }

        Sprite AttackFrame(int dir)
        {
            if (packSheet != null)
            {
                var sheet = PackFor(dir, out int col);
                if (sheet.Length > 16 + col) return sheet[16 + col];
            }
            return WalkFrame(dir, 1);
        }

        /// <summary>Une image précise de l'animation (pour l'aperçu de l'écran de création).</summary>
        public Sprite GetFrame(CharacterArt.Dir dir, int frame) => WalkFrame((int)dir, frame);

        void Release()
        {
            if (sprites != null)
                foreach (var s in sprites) if (s != null) Destroy(s);
            if (texture != null) Destroy(texture);
            sprites = null;
            texture = null;
        }

        void OnDestroy() => Release();
    }
}
