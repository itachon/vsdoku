using System.Collections;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Tema Halloween: colores claros macabros, números en Creepster y fichas de calabaza, fantasma, luna y murciélagos.</summary>
    public class HalloweenTheme : Theme
    {
        const string Root = "Themes/halloween/";
        static readonly string[] tiles = { "pumpkin", "ghost", "moon", "bats" };
        Font digits;

        public HalloweenTheme()
        {
            var ink = ThemePalette.C("#2A1B3D");
            var violet = ThemePalette.C("#7C3AED");
            var orange = ThemePalette.C("#F97316");
            var peach = ThemePalette.C("#FDBA74");
            Palette = new ThemePalette
            {
                Bg = ThemePalette.C("#FFF7EE"), Ink = ink, Muted = ThemePalette.C("#6B5A7E"),
                Accent = violet, AccentDark = ThemePalette.C("#6D28D9"), Border = ThemePalette.C("#F1DCC8"),
                Card = Color.white, Good = ThemePalette.C("#16A34A"), Danger = ink, DangerText = peach,
                Label = ThemePalette.C("#C2410C"), GridThick = ink, GridThin = ThemePalette.C("#EADBC8"), Cell = Color.white,
                Related = ThemePalette.C("#FFF1E2"), Same = ThemePalette.C("#FFE1C7"), Selected = ThemePalette.C("#FED7AA"),
                WrongBg = ThemePalette.C("#FDE2E2"), Wrong = ThemePalette.C("#DC2626"), User = violet,
                KeypadDigit = ThemePalette.C("#EA580C"), Toast = ink, ToastText = peach,
                Select = orange, Continue = violet, Chip = ThemePalette.C("#FFE1C7"),
            };
        }

        public override string Id => "halloween";
        public override string Name => "Halloween";
        public override Font Digits => digits ? digits : digits = Resources.Load<Font>(Root + "Fonts/Creepster-Regular");
        public override string[] BackgroundTiles => tiles;
        public override Sprite Tile(string id) => Resources.Load<Sprite>(Root + "Tiles/" + id);
        /// <summary>True si el castigo tiene animación propia de Halloween (el resto usa aún los rayos).</summary>
        public bool Handles(PunishmentKind k) =>
            k == PunishmentKind.RemoveGivens || k == PunishmentKind.RemoveNumbers ||
            k == PunishmentKind.BlindRemove || k == PunishmentKind.LockInput;

        public override IEnumerator Play(PunishmentFx fx)
        {
            switch (fx.Kind)
            {
                case PunishmentKind.RemoveGivens: return HalloweenFx.Reaper(fx, Digits, Palette.Ink);
                case PunishmentKind.RemoveNumbers: return HalloweenFx.Reaper(fx, Digits, Palette.User);
                case PunishmentKind.BlindRemove: return HalloweenFx.Bats(fx);
                case PunishmentKind.LockInput: return HalloweenFx.Chains(fx);
                default: return LightningFx.Play(fx); // provisional hasta tener animación propia
            }
        }
    }
}
