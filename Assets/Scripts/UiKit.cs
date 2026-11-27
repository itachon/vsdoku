using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    /// <summary>Paleta, fuentes y sprite redondeado compartidos por toda la UI.</summary>
    public static class UiKit
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static readonly Color Bg = C("#F7F7FB");
        public static readonly Color Ink = C("#1B1F3B");
        public static readonly Color Muted = C("#4B5070");
        public static readonly Color Accent = C("#4F46E5");
        public static readonly Color AccentDark = C("#4338CA");
        public static readonly Color Border = C("#E4E6F2");
        public static readonly Color Card = C("#FFFFFF");
        public static readonly Color Good = C("#16A34A");
        public static readonly Color Danger = C("#B91C1C");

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
