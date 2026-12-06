using System;
using System.Collections.Generic;

namespace VSDoku
{
    /// <summary>
    /// Kakuro: cada tramo de casillas blancas suma su pista, con cifras 1-9 sin repetir.
    /// La fila 0 y la columna 0 son siempre negras. Genera tableros al azar con solución única.
    /// </summary>
    public class KakuroPuzzle
    {
        public int Size;             // lado total, con la franja de pistas
        public bool[] White;
        public int[] Solution;       // 0 en las negras
        public int[] Across, Down;   // pista de la casilla negra (0 = ninguna)

        public static int SizeFor(Difficulty d) => 5 + (int)d; // 5×5 … 10×10

        public static KakuroPuzzle Generate(Difficulty d, Random rng = null)
        {
            rng = rng ?? new Random();
            int n = SizeFor(d);
            while (true)
            {
                var white = Pattern(n, rng);
                if (white == null) continue;
                var p = new KakuroPuzzle { Size = n, White = white };
                var solution = p.RandomFill(rng);
                if (solution == null) continue;
                // Cambiar cifras donde hay dos soluciones hasta que quede una.
                for (int round = 0; round < 60; round++)
                {
                    p.SetSolution(solution);
                    var found = p.Solve(2, 4000);
                    if (found == null) break;
                    if (found.Count == 1) return p;
                    var other = Same(found[0], solution) ? found[1] : found[0];
                    var differ = new List<int>();
                    for (int i = 0; i < n * n; i++) if (other[i] != solution[i]) differ.Add(i);
                    if (differ.Count == 0) break;
                    var next = p.Refill(solution, differ[rng.Next(differ.Count)], rng);
                    if (next == null) break;
                    solution = next;
                }
            }
        }

        static bool Same(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // Casillas blancas al azar: tramos de 2 a 9 y todas conectadas.
        static bool[] Pattern(int n, Random rng)
        {
            var white = new bool[n * n];
            for (int r = 1; r < n; r++)
                for (int c = 1; c < n; c++)
                    white[r * n + c] = rng.NextDouble() < 0.72;

            // Los tramos largos hacen ambiguos los tableros grandes: se cortan.
            int maxRun = n <= 7 ? n - 1 : 4;
            for (int line = 1; line < n; line++)
            {
                int h = 0, v = 0;
                for (int k = 1; k < n; k++)
                {
                    int a = line * n + k, b = k * n + line;
                    h = white[a] ? h + 1 : 0;
                    if (h > maxRun) { white[a] = false; h = 0; }
                    v = white[b] ? v + 1 : 0;
                    if (v > maxRun) { white[b] = false; v = 0; }
                }
            }

            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = 0; i < n * n; i++)
                {
                    if (!white[i]) continue;
                    // una casilla sin vecina en horizontal o en vertical formaría un tramo de 1
                    bool h = (i % n > 0 && white[i - 1]) || (i % n < n - 1 && white[i + 1]);
                    bool v = (i >= n && white[i - n]) || (i + n < n * n && white[i + n]);
                    if (!h || !v) { white[i] = false; changed = true; }
                }
            }

            int total = 0, first = -1;
            for (int i = 0; i < n * n; i++)
                if (white[i]) { total++; if (first < 0) first = i; }
            if (total < (n - 1) * (n - 1) * (n <= 7 ? 5 : 4) / 10) return null;

            var seen = new HashSet<int> { first };
            var queue = new Queue<int>();
            queue.Enqueue(first);
            while (queue.Count > 0)
                foreach (int nb in MurdokuPuzzle.Neighbours(queue.Dequeue(), n))
                    if (white[nb] && seen.Add(nb)) queue.Enqueue(nb);
            return seen.Count == total ? white : null;
        }

        /// <summary>Los tramos: la casilla negra de la pista, si es horizontal y sus casillas blancas.</summary>
        public List<(int clue, bool across, List<int> cells)> Runs()
        {
            int n = Size;
            var runs = new List<(int, bool, List<int>)>();
            for (int i = 0; i < n * n; i++)
            {
                if (White[i]) continue;
                var h = new List<int>();
                for (int j = i + 1; j / n == i / n && j < n * n && White[j]; j++) h.Add(j);
                if (h.Count > 0) runs.Add((i, true, h));
                var v = new List<int>();
                for (int j = i + n; j < n * n && White[j]; j += n) v.Add(j);
                if (v.Count > 0) runs.Add((i, false, v));
            }
            return runs;
        }

        void SetSolution(int[] solution)
        {
            Solution = solution;
            Across = new int[Size * Size];
            Down = new int[Size * Size];
            foreach (var run in Runs())
                foreach (int i in run.cells)
                    (run.across ? Across : Down)[run.clue] += solution[i];
        }

        int[] RandomFill(Random rng) => Fill(new int[Size * Size], rng);

        // Rehace la zona alrededor de 'cell' conservando el resto.
        int[] Refill(int[] solution, int cell, Random rng)
        {
            var next = (int[])solution.Clone();
            int old = next[cell];
            foreach (var run in Runs())
                if (run.cells.Contains(cell))
                    foreach (int i in run.cells)
                        if (i == cell || rng.Next(2) == 0) next[i] = 0;
            return Fill(next, rng, cell, old);
        }

