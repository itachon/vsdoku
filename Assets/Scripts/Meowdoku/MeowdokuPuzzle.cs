using System;
using System.Collections.Generic;

namespace VSDoku
{
    /// <summary>
    /// Un tablero de Meowdoku: N×N dividido en N zonas de color. Hay que poner un gato en cada fila, columna
    /// y zona, sin que dos gatos se toquen (tampoco en diagonal). La solución es única y se llega a ella
    /// razonando, sin adivinar.
    /// </summary>
    public class MeowdokuPuzzle
    {
        public int Size;
        public int[] Region;   // casilla -> zona (0..N-1)
        public int[] Solution; // fila -> columna del gato
        public int Tier;       // técnica más difícil que hace falta (1..4)

        public bool IsCat(int cell) => Solution[cell / Size] == cell % Size;

        public static int SizeFor(Difficulty d) => 5 + (int)d; // 5×5 … 10×10

        // Técnicas que exige cada nivel (ver Rate).
        public static int MinTier(Difficulty d) => new[] { 1, 2, 2, 3, 3, 4 }[(int)d];
        public static int MaxTier(Difficulty d) => new[] { 1, 2, 2, 3, 4, 4 }[(int)d];

        public static MeowdokuPuzzle Generate(Difficulty d, Random rng = null)
        {
            rng = rng ?? new Random();
            int min = MinTier(d), max = MaxTier(d), smallest = MinRegion(d);
            MeowdokuPuzzle best = null;
            int bestMiss = int.MaxValue;
            for (int attempt = 0; attempt < 4000; attempt++)
            {
                var p = TryBuild(SizeFor(d), smallest, rng);
                if (p == null || !p.Balanced(MaxSingles(d))) continue;
                int miss = p.Tier < min ? min - p.Tier : p.Tier > max ? p.Tier - max : 0;
                if (miss < bestMiss) { best = p; bestMiss = miss; }
                if (miss == 0) break;
            }
            return best;
        }

        // Zonas de una sola casilla permitidas (cada una regala un gato y la partida siempre empieza igual):
        // solo en los niveles fáciles.
        public static int MaxSingles(Difficulty d) => d == Difficulty.MuyFacil ? 2 : d <= Difficulty.Medio ? 1 : 0;

        // Tamaño mínimo de una zona.
        public static int MinRegion(Difficulty d) => d <= Difficulty.Medio ? 1 : 2;

        public int RegionSize(int region)
        {
            int count = 0;
            foreach (int r in Region) if (r == region) count++;
            return count;
        }

        /// <summary>Sin zonas gigantes (más de 3·N casillas) ni demasiadas de una sola casilla.</summary>
        public bool Balanced(int maxSingles)
        {
            var size = new int[Size];
            foreach (int r in Region) size[r]++;
            int singles = 0;
            foreach (int s in size)
            {
                if (s > 3 * Size) return false;
                if (s == 1) singles++;
            }
            return singles <= maxSingles;
        }

        // Un intento: solución al azar, zonas que crecen desde cada gato y retoques hasta que sea única.
        static MeowdokuPuzzle TryBuild(int n, int smallest, Random rng)
        {
            var p = new MeowdokuPuzzle { Size = n, Solution = new int[n], Region = new int[n * n] };
            if (!PlaceCats(p.Solution, 0, 0, rng)) return null;
            if (!p.Grow(smallest, rng)) return null;

            for (int step = 0; step < 4 * n * n; step++)
            {
                var found = p.Solve(2);
                if (found.Count == 1)
                {
                    p.Tier = p.Rate();
                    return p.Tier <= 4 ? p : null; // 5 = habría que adivinar
                }
                var other = Same(found[0], p.Solution) ? found[1] : found[0];
                if (!p.Break(other, smallest, rng)) return null;
            }
            return null;
        }

        static bool PlaceCats(int[] sol, int row, int used, Random rng)
        {
            int n = sol.Length;
            if (row == n) return true;
            var cols = new List<int>(n);
            for (int c = 0; c < n; c++)
                if ((used & (1 << c)) == 0 && (row == 0 || Math.Abs(c - sol[row - 1]) > 1)) cols.Add(c);
            while (cols.Count > 0)
            {
                int i = rng.Next(cols.Count), c = cols[i];
                cols.RemoveAt(i);
                sol[row] = c;
                if (PlaceCats(sol, row + 1, used | (1 << c), rng)) return true;
            }
            return false;
        }

