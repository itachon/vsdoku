using System.Collections;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Tema por defecto: los colores del rediseño y los rayos para todos los castigos.</summary>
    public class ClassicTheme : Theme
    {
        static readonly string[] tiles = { "killer", "clasico", "samurai", "kakuro" };

        public ClassicTheme() { Palette = MakePalette(); }

        public override string Id => "clasico";
        public override string Name => "Clásico";
        public override Font Digits => UiKit.Display;
        // Tablero: dados en negrita y los del jugador en regular, como antes de los temas.
        public override Font GivenDigits => UiKit.Bold;
        public override Font UserDigits => UiKit.Body;
        public override string[] BackgroundTiles => tiles;
        public override Sprite Tile(string id) => UiKit.Tile(id);
        public override IEnumerator Play(PunishmentFx fx) => LightningFx.Play(fx);

        internal static ThemePalette MakePalette()
        {
            var accent = ThemePalette.C("#4F46E5");
            var accentDark = ThemePalette.C("#4338CA");
            var ink = ThemePalette.C("#1B1F3B");
            var danger = ThemePalette.C("#B91C1C");
            return new ThemePalette
            {
                Bg = ThemePalette.C("#F7F7FB"), Ink = ink, Muted = ThemePalette.C("#4B5070"),
                Accent = accent, AccentDark = accentDark, Border = ThemePalette.C("#E4E6F2"),
                Card = Color.white, Good = ThemePalette.C("#16A34A"), Danger = danger, DangerText = Color.white,
                Label = accentDark, GridThick = ink, GridThin = ThemePalette.C("#C7CCE8"), Cell = Color.white,
                Related = ThemePalette.C("#EEF0FF"), Same = ThemePalette.C("#DDE2FF"), Selected = ThemePalette.C("#C7D0FF"),
                WrongBg = ThemePalette.C("#FDE2E2"), Wrong = ThemePalette.C("#D12F2F"), User = accent,
                KeypadDigit = accent, Toast = danger, ToastText = Color.white,
                Select = accent, Continue = ThemePalette.C("#16A34A"), Chip = ThemePalette.C("#E3E7FF"),
            };
        }
    }
}
