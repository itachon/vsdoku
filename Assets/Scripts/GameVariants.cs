using UnityEngine;

namespace VSDoku
{
    public struct GameVariant
    {
        public string Id, Name;
        public Color Pastel, Ink;
        public bool Enabled;
    }

    /// <summary>Los 11 juegos del selector; habilitados: Clásico, Murdoku, Kakuro, Meowdoku y KenKen.</summary>
    public static class GameVariants
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        static GameVariant V(string id, string name, string pastel, string ink, bool on = false)
            => new GameVariant { Id = id, Name = name, Pastel = C(pastel), Ink = C(ink), Enabled = on };

        public static readonly GameVariant[] All =
        {
            V("clasico", "Clásico", "#E3E7FF", "#312E81", true),
            V("killer", "Killer", "#FFE3D3", "#9A3412"),
            V("murdoku", "Murdoku", "#FCE7F3", "#9D174D", true),
            V("kakuro", "Kakuro", "#DDF3E4", "#166534", true),
            V("samurai", "Samurai", "#DFF1FB", "#075985"),
            V("futoshiki", "Futoshiki", "#FFF1C2", "#854D0E"),
            V("thermo", "Thermo", "#EDE9FE", "#5B21B6"),
            V("jigsaw", "Jigsaw", "#DCF5F1", "#115E59"),
            V("sudokux", "Sudoku X", "#FFE4E9", "#9F1239"),
            V("meowdoku", "Meowdoku", "#FFEBD2", "#9A4A0F", true),
            V("kenken", "KenKen", "#E0F0FF", "#1E40AF", true),
        };

        /// <summary>Devuelve 'requested' si existe, está habilitada y desbloqueada con gemas; si no, 'current'.</summary>
        public static int Resolve(int current, int requested)
            => requested >= 0 && requested < All.Length && All[requested].Enabled && Gems.IsUnlocked(requested) ? requested : current;
    }
}