        // Cada zona crece con una fuerza distinta: así salen zonas pequeñas (dan pie a deducir) y grandes.
        bool Grow(int smallest, Random rng)
        {
            int n = Size;
            for (int i = 0; i < n * n; i++) Region[i] = -1;
            var power = new double[n];
            for (int r = 0; r < n; r++)
            {
                Region[r * n + Solution[r]] = r;
                double x = rng.NextDouble();
                power[r] = 0.15 + x * x;
            }
            var cells = new List<int>();
            var owner = new List<int>();
            // Primero cada zona llega al tamaño mínimo.
            int left = n * n - n;
            for (int size = 1; size < smallest; size++)
                for (int r = 0; r < n; r++, left--)
                {
                    cells.Clear();
                    for (int i = 0; i < n * n; i++)
                    {
                        if (Region[i] >= 0) continue;
                        foreach (int j in MurdokuPuzzle.Neighbours(i, n))
                            if (Region[j] == r) { cells.Add(i); break; }
                    }
                    if (cells.Count == 0) return false; // quedó encerrada
                    Region[cells[rng.Next(cells.Count)]] = r;
                }
            for (; left > 0; left--)
            {
                cells.Clear(); owner.Clear();
                double total = 0;
                for (int i = 0; i < n * n; i++)
                {
                    if (Region[i] >= 0) continue;
                    foreach (int j in MurdokuPuzzle.Neighbours(i, n))
                        if (Region[j] >= 0) { cells.Add(i); owner.Add(Region[j]); total += power[Region[j]]; }
                }
                double pick = rng.NextDouble() * total;
                int k = 0;
                while (k < cells.Count - 1 && (pick -= power[owner[k]]) > 0) k++;
                Region[cells[k]] = owner[k];
            }
            return true;
        }

        // Elimina la solución sobrante pasando uno de sus gatos a una zona vecina (que ya tiene otro suyo).
        bool Break(int[] other, int smallest, Random rng)
        {
            int n = Size;
            var options = new List<(int cell, int region)>();
            for (int r = 0; r < n; r++)
            {
                if (other[r] == Solution[r]) continue;
                int cell = r * n + other[r];
                foreach (int j in MurdokuPuzzle.Neighbours(cell, n))
                    if (Region[j] != Region[cell]) options.Add((cell, Region[j]));
            }
            while (options.Count > 0)
            {
                int i = rng.Next(options.Count);
                var (cell, region) = options[i];
                options.RemoveAt(i);
                int old = Region[cell];
                Region[cell] = region;
                if (Connected(old) && RegionSize(old) >= smallest) return true;
                Region[cell] = old;
            }
            return false;
        }

        public bool Connected(int region)
        {
            int n = Size, total = 0, start = -1;
            for (int i = 0; i < n * n; i++)
                if (Region[i] == region) { total++; start = i; }
            if (total == 0) return false;
            var seen = new bool[n * n];
            var queue = new Stack<int>();
            queue.Push(start); seen[start] = true;
            int count = 0;
            while (queue.Count > 0)
            {
                int i = queue.Pop();
                count++;
                foreach (int j in MurdokuPuzzle.Neighbours(i, n))
                    if (!seen[j] && Region[j] == region) { seen[j] = true; queue.Push(j); }
            }
            return count == total;
        }

        /// <summary>Hasta 'limit' soluciones (columna del gato de cada fila).</summary>
        public List<int[]> Solve(int limit)
        {
            var found = new List<int[]>();
            Search(new int[Size], 0, 0, 0, limit, found);
            return found;
        }

        void Search(int[] sol, int row, int cols, int regions, int limit, List<int[]> found)
        {
            if (row == Size) { found.Add((int[])sol.Clone()); return; }
            for (int c = 0; c < Size && found.Count < limit; c++)
            {
                int region = Region[row * Size + c];
                if ((cols & (1 << c)) != 0 || (regions & (1 << region)) != 0) continue;
                if (row > 0 && Math.Abs(c - sol[row - 1]) <= 1) continue;
                sol[row] = c;
                Search(sol, row + 1, cols | (1 << c), regions | (1 << region), limit, found);
            }
        }

        /// <summary>true si dos gatos en esas casillas incumplen alguna regla.</summary>
        public bool Clash(int a, int b)
        {
            int n = Size, ra = a / n, ca = a % n, rb = b / n, cb = b % n;
            return ra == rb || ca == cb || Region[a] == Region[b] || (Math.Abs(ra - rb) <= 1 && Math.Abs(ca - cb) <= 1);
        }

        // ---------- Dificultad: resolver como una persona ----------

