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
        // Única tabla de animaciones: Handles y Play la consultan, así no pueden desalinearse.
        static readonly System.Collections.Generic.Dictionary<PunishmentKind, System.Func<HalloweenTheme, PunishmentFx, IEnumerator>> anims =
            new System.Collections.Generic.Dictionary<PunishmentKind, System.Func<HalloweenTheme, PunishmentFx, IEnumerator>>
            {
                { PunishmentKind.AddTime, (h, fx) => HalloweenFx.Hourglass(fx) },
                { PunishmentKind.RemoveGivens, (h, fx) => HalloweenFx.Reaper(fx, h.Digits, h.Palette.Ink) },
                { PunishmentKind.RemoveNumbers, (h, fx) => HalloweenFx.Reaper(fx, h.Digits, h.Palette.User) },
                { PunishmentKind.BlindRemove, (h, fx) => HalloweenFx.Bats(fx) },
                { PunishmentKind.LockInput, (h, fx) => HalloweenFx.Chains(fx) },
                { PunishmentKind.ClearNotes, (h, fx) => HalloweenFx.Ghost(fx, h.Palette.Muted) },
                { PunishmentKind.Letters, (h, fx) => HalloweenFx.Witch(fx) },
                { PunishmentKind.NewPuzzle, (h, fx) => HalloweenFx.Whirl(fx) },
                { PunishmentKind.ResetBoard, (h, fx) => HalloweenFx.Storm(fx, h.Digits, h.Palette.User) },
            };

        /// <summary>True si el castigo tiene animación propia de Halloween.</summary>
        public bool Handles(PunishmentKind k) => anims.ContainsKey(k);

        public override IEnumerator Play(PunishmentFx fx)
        {
            // Castigo que acabó solo sumando tiempo (nada que borrar): el aviso dice «+N segundos», va el reloj de arena.
            if (fx.AddedSeconds > 0f && fx.Cells.Count == 0) return HalloweenFx.Hourglass(fx);
            return anims.TryGetValue(fx.Kind, out var a) ? a(this, fx) : LightningFx.Play(fx);
        }

        // Con el tablero oculto no se marcan casillas: los huecos delatarían las borradas.
        public override void OnLettersEnd(PunishmentFx fx) { if (!fx.Blind) fx.Host.StartCoroutine(HalloweenFx.Unspell(fx)); }
    }
}
