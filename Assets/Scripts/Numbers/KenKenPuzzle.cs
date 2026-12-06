using System;
using System.Collections.Generic;

namespace VSDoku
{
    /// <summary>
    /// KenKen: números de 1 a N sin repetir en fila ni columna; cada jaula da su resultado con su operación.
    /// Genera tableros al azar con solución única.
    /// </summary>
    public class KenKenPuzzle
    {
        public const int None = 0, Add = 1, Sub = 2, Mul = 3, Div = 4;

        public int Size;
        public int[] Cage;       // casilla -> jaula
        public int[] Solution;   // casilla -> número
        public int[] Target, Op; // por jaula

        public static int SizeFor(Difficulty d) => 3 + (int)d; // 3×3 … 8×8

        // Jaulas de una sola casilla permitidas (cada una regala su número).
        public static int MaxSingles(Difficulty d) => d <= Difficulty.Facil ? 3 : d <= Difficulty.Dificil ? 4 : 6;

        public int Singles()
        {
            var size = new int[Target.Length];
            foreach (int k in Cage) size[k]++;
            int singles = 0;
            foreach (int s in size) if (s == 1) singles++;
            return singles;
        }

        public static KenKenPuzzle Generate(Difficulty d, Random rng = null)
        {
            rng = rng ?? new Random();
            int n = SizeFor(d);
            int maxCage = d <= Difficulty.Facil ? 2 : d <= Difficulty.Dificil ? 3 : 4;
            while (true)
            {
                var square = LatinSquare(n, rng);
                var cages = Partition(n, maxCage, rng);
                // Partir jaulas ambiguas hasta que quede una sola solución.
                for (int round = 0; round < n * n; round++)
                {
                    var p = Build(n, square, cages, d, rng);
                    var found = p.Solve(2, 100000);
                    if (found == null) break;
                    if (p.Singles() > MaxSingles(d)) break; // partir más solo regalaría más números
                    if (found.Count == 1) return p;
                    var other = Same(found[0], square) ? found[1] : found[0];
                    var split = new List<int>();
                    foreach (var c in cages)
                        if (c.Count > 1 && c.Exists(i => other[i] != square[i])) split.Add(cages.IndexOf(c));
                    if (split.Count == 0) break;
                    var cage = cages[split[rng.Next(split.Count)]];
                    var differing = cage.FindAll(i => other[i] != square[i]);
                    int cell = differing[rng.Next(differing.Count)];
                    cage.Remove(cell);
                    cages.Add(new List<int> { cell });
                    // la jaula que queda puede haberse partido en dos trozos
                    var rest = new List<int>(cage);
                    cage.Clear();
                    while (rest.Count > 0)
                    {
                        var piece = new List<int> { rest[0] };
                        rest.RemoveAt(0);
                        for (int k = 0; k < piece.Count; k++)
                            foreach (int nb in MurdokuPuzzle.Neighbours(piece[k], n))
                                if (rest.Remove(nb)) piece.Add(nb);
                        if (cage.Count == 0) cage.AddRange(piece);
                        else cages.Add(piece);
                    }
                }
            }
        }