        // 1: en una fila/columna/zona solo queda una casilla.
        // 2: las casillas de una unidad caen todas dentro de otra (zona en una línea, línea en una zona).
        // 3: 2 o 3 zonas encajadas en 2 o 3 líneas (o al revés).
        // 4: un gato ahí dejaría alguna unidad sin sitio.
        // Devuelve la técnica más alta necesaria, o 5 si con ellas no basta.
        public int Rate()
        {
            int n = Size;
            var open = new bool[n * n];
            for (int i = 0; i < n * n; i++) open[i] = true;
            var done = new bool[3 * n]; // 0..n-1 filas, n..2n-1 columnas, 2n..3n-1 zonas
            int cats = 0, tier = 1;
            while (cats < n)
            {
                if (Single(open, done)) { cats++; continue; }
                int used;
                if (Confined(open, done)) used = 2;
                else if (Groups(open, done)) used = 3;
                else if (Contradiction(open, done)) used = 4;
                else return 5;
                tier = Math.Max(tier, used);
            }
            return tier;
        }

        bool In(int cell, int unit)
        {
            int n = Size;
            return unit < n ? cell / n == unit : unit < 2 * n ? cell % n == unit - n : Region[cell] == unit - 2 * n;
        }

        bool Single(bool[] open, bool[] done)
        {
            int n = Size;
            for (int u = 0; u < 3 * n; u++)
            {
                if (done[u]) continue;
                int count = 0, cell = -1;
                for (int i = 0; i < n * n && count < 2; i++)
                    if (open[i] && In(i, u)) { count++; cell = i; }
                if (count != 1) continue;
                done[cell / n] = done[n + cell % n] = done[2 * n + Region[cell]] = true;
                for (int i = 0; i < n * n; i++)
                    if (Clash(cell, i)) open[i] = false;
                return true;
            }
            return false;
        }

        // Máscara de unidades del tipo 'kind' (0 fila, 1 columna, 2 zona) donde 'unit' aún puede tener su gato.
        int Spread(bool[] open, int unit, int kind)
        {
            int n = Size, mask = 0;
            for (int i = 0; i < n * n; i++)
                if (open[i] && In(i, unit)) mask |= 1 << (kind == 0 ? i / n : kind == 1 ? i % n : Region[i]);
            return mask;
        }

        bool Confined(bool[] open, bool[] done) => Sets(open, done, 1);
        bool Groups(bool[] open, bool[] done) => Sets(open, done, 2) || Sets(open, done, 3);

        // k unidades de un tipo que solo caben en k unidades de otro: esas k quedan reservadas para ellas.
        bool Sets(bool[] open, bool[] done, int k)
        {
            int n = Size;
            for (int from = 0; from < 3; from++)
                for (int to = 0; to < 3; to++)
                {
                    if (from == to || (from != 2 && to != 2)) continue; // filas con columnas no dice nada
                    var units = new List<int>();
                    var masks = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        if (done[from * n + i]) continue;
                        int m = Spread(open, from * n + i, to);
                        if (Bits(m) <= k) { units.Add(from * n + i); masks.Add(m); }
                    }
                    if (units.Count >= k && Combine(open, units, masks, to, k, 0, 0, new List<int>())) return true;
                }
            return false;
        }

        bool Combine(bool[] open, List<int> units, List<int> masks, int to, int k, int start, int union, List<int> chosen)
        {
            if (chosen.Count == k)
            {
                if (Bits(union) != k) return false;
                bool changed = false;
                int n = Size;
                for (int i = 0; i < n * n; i++)
                {
                    int v = to == 0 ? i / n : to == 1 ? i % n : Region[i];
                    if (!open[i] || (union & (1 << v)) == 0) continue;
                    bool inside = false;
                    foreach (int u in chosen) inside |= In(i, u);
                    if (!inside) { open[i] = false; changed = true; }
                }
                return changed;
            }
            for (int i = start; i < units.Count; i++)
            {
                if (Bits(union | masks[i]) > k) continue;
                chosen.Add(units[i]);
                bool ok = Combine(open, units, masks, to, k, i + 1, union | masks[i], chosen);
                chosen.RemoveAt(chosen.Count - 1);
                if (ok) return true;
            }
            return false;
        }

        bool Contradiction(bool[] open, bool[] done)
        {
            int n = Size;
            for (int cell = 0; cell < n * n; cell++)
            {
                if (!open[cell]) continue;
                for (int u = 0; u < 3 * n; u++)
                {
                    if (done[u] || In(cell, u)) continue;
                    bool room = false;
                    for (int i = 0; i < n * n && !room; i++)
                        room = open[i] && In(i, u) && !Clash(cell, i);
                    if (room) continue;
                    open[cell] = false;
                    return true;
                }
            }
            return false;
        }

        static int Bits(int m)
        {
            int c = 0;
            while (m != 0) { m &= m - 1; c++; }
            return c;
        }

        static bool Same(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
