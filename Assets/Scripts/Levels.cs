using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Niveles del jugador: cada partida ganada da experiencia. Al completar la barra la subida queda
    /// pendiente hasta que el jugador la reclama (<see cref="Claim"/>). Se guarda en PlayerPrefs.
    /// </summary>
    public static class Levels
    {
        const string LevelKey = "level_number";
        const string XpKey = "level_xp"; // experiencia acumulada dentro del nivel actual

        public static int Level => Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1));
        public static int Xp => Mathf.Max(0, PlayerPrefs.GetInt(XpKey, 0));

        /// <summary>Experiencia para pasar de <paramref name="level"/> al siguiente: 100, 150, 200…</summary>
        public static int Needed(int level) => 100 + 50 * (level - 1);

        /// <summary>Experiencia por ganar una partida: Muy fácil 20, Fácil 40, … Imposible 120.</summary>
        public static int XpFor(Difficulty d) => 20 * ((int)d + 1);

        /// <summary>Hay una subida de nivel sin reclamar.</summary>
        public static bool Pending => Xp >= Needed(Level);

        /// <summary>Parte de la barra completada, de 0 a 1.</summary>
        public static float Progress => Mathf.Clamp01((float)Xp / Needed(Level));

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(XpKey, Xp + amount);
            PlayerPrefs.Save();
        }

        /// <summary>Sube un nivel si está pendiente; la experiencia sobrante pasa al siguiente.</summary>
        public static bool Claim()
        {
            if (!Pending) return false;
            int level = Level;
            PlayerPrefs.SetInt(XpKey, Xp - Needed(level));
            PlayerPrefs.SetInt(LevelKey, level + 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