        static bool Same(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static void Shuffle(int[] a, Random rng)
        {
            for (int i = a.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = a[i]; a[i] = a[j]; a[j] = t;
            }
        }

        static int[] LatinSquare(int n, Random rng)
        {
            var rows = new int[n]; var cols = new int[n]; var vals = new int[n];
            for (int i = 0; i < n; i++) rows[i] = cols[i] = vals[i] = i;
            Shuffle(rows, rng); Shuffle(cols, rng); Shuffle(vals, rng);
            var s = new int[n * n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    s[r * n + c] = vals[(rows[r] + cols[c]) % n] + 1;
            return s;
        }

        static List<List<int>> Partition(int n, int maxCage, Random rng)
        {
            var order = new int[n * n];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Shuffle(order, rng);
            var used = new bool[n * n];
            var cages = new List<List<int>>();
            foreach (int start in order)
            {
                if (used[start]) continue;
                int want = maxCage == 2 ? 2 : 2 + rng.Next(maxCage - 1);
                var cage = new List<int> { start };
                used[start] = true;
                while (cage.Count < want)
                {
                    var free = new List<int>();
                    foreach (int i in cage)
                        foreach (int nb in MurdokuPuzzle.Neighbours(i, n))
                            if (!used[nb]) free.Add(nb);
                    if (free.Count == 0) break;
                    int next = free[rng.Next(free.Count)];
                    used[next] = true;
                    cage.Add(next);
                }
                cages.Add(cage);
            }
            // Las casillas que quedaron sueltas se unen a una jaula vecina con sitio.
            foreach (var single in cages.FindAll(c => c.Count == 1))
            {
                if (single.Count != 1) continue; // ya recibió a otra suelta
                foreach (int nb in MurdokuPuzzle.Neighbours(single[0], n))
                {
                    var host = cages.Find(c => c != single && c.Contains(nb));
                    if (host == null || host.Count >= maxCage) continue;
                    host.Add(single[0]);
                    cages.Remove(single);
                    break;
                }
            }
            return cages;
        }

        static KenKenPuzzle Build(int n, int[] square, List<List<int>> cages, Difficulty d, Random rng)
        {
            // la operación de cada jaula depende solo de sus casillas, para que no cambie entre rondas
            var p = new KenKenPuzzle
            {
                Size = n, Solution = square, Cage = new int[n * n],
                Target = new int[cages.Count], Op = new int[cages.Count]
            };
            for (int k = 0; k < cages.Count; k++)
            {
                var c = cages[k];
                int sum = 0, product = 1, max = 0, min = int.MaxValue, key = 0;
                foreach (int i in c)
                {
                    p.Cage[i] = k;
                    sum += square[i]; product *= square[i];
                    max = Math.Max(max, square[i]); min = Math.Min(min, square[i]);
                    key = key * 31 + i;
                }
                key &= int.MaxValue;
                int op;
                if (c.Count == 1) op = None;
                else if (d == Difficulty.MuyFacil) op = Add;
                else if (c.Count == 2 && max % min == 0 && d >= Difficulty.Medio && key % 3 != 0) op = Div;
                else if (c.Count == 2 && key % 3 != 1) op = Sub;
                else op = d >= Difficulty.Facil && key % 2 == 0 ? Mul : Add;
                p.Op[k] = op;
                p.Target[k] = op == None || op == Add ? sum : op == Mul ? product : op == Sub ? max - min : max / min;
            }
            return p;
        }

        public string Label(int cage)
            => Target[cage] + (Op[cage] == Add ? "+" : Op[cage] == Sub ? "−" : Op[cage] == Mul ? "×" : Op[cage] == Div ? "÷" : "");

        /// <summary>Hasta 'limit' soluciones; null si la búsqueda pasa de 'maxNodes'.</summary>
        public List<int[]> Solve(int limit, int maxNodes = int.MaxValue)
        {
            int n = Size;
            var cells = new List<int>[Target.Length];
            for (int k = 0; k < cells.Length; k++) cells[k] = new List<int>();
            for (int i = 0; i < n * n; i++) cells[Cage[i]].Add(i);

            var value = new int[n * n];
            var rows = new int[n];
            var cols = new int[n];
            var found = new List<int[]>();
            int nodes = 0;

            bool Fits(int k)
            {
                int sum = 0, product = 1, max = 0, min = int.MaxValue, empty = 0;
                foreach (int i in cells[k])
                {
                    int v = value[i];
                    if (v == 0) { empty++; continue; }
                    sum += v; product *= v;
                    max = Math.Max(max, v); min = Math.Min(min, v);
                }
                int t = Target[k];
                switch (Op[k])
                {
                    case Add: return empty == 0 ? sum == t : sum + empty <= t && sum + empty * n >= t;
                    case Mul: return empty == 0 ? product == t : t % product == 0;
                    case Sub: return empty > 0 ? max == 0 || max + t <= n || max - t >= 1 : max - min == t;
                    case Div: return empty > 0 ? max == 0 || max * t <= n || max % t == 0 : max == min * t;
                    default: return empty > 0 || sum == t;
                }
            }

            int Options(int i)
            {
                int used = rows[i / n] | cols[i % n], mask = 0;
                for (int v = 1; v <= n; v++)
                {
                    if ((used & 1 << v) != 0) continue;
                    value[i] = v;
                    if (Fits(Cage[i])) mask |= 1 << v;
                }
                value[i] = 0;
                return mask;
            }

            void Search()
            {
                if (found.Count >= limit || ++nodes > maxNodes) return;
                int best = -1, bestMask = 0, bestCount = int.MaxValue;
                for (int i = 0; i < n * n && bestCount > 1; i++)
                {
                    if (value[i] != 0) continue;
                    int mask = Options(i), count = 0;
                    for (int m = mask; m != 0; m &= m - 1) count++;
                    if (count < bestCount) { best = i; bestMask = mask; bestCount = count; }
                }
                if (best < 0) { found.Add((int[])value.Clone()); return; }
                for (int v = 1; v <= n; v++)
                {
                    if ((bestMask & 1 << v) == 0) continue;
                    value[best] = v; rows[best / n] |= 1 << v; cols[best % n] |= 1 << v;
                    Search();
                    value[best] = 0; rows[best / n] &= ~(1 << v); cols[best % n] &= ~(1 << v);
                }
            }

            Search();
            return nodes > maxNodes ? null : found;
        }
    }
}
