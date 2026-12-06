using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace VSDoku
{
    /// <summary>Registro de temas; el elegido se guarda en PlayerPrefs.</summary>
    public static class Themes
    {
        public const string PrefKey = "theme_id";
        const string DefaultId = "clasico";

        public static IReadOnlyList<Theme> All { get; } = new Theme[]
        {
            new ClassicTheme(),
            new HalloweenTheme(),
            new ComingSoonTheme("playa", "Playa"),
            new ComingSoonTheme("parque", "Parque"),
        };

        /// <summary>Quién cuenta como «con cuenta»; los tests lo sustituyen.</summary>
        internal static System.Func<bool> SignedIn = () => Account.IsSignedIn;

        /// <summary>Sin cuenta solo está el tema clásico; al iniciar sesión se regalan los demás (Halloween primero).</summary>
        public static bool Unlocked => SignedIn();
        public static bool IsUnlocked(Theme t) => t.Id == DefaultId || Unlocked;

        static Theme current;
        public static Theme Current => current ?? (current = Find(PlayerPrefs.GetString(PrefKey, DefaultId)) ?? Find(DefaultId));

        /// <summary>Cambia y guarda el tema; false (sin cambios) si no existe o no está disponible.</summary>
        public static bool Set(string id)
        {
            var t = Find(id);
            if (t == null) return false;
            PlayerPrefs.SetString(PrefKey, id);
            PlayerPrefs.Save();
            current = t;
            return true;
        }

        internal static void Reload() => current = null;

        // Solo devuelve temas seleccionables (disponibles y desbloqueados).
        static Theme Find(string id)
        {
            foreach (var t in All) if (t.Id == id && t.Available && IsUnlocked(t)) return t;
            return null;
        }
    }

    /// <summary>Tema anunciado en el menú pero aún sin implementar.</summary>
    public class ComingSoonTheme : Theme
    {
        readonly string id, name;
        public ComingSoonTheme(string id, string name) { this.id = id; this.name = name; Palette = ClassicTheme.MakePalette(); }
        public override string Id => id;
        public override string Name => name;
        public override bool Available => false;
        public override Font Digits => UiKit.Display;
        public override string[] BackgroundTiles => new string[0];
        public override Sprite Tile(string tileId) => null;
        public override IEnumerator Play(PunishmentFx fx) { yield break; }
    }
}
