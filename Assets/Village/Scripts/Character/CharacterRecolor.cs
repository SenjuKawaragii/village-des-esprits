using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// Recolore le sprite du perso selon l'apparence choisie (peau, cheveux, tenue, ceinture).
    /// Principe : on repère les couleurs "d'origine" du dessin et on les remplace par celles choisies,
    /// en gardant les nuances (une ombre reste plus foncée qu'une lumière).
    /// Marche avec n'importe quel pixel art, à condition que l'image soit lisible (Read/Write activé à l'import).
    /// </summary>
    public class CharacterRecolor : MonoBehaviour
    {
        public SpriteRenderer target;

        [Header("Couleurs d'origine du dessin (de la plus claire à la plus foncée)")]
        public Color32[] skinSource = { PixelCanvas.Hex("f2c79a") };
        public Color32[] hairSource = { PixelCanvas.Hex("3b2f5c") };
        public Color32[] outfitSource = { PixelCanvas.Hex("c0392b") };
        public Color32[] accentSource = { PixelCanvas.Hex("2c3e50") };

        public CharacterAppearance Current { get; private set; } = CharacterAppearance.Default;
        public event Action<CharacterAppearance> Changed;

        Sprite baseSprite;
        readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();

        void Awake()
        {
            if (target == null) target = GetComponentInChildren<SpriteRenderer>();
            if (target != null) baseSprite = target.sprite;
        }

        public void Apply(CharacterAppearance appearance)
        {
            Current = appearance;
            if (target == null || baseSprite == null) return;

            var recolored = Recolor(baseSprite, appearance);
            if (recolored != null) target.sprite = recolored;
            Changed?.Invoke(appearance);
        }

        /// <summary>Renvoie une copie recolorée d'un sprite (servira aussi pour les images d'animation).</summary>
        public Sprite Recolor(Sprite source, CharacterAppearance a)
        {
            var tex = source.texture;
            if (!tex.isReadable)
            {
                Debug.LogWarning($"[Village] Impossible de recolorer '{tex.name}' : coche 'Read/Write' dans ses réglages d'import.");
                return null;
            }

            var map = new Dictionary<int, Color32>();
            AddCategory(map, skinSource, CharacterPalettes.Skin[a.skin]);
            AddCategory(map, hairSource, CharacterPalettes.Hair[a.hair]);
            AddCategory(map, outfitSource, CharacterPalettes.Outfit[a.outfit]);
            AddCategory(map, accentSource, CharacterPalettes.Accent[a.accent]);

            var pixels = tex.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0) continue;
                if (map.TryGetValue(Key(p), out var c))
                    pixels[i] = new Color32(c.r, c.g, c.b, p.a);
            }

            ClearGenerated();
            var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false)
            {
                name = tex.name + " (perso)",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            copy.SetPixels32(pixels);
            copy.Apply();

            var r = source.rect;
            var sprite = Sprite.Create(copy, r, new Vector2(source.pivot.x / r.width, source.pivot.y / r.height),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name + " (perso)";
            generated.Add(copy);
            generated.Add(sprite);
            return sprite;
        }

        static void AddCategory(Dictionary<int, Color32> map, Color32[] sources, Color32 chosen)
        {
            if (sources == null || sources.Length == 0) return;
            float baseLum = Mathf.Max(Lum(sources[0]), 0.01f);
            foreach (var s in sources)
            {
                float k = Lum(s) / baseLum; // nuance relative : 1 = couleur principale, <1 = ombre
                map[Key(s)] = new Color32(
                    (byte)Mathf.Clamp(chosen.r * k, 0, 255),
                    (byte)Mathf.Clamp(chosen.g * k, 0, 255),
                    (byte)Mathf.Clamp(chosen.b * k, 0, 255), 255);
            }
        }

        static float Lum(Color32 c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static int Key(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

        void ClearGenerated()
        {
            foreach (var o in generated) if (o != null) Destroy(o);
            generated.Clear();
        }

        void OnDestroy() => ClearGenerated();
    }
}
