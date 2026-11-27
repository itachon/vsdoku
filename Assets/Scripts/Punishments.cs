using UnityEngine;

namespace VSDoku
{
    public enum PunishmentKind
    {
        AddTime,        // suma segundos al cronómetro
        RemoveGivens,   // borra N números ORIGINALES del sudoku (pistas), no los del jugador
        LockInput,      // bloquea el teclado numérico unos segundos
        ClearNotes,     // borra todas las notas
        Letters,        // tus números se ven como letras (A=1 … I=9) durante un tiempo
        RemoveNumbers,  // borra N números que el jugador había colocado bien
        BlindRemove,    // oculta el tablero, borra N números a escondidas y lo vuelve a mostrar
        NewPuzzle,      // sudoku nuevo construido alrededor de los números que ya puso el jugador
        ResetBoard      // deja el tablero solo con las pistas iniciales
    }

    public class Punishment
    {
        public readonly string Title;
        public readonly PunishmentKind Kind;
        public readonly int Amount;
        public readonly float Seconds; // duración (solo para castigos con tiempo de efecto)

        public Punishment(string title, PunishmentKind kind, int amount, float seconds = 0f)
        {
            Title = title; Kind = kind; Amount = amount; Seconds = seconds;
        }
    }

    /// <summary>
    /// Lista de castigos ordenados de menos a más severo. Se aplica 1 castigo por cada
    /// error; el nivel del sudoku decide de qué tramo de la lista se elige.
    /// </summary>
    public static class Punishments
    {
        public static readonly Punishment[] All =
        {
            // En los castigos de pistas, Seconds es el tiempo extra solo si ya no queda
            // ninguna pista que borrar.
            new Punishment("Se borra 1 número original",      PunishmentKind.RemoveGivens, 1, 15f),  // 0
            new Punishment("Se borran 2 números originales",  PunishmentKind.RemoveGivens, 2, 30f),  // 1
            new Punishment("Teclado bloqueado 5 s",        PunishmentKind.LockInput, 5),       // 2
            new Punishment("Se borran todas tus notas",    PunishmentKind.ClearNotes, 0),      // 3
            new Punishment("Tus números son letras 1 min", PunishmentKind.Letters, 0, 60f),    // 4
            new Punishment("Se borran 3 números originales",  PunishmentKind.RemoveGivens, 3, 60f),  // 5
            new Punishment("Tablero oculto y 3 números borrados", PunishmentKind.BlindRemove, 3, 5f), // 6
            new Punishment("Teclado bloqueado 12 s",       PunishmentKind.LockInput, 12),      // 7
            new Punishment("Se borran 6 de tus números",   PunishmentKind.RemoveNumbers, 6),   // 8
            new Punishment("Sudoku nuevo con tus números", PunishmentKind.NewPuzzle, 0),       // 9
            new Punishment("Se borran 4 números originales",  PunishmentKind.RemoveGivens, 4, 120f), // 10
            new Punishment("Tablero reiniciado",           PunishmentKind.ResetBoard, 0)       // 11
        };

        // Tramo [min, max] de la lista (índices) que puede tocar en cada nivel.
        static readonly int[][] Window =
        {
            new[] { 0, 1 },  // Muy fácil
            new[] { 1, 4 },  // Fácil
            new[] { 3, 6 },  // Medio
            new[] { 6, 8 },  // Difícil
            new[] { 7, 10 }, // Experto
            new[] { 9, 11 }  // Imposible
        };

        public const int MaxHints = 10;

        /// <summary>Máscara con todos los castigos activados (bit i = castigo i).</summary>
        public static int AllMask { get { return (1 << All.Length) - 1; } }

        public static bool IsEnabled(int mask, int index) { return (mask & (1 << index)) != 0; }

        public static int CountEnabled(int mask)
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++) if (IsEnabled(mask, i)) n++;
            return n;
        }

        /// <summary>Pistas disponibles: 10 con todos los castigos, proporcionalmente menos al quitar castigos.</summary>
        public static int HintsFor(int mask)
        {
            return Mathf.RoundToInt(MaxHints * (float)CountEnabled(mask) / All.Length);
        }

        /// <summary>¿El castigo 'index' pertenece al tramo normal de este nivel?</summary>
        public static bool InWindow(Difficulty d, int index)
        {
            var w = Window[(int)d];
            return index >= w[0] && index <= w[1];
        }

        public static Punishment Pick(Difficulty d)
        {
            return Pick(d, AllMask);
        }

        /// <summary>
        /// Elige un castigo activado del tramo del nivel. Si ninguno de ese tramo está activado,
        /// usa el activado más cercano al tramo. Devuelve null si no hay ningún castigo activado.
        /// </summary>
        public static Punishment Pick(Difficulty d, int mask)
        {
            var w = Window[(int)d];
            var options = new System.Collections.Generic.List<int>();
            for (int i = w[0]; i <= w[1]; i++) if (IsEnabled(mask, i)) options.Add(i);
            if (options.Count == 0)
            {
                int bestDist = int.MaxValue;
                for (int i = 0; i < All.Length; i++)
                {
                    if (!IsEnabled(mask, i)) continue;
                    int dist = i < w[0] ? w[0] - i : i - w[1];
                    if (dist < bestDist) { bestDist = dist; options.Clear(); }
                    if (dist == bestDist) options.Add(i);
                }
            }
            if (options.Count == 0) return null;
            return All[options[Random.Range(0, options.Count)]];
        }
    }
}
