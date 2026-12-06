using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    /// <summary>Paleta, fuentes y sprite redondeado compartidos por toda la UI.</summary>
    public static class UiKit
    {
        // Colores del tema actual (ver Themes).
        public static Color Bg => Themes.Current.Palette.Bg;
        public static Color Ink => Themes.Current.Palette.Ink;
        public static Color Muted => Themes.Current.Palette.Muted;
        public static Color Accent => Themes.Current.Palette.Accent;
        public static Color AccentDark => Themes.Current.Palette.AccentDark;
        public static Color Border => Themes.Current.Palette.Border;
        public static Color Card => Themes.Current.Palette.Card;
        public static Color Good => Themes.Current.Palette.Good;
        public static Color Danger => Themes.Current.Palette.Danger;

        static Font body, semiBold, bold, display;
        public static Font Body => body ? body : body = Load("Inter-Regular");
        public static Font SemiBold => semiBold ? semiBold : semiBold = Load("Inter-SemiBold");
        public static Font Bold => bold ? bold : bold = Load("Inter-Bold");
        public static Font Display => display ? display : display = Load("SpaceGrotesk-Bold");

        static Font Load(string name) =>
            Resources.Load<Font>("UI/Fonts/" + name) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Sprite rounded;
        public static Sprite RoundedSprite
        {
            get
            {
                if (rounded) return rounded;
                const int S = 64; const float R = 24f;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        // distancia a la esquina del arco (R,R) en el cuadrante correspondiente
                        float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(R - d + 0.5f)));
                    }
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                                        SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
                return rounded;
            }
        }

        static Sprite tile;
        /// <summary>Baldosa con volumen: se tiñe con el color de la casilla (brillo arriba, canto abajo).</summary>
        public static Sprite TileSprite
        {
            get
            {
                if (tile) return tile;
                const int S = 128; const float R = 24f, Lip = 9f;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float alpha = Mathf.Clamp01(0.5f - RoundedDistance(x + 0.5f, y + 0.5f, 0, 0, S, S, R));
                        // la cara superior deja ver abajo el canto, más oscuro
                        float face = Mathf.Clamp01(0.5f - RoundedDistance(x + 0.5f, y + 0.5f, 0, Lip, S, S, R));
                        float shine = Mathf.Clamp01(0.5f - RoundedDistance(x + 0.5f, y + 0.5f, 10, S - 30, S - 10, S - 8, 11));
                        float light = Mathf.Lerp(0.74f, Mathf.Lerp(0.91f, 0.98f, y / (float)S), face);
                        light = Mathf.Lerp(light, 1f, shine * 0.9f);
                        tex.SetPixel(x, y, new Color(light, light, light, alpha));
                    }
                tex.Apply();
                tile = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                return tile;
            }
        }

        // Distancia con signo (negativa dentro) a un rectángulo de esquinas redondeadas.
        static float RoundedDistance(float x, float y, float left, float bottom, float right, float top, float radius)
        {
            float cx = Mathf.Clamp(x, left + radius, right - radius), cy = Mathf.Clamp(y, bottom + radius, top - radius);
            return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius;
        }

        public static void Round(Image img, float radius)
        {
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 24f / radius;
        }

        public static Sprite Icon(string id) => Resources.Load<Sprite>("UI/Icons/" + id);
        public static Sprite Tile(string id) => Resources.Load<Sprite>("UI/Tiles/" + id);
    }
}
