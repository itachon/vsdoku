using System;
using System.Collections.Generic;

namespace VSDoku
{
    public enum Difficulty
    {
        MuyFacil = 0,
        Facil = 1,
        Medio = 2,
        Dificil = 3,
        Experto = 4,
        Imposible = 5
    }

    public static class DifficultyInfo
    {
        public const int Count = 6;

        public static string Name(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.MuyFacil: return "Muy fácil";
                case Difficulty.Facil: return "Fácil";
                case Difficulty.Medio: return "Medio";
                case Difficulty.Dificil: return "Difícil";
                case Difficulty.Experto: return "Experto";
                default: return "Imposible";
            }
        }

        // Pistas (casillas dadas) objetivo para cada nivel.
        public static int Clues(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.MuyFacil: return 44;
                case Difficulty.Facil: return 37;
                case Difficulty.Medio: return 31;
                case Difficulty.Dificil: return 27;
                case Difficulty.Experto: return 24;
                default: return 0; // Imposible: se quitan pistas hasta que ninguna se pueda quitar
            }
        }
    }

    /// <summary>Generador y solucionador de sudokus con solución única.</summary>
    public class SudokuPuzzle
    {
        public readonly int[] Solution = new int[81];
        public readonly int[] Givens = new int[81]; // 0 = vacía

        static readonly System.Random Rng = new System.Random();

        public static SudokuPuzzle Generate(Difficulty difficulty)
        {
            if (difficulty == Difficulty.Imposible) return GenerateImpossible();
            return GenerateOnce(difficulty);
        }

        // "Imposible": puzzle mínimo (toda pista es imprescindible), de solución única y que
        // NO se resuelve solo con jugadas obvias (únicos desnudos/ocultos). Se prueban varios
        // intentos dentro de un presupuesto de tiempo y se queda el de menos pistas.
        static SudokuPuzzle GenerateImpossible()
        {
            SudokuPuzzle best = null;
            int bestClues = 82;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int attempts = 0;
            while (attempts < 40 && (sw.ElapsedMilliseconds < 400 || best == null))
            {
                attempts++;
                var p = GenerateOnce(Difficulty.Imposible);
                int clues = 0;
                foreach (int g in p.Givens) if (g != 0) clues++;
                if (SolvableBySingles(p.Givens)) continue; // demasiado fácil
                if (clues < bestClues) { best = p; bestClues = clues; }
                if (bestClues <= 22) break;
            }
            return best ?? GenerateOnce(Difficulty.Experto);
        }

        // Resuelve usando solo únicos desnudos y ocultos; true si llega a completar el tablero.
        static bool SolvableBySingles(int[] givens)
        {
            var g = (int[])givens.Clone();
            bool progress = true;
            while (progress)
            {
                progress = false;
                // único desnudo
                for (int i = 0; i < 81; i++)
                {
                    if (g[i] != 0) continue;
                    int mask = Candidates(g, i);
                    if (PopCount(mask) == 1)
                    {
                        for (int n = 1; n <= 9; n++) if ((mask & (1 << n)) != 0) g[i] = n;
                        progress = true;
                    }
                }
                // único oculto en filas, columnas y cajas
                for (int unit = 0; unit < 27 && !progress; unit++)
                {
                    for (int n = 1; n <= 9 && !progress; n++)
                    {
                        int pos = -1, count = 0, present = 0;
                        for (int k = 0; k < 9; k++)
                        {
                            int idx = UnitCell(unit, k);
                            if (g[idx] == n) { present = 1; break; }
                            if (g[idx] == 0 && (Candidates(g, idx) & (1 << n)) != 0) { pos = idx; count++; }
                        }
                        if (present == 0 && count == 1) { g[pos] = n; progress = true; }
                    }
                }
            }
            for (int i = 0; i < 81; i++) if (g[i] == 0) return false;
            return true;
        }

        // Casilla k (0..8) de la unidad u (0-8 filas, 9-17 columnas, 18-26 cajas).
        static int UnitCell(int u, int k)
        {
            if (u < 9) return u * 9 + k;
            if (u < 18) return k * 9 + (u - 9);
            int b = u - 18;
            return (b / 3 * 3 + k / 3) * 9 + (b % 3 * 3 + k % 3);
        }

        /// <summary>
        /// Genera un sudoku NUEVO cuya solución respeta los números fijados (los que el jugador
        /// ya había puesto). Las pistas nuevas nunca caen en esas casillas y por sí solas dan
        /// solución única. Devuelve null si los números fijados no admiten ninguna solución.
        /// </summary>
        public static SudokuPuzzle GenerateAround(Difficulty difficulty, int[] fixedValues)
        {
            if (!IsConsistent(fixedValues)) return null;
            var grid = (int[])fixedValues.Clone();
            fillBudget = 200000; // evita búsquedas eternas si no hay solución
            if (!Fill(grid)) return null;

            var p = new SudokuPuzzle();
            Array.Copy(grid, p.Solution, 81);
            var order = new List<int>(81);
            for (int i = 0; i < 81; i++)
            {
                if (fixedValues[i] != 0) continue; // las casillas del jugador no son pistas
                p.Givens[i] = grid[i];
                order.Add(i);
            }
            Shuffle(order);

            int clues = order.Count;
            int target = DifficultyInfo.Clues(difficulty);
            foreach (int idx in order)
            {
                if (clues <= target) break;
                int backup = p.Givens[idx];
                p.Givens[idx] = 0;
                if (CountSolutions((int[])p.Givens.Clone(), 2) != 1)
                    p.Givens[idx] = backup;
                else
                    clues--;
            }
            return p;
        }

        /// <summary>Devuelve una solución completa que respeta los números dados, o null si no hay.</summary>
        public static int[] SolveAny(int[] fixedValues)
        {
            if (!IsConsistent(fixedValues)) return null;
            var grid = (int[])fixedValues.Clone();
            fillBudget = 200000;
            return Fill(grid) ? grid : null;
        }

        /// <summary>true si el tablero (solo con estas pistas) tiene exactamente una solución.</summary>
        public static bool HasUniqueSolution(int[] grid)
        {
            return CountSolutions((int[])grid.Clone(), 2) == 1;
        }

        // true si ningún número se repite en su fila, columna o caja.
        static bool IsConsistent(int[] g)
        {
            for (int i = 0; i < 81; i++)
            {
                if (g[i] == 0) continue;
                int r = i / 9, c = i % 9, br = r / 3 * 3, bc = c / 3 * 3;
                for (int k = 0; k < 81; k++)
                {
                    if (k == i || g[k] != g[i]) continue;
                    int kr = k / 9, kc = k % 9;
                    if (kr == r || kc == c || (kr / 3 * 3 == br && kc / 3 * 3 == bc)) return false;
                }
            }
            return true;
        }

        static int fillBudget;

        static SudokuPuzzle GenerateOnce(Difficulty difficulty)
        {
            var p = new SudokuPuzzle();
            var grid = new int[81];
            fillBudget = int.MaxValue;
            Fill(grid);
            Array.Copy(grid, p.Solution, 81);
            Array.Copy(grid, p.Givens, 81);

            var order = new List<int>(81);
            for (int i = 0; i < 81; i++) order.Add(i);
            Shuffle(order);

            int clues = 81;
            int target = DifficultyInfo.Clues(difficulty);
            foreach (int idx in order)
            {
                if (clues <= target) break;
                int backup = p.Givens[idx];
                p.Givens[idx] = 0;
                var copy = (int[])p.Givens.Clone();
                if (CountSolutions(copy, 2) != 1)
                    p.Givens[idx] = backup; // quitarla rompe la unicidad
                else
                    clues--;
            }
            return p;
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        // Rellena un tablero completo con backtracking aleatorio.
        static bool Fill(int[] g)
        {
            if (--fillBudget < 0) return false;
            int best = -1, bestCount = 10;
            int bestMask = 0;
            for (int i = 0; i < 81; i++)
            {
                if (g[i] != 0) continue;
                int mask = Candidates(g, i);
                int c = PopCount(mask);
                if (c < bestCount)
                {
                    bestCount = c; best = i; bestMask = mask;
                    if (c <= 1) break;
                }
            }
            if (best < 0) return true;
            if (bestCount == 0) return false;

            var nums = new List<int>(9);
            for (int n = 1; n <= 9; n++)
                if ((bestMask & (1 << n)) != 0) nums.Add(n);
            Shuffle(nums);
            foreach (int n in nums)
            {
                g[best] = n;
                if (Fill(g)) return true;
            }
            g[best] = 0;
            return false;
        }

        // Cuenta soluciones hasta 'limit' (modifica g).
        static int CountSolutions(int[] g, int limit)
        {
            int best = -1, bestCount = 10, bestMask = 0;
            for (int i = 0; i < 81; i++)
            {
                if (g[i] != 0) continue;
                int mask = Candidates(g, i);
                int c = PopCount(mask);
                if (c < bestCount)
                {
                    bestCount = c; best = i; bestMask = mask;
                    if (c <= 1) break;
                }
            }
            if (best < 0) return 1;
            if (bestCount == 0) return 0;

            int total = 0;
            for (int n = 1; n <= 9; n++)
            {
                if ((bestMask & (1 << n)) == 0) continue;
                g[best] = n;
                total += CountSolutions(g, limit - total);
                if (total >= limit) break;
            }
            g[best] = 0;
            return total;
        }

        // Máscara de candidatos (bit n activo = n posible).
        static int Candidates(int[] g, int idx)
        {
            int r = idx / 9, c = idx % 9;
            int used = 0;
            for (int k = 0; k < 9; k++)
            {
                used |= 1 << g[r * 9 + k];
                used |= 1 << g[k * 9 + c];
            }
            int br = r / 3 * 3, bc = c / 3 * 3;
            for (int dr = 0; dr < 3; dr++)
                for (int dc = 0; dc < 3; dc++)
                    used |= 1 << g[(br + dr) * 9 + bc + dc];
            int mask = 0;
            for (int n = 1; n <= 9; n++)
                if ((used & (1 << n)) == 0) mask |= 1 << n;
            return mask;
        }

        static int PopCount(int v)
        {
            int c = 0;
            while (v != 0) { v &= v - 1; c++; }
            return c;
        }
    }
}
