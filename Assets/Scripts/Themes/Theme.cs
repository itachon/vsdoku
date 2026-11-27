using System.Collections;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Colores de toda la UI y del tablero para un tema.</summary>
    public class ThemePalette
    {
        public Color Bg, Ink, Muted, Accent, AccentDark, Border, Card, Good, Danger, DangerText, Label,
                     GridThick, GridThin, Cell, Related, Same, Selected, WrongBg, Wrong, User, KeypadDigit, Toast, ToastText,
                     Select,    // borde y ✓ de la tarjeta elegida en el menú (y el reloj de tiempos)
                     Continue,  // botón «Continuar»
                     Chip;      // fondo de las etiquetas pequeñas («en este nivel»)

        public static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }

    /// <summary>Tema visual: paleta, fuente de los números, fichas de fondo y animación de cada castigo.</summary>
    public abstract class Theme
    {
        public abstract string Id { get; }
        public abstract string Name { get; }
        public virtual bool Available => true;
        public ThemePalette Palette;
        /// <summary>Fuente de los números del teclado (y por defecto también del tablero).</summary>
        public abstract Font Digits { get; }
        /// <summary>Números dados del tablero; por defecto Digits.</summary>
        public virtual Font GivenDigits => Digits;
        /// <summary>Números puestos por el jugador en el tablero; por defecto Digits.</summary>
        public virtual Font UserDigits => Digits;
        /// <summary>Ids de las 4 fichas decorativas del fondo, en el orden de sus posiciones.</summary>
        public abstract string[] BackgroundTiles { get; }
        public abstract Sprite Tile(string id);
        /// <summary>Animación del castigo ya aplicado; el juego queda bloqueado hasta que termina.</summary>
        public abstract IEnumerator Play(PunishmentFx fx);
        /// <summary>Acaba el castigo «letras» (fx.Cells = casillas que eran letras). No bloquea el juego.</summary>
        public virtual void OnLettersEnd(PunishmentFx fx) { }
    }
}