        // Completa los ceros sin repetir cifra en un tramo; prefiere cifras extremas (sumas con pocas combinaciones).
        int[] Fill(int[] grid, Random rng, int banCell = -1, int banValue = 0)
        {
            var runs = Runs();
            var of = new List<int>[Size * Size];
            for (int k = 0; k < runs.Count; k++)
                foreach (int i in runs[k].cells) (of[i] ?? (of[i] = new List<int>())).Add(k);
            var used = new int[runs.Count];
            var empty = new List<int>();
            for (int i = 0; i < grid.Length; i++)
            {
                if (!White[i]) continue;
                if (grid[i] == 0) empty.Add(i);
                else foreach (int k in of[i]) used[k] |= 1 << grid[i];
            }

            int nodes = 0;
            bool Place(int at)
            {
                if (at == empty.Count) return true;
                if (++nodes > 5000) return false;
                int cell = empty[at], taken = 0;
                foreach (int k in of[cell]) taken |= used[k];
                var order = new int[9];
                var weight = new double[9];
                for (int v = 1; v <= 9; v++)
                {
                    order[v - 1] = v;
                    weight[v - 1] = rng.NextDouble() * (1 + Math.Abs(v - 5));
                }
                Array.Sort(weight, order);
                for (int j = 8; j >= 0; j--)
                {
                    int v = order[j];
                    if ((taken & 1 << v) != 0 || (cell == banCell && v == banValue)) continue;
                    grid[cell] = v;
                    foreach (int k in of[cell]) used[k] |= 1 << v;
                    if (Place(at + 1)) return true;
                    foreach (int k in of[cell]) used[k] &= ~(1 << v);
                    grid[cell] = 0;
                }
                return false;
            }
            return Place(0) ? grid : null;
        }

        // combos[largo][suma] = conjuntos de cifras (máscaras) que lo cumplen
        static readonly List<int>[,] Combos = BuildCombos();

        static List<int>[,] BuildCombos()
        {
            var t = new List<int>[10, 46];
            for (int a = 0; a < 10; a++)
                for (int b = 0; b < 46; b++) t[a, b] = new List<int>();
            for (int m = 0; m < 512; m++)
            {
                int len = 0, sum = 0;
                for (int v = 1; v <= 9; v++)
                    if ((m & 1 << (v - 1)) != 0) { len++; sum += v; }
                t[len, sum].Add(m << 1);
            }
            return t;
        }

        /// <summary>Hasta 'limit' soluciones según las pistas; null si la búsqueda pasa de 'maxNodes'.</summary>
        public List<int[]> Solve(int limit, int maxNodes = int.MaxValue)
        {
            var runs = Runs();
            var start = new int[Size * Size];
            for (int i = 0; i < start.Length; i++) start[i] = White[i] ? 0x3FE : 0;
            var found = new List<int[]>();
            int nodes = 0;

            // Recorta candidatos con las sumas hasta que nada cambie; false si hay contradicción.
            bool Narrow(int[] dom)
            {
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    foreach (var run in runs)
                    {
                        int sum = (run.across ? Across : Down)[run.clue];
                        var cells = run.cells;
                        int fixedMask = 0, any = 0;
                        foreach (int i in cells)
                        {
                            any |= dom[i];
                            if ((dom[i] & (dom[i] - 1)) != 0) continue;
                            if ((fixedMask & dom[i]) != 0) return false;
                            fixedMask |= dom[i];
                        }
                        int allowed = 0;
                        foreach (int combo in Combos[cells.Count, sum])
                        {
                            if ((combo & fixedMask) != fixedMask || (combo & any) != combo) continue;
                            bool every = true;
                            foreach (int i in cells) if ((dom[i] & combo) == 0) { every = false; break; }
                            if (every) allowed |= combo;
                        }
                        if (allowed == 0) return false;
                        int total = 0, lowSum = 0, highSum = 0;
                        foreach (int i in cells)
                        {
                            lowSum += Low(dom[i]);
                            highSum += High(dom[i]);
                            total++;
                        }
                        foreach (int i in cells)
                        {
                            int d = dom[i] & allowed;
                            if ((dom[i] & (dom[i] - 1)) != 0) d &= ~fixedMask;
                            int othersLow = lowSum - Low(dom[i]), othersHigh = highSum - High(dom[i]);
                            for (int v = 1; v <= 9; v++)
                                if (v + othersLow > sum || v + othersHigh < sum) d &= ~(1 << v);
                            if (d == 0) return false;
                            if (d != dom[i]) { dom[i] = d; changed = true; return Narrow(dom); }
                        }
                    }
                }
                return true;
            }

            void Search(int[] dom)
            {
                if (found.Count >= limit || ++nodes > maxNodes) return;
                if (!Narrow(dom)) return;
                int best = -1, bestCount = 10;
                for (int i = 0; i < dom.Length; i++)
                {
                    int count = 0;
                    for (int m = dom[i]; m != 0; m &= m - 1) count++;
                    if (count > 1 && count < bestCount) { best = i; bestCount = count; }
                }
                if (best < 0)
                {
                    var s = new int[dom.Length];
                    for (int i = 0; i < dom.Length; i++) s[i] = dom[i] == 0 ? 0 : Low(dom[i]);
                    found.Add(s);
                    return;
                }
                for (int v = 1; v <= 9; v++)
                {
                    if ((dom[best] & 1 << v) == 0) continue;
                    var next = (int[])dom.Clone();
                    next[best] = 1 << v;
                    Search(next);
                }
            }

            Search(start);
            return nodes > maxNodes ? null : found;
        }

        static int Low(int mask)
        {
            for (int v = 1; v <= 9; v++) if ((mask & 1 << v) != 0) return v;
            return 0;
        }

        static int High(int mask)
        {
            for (int v = 9; v >= 1; v--) if ((mask & 1 << v) != 0) return v;
            return 0;
        }
    }
}
