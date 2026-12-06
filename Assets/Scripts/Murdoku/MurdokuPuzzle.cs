using System;
using System.Collections.Generic;

namespace VSDoku
{
    public enum ClueKind
    {
        InRoom,        // estaba en la habitación A
        NotInRoom,     // no estaba en la habitación A
        OnObject,      // estaba sobre el objeto A
        BesideObject,  // junto (en cruz y en la misma habitación) al objeto A
        NotBesideObject,
        ByWindow,      // en una casilla con ventana en su pared
        NotByWindow,
        RoomWithWindow,    // en una habitación que tiene alguna ventana
        RoomWithoutWindow,
        InCorner,      // en una esquina de su habitación
        NorthOf,       // en una fila más arriba que la persona A
        SouthOf,
        WestOf,
        EastOf,
        RowsNorth,     // exactamente B filas al norte de la persona A
        ColsWest,      // exactamente B columnas al oeste de la persona A
        SameRoom,      // en la misma habitación que la persona A
        OtherRoom,     // en distinta habitación que la persona A
        Alone,         // no había nadie más en su habitación
        Accompanied,   // había al menos otra persona en su habitación
    }

    public struct Clue
    {
        public int Person;
        public ClueKind Kind;
        public int A, B;
    }

    /// <summary>
    /// Un caso de Murdoku: plano N×N con habitaciones y objetos, N personas (la última es la víctima),
    /// una por fila y por columna. El asesino es quien se quedó a solas con la víctima en su habitación.
    /// Cada (nivel, variación) genera siempre el mismo caso, con solución única.
    /// </summary>
    public class MurdokuPuzzle
    {
        public const int Variations = 30; // 3 rondas por los 10 escenarios

        public Difficulty Level;
        public int Variation;
        public MurdokuScenario Scenario;
        public int Size;
        public int[] Room;          // casilla -> habitación
        public string[] RoomNames;
        public int[] Object;        // casilla -> índice en MurdokuScenario.Objects, -1 = vacía
        public int[] Window;        // casilla -> pared exterior con ventana (0 N, 1 S, 2 O, 3 E), -1 = sin ventana
        public string[] People;     // el último es la víctima
        public int[] Solution;      // persona -> casilla
        public int Murderer;
        public List<Clue> Clues;

        public int Victim => Size - 1;
        public bool Blocked(int cell) => Object[cell] >= 0 && !Scenario.Objects[Object[cell]].Walkable;

        public static int SizeFor(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.MuyFacil: return 5;
                case Difficulty.Facil: return 6;
                case Difficulty.Medio: return 7;
                case Difficulty.Dificil: return 8;
                default: return 9;
            }
        }

        // ---------- Generación ----------

        public static MurdokuPuzzle Generate(Difficulty level, int variation)
        {
            if (variation < 0 || variation >= Variations) throw new ArgumentOutOfRangeException(nameof(variation));
            // Se empieza en el intento que ya se sabe que sale bien: los anteriores solo gastan tiempo.
            for (int attempt = FirstAttempt[(int)level * Variations + variation]; attempt < 2000; attempt++)
            {
                var p = TryGenerate(level, variation, attempt);
                if (p != null) return p;
            }
            throw new InvalidOperationException("No se pudo generar el caso " + level + " #" + variation);
        }

        // Primer intento válido de cada (nivel, variación). Si cambias el generador, recalcúlalo:
        // el test MurdokuTests.FirstAttemptTableIsUpToDate indica los valores nuevos.
        internal static readonly int[] FirstAttempt =
        {
            // Muy fácil
            0, 0, 0, 1, 0, 0, 7, 0, 2, 3,
            0, 0, 0, 0, 0, 0, 1, 1, 0, 0,
            3, 0, 0, 1, 1, 0, 3, 0, 1, 0,
            // Fácil
            0, 2, 0, 1, 1, 1, 1, 0, 2, 0,
            5, 0, 1, 5, 1, 2, 0, 1, 0, 2,
            1, 0, 0, 1, 3, 0, 0, 0, 1, 3,
            // Medio
            0, 0, 5, 1, 1, 0, 1, 0, 1, 1,
            0, 0, 1, 0, 0, 1, 0, 0, 0, 0,
            0, 0, 2, 0, 0, 0, 2, 0, 0, 2,
            // Difícil
            0, 0, 0, 0, 1, 0, 0, 0, 0, 0,
            0, 1, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 2,
            // Experto
            0, 1, 0, 1, 6, 5, 5, 4, 0, 6,
            1, 1, 7, 1, 0, 2, 0, 6, 2, 6,
            2, 0, 4, 0, 0, 5, 4, 4, 0, 2,
            // Imposible
            22, 137, 30, 4, 23, 35, 67, 56, 25, 18,
            135, 55, 206, 37, 20, 26, 125, 38, 48, 40,
            62, 0, 8, 60, 23, 122, 12, 44, 71, 92,
        };

        internal static MurdokuPuzzle TryGenerate(Difficulty level, int variation, int attempt)
        {
            // Cada ronda repite escenarios con otra semilla; la primera conserva sus casos de siempre.
            int scenario = variation % MurdokuScenario.All.Length, round = variation / MurdokuScenario.All.Length;
            var rng = new MurdokuRng((uint)(1 + (int)level + scenario * 6 + attempt * 60 + round * 1000003));
            var sc = MurdokuScenario.All[scenario];
            int n = SizeFor(level);
            var p = new MurdokuPuzzle { Level = level, Variation = variation, Scenario = sc, Size = n };

            int rooms = n <= 5 ? 4 : n <= 7 ? 5 : 6;
            p.Room = BuildRooms(n, rooms, rng);
            var names = new List<string>(sc.Rooms);
            rng.Shuffle(names);
            p.RoomNames = names.GetRange(0, rooms).ToArray();

            // Objetos: ~28 % del plano; solo los transitables admiten una persona encima.
            p.Object = new int[n * n];
            for (int i = 0; i < n * n; i++) p.Object[i] = -1;
            var order = Range(n * n);
            rng.Shuffle(order);
            int count = n * n * 28 / 100;
            for (int k = 0; k < count; k++) p.Object[order[k]] = rng.Next(sc.Objects.Length);

            p.Window = PlaceWindows(p, rng);

            var people = new List<string>(sc.People);
            rng.Shuffle(people);
            p.People = people.GetRange(0, n - 1).ToArray();
            Array.Resize(ref p.People, n);
            p.People[n - 1] = sc.Victim;

            if (!PlacePeople(p, rng)) return null;
            return BuildClues(p, rng) ? p : null;
        }

        // N-1 ventanas en las paredes exteriores, siempre en casillas donde puede haber alguien.
        static int[] PlaceWindows(MurdokuPuzzle p, MurdokuRng rng)
        {
            int n = p.Size;
            var edges = Range(4 * n);
            rng.Shuffle(edges);
            var window = new int[n * n];
            for (int i = 0; i < n * n; i++) window[i] = -1;
            int left = n - 1;
            foreach (int e in edges)
            {
                if (left == 0) break;
                int side = e / n, k = e % n;
                int cell = side == 0 ? k : side == 1 ? n * (n - 1) + k : side == 2 ? k * n : k * n + n - 1;
                if (window[cell] >= 0 || p.Blocked(cell)) continue;
                window[cell] = side;
                left--;
            }
            return window;
        }

        // Habitaciones conectadas: semillas al azar que crecen casilla a casilla.
        static int[] BuildRooms(int n, int rooms, MurdokuRng rng)
        {
            var room = new int[n * n];
            for (int i = 0; i < n * n; i++) room[i] = -1;
            var cells = Range(n * n);
            rng.Shuffle(cells);
            for (int r = 0; r < rooms; r++) room[cells[r]] = r;

            var size = new int[rooms];
            for (int r = 0; r < rooms; r++) size[r] = 1;
            for (int left = n * n - rooms; left > 0; left--)
            {
                // crece la habitación más pequeña que aún tenga hueco al lado
                var frontier = new List<int>();
                int best = int.MaxValue, pick = -1;
                for (int r = 0; r < rooms; r++)
                {
                    if (size[r] >= best) continue;
                    var f = new List<int>();
                    for (int i = 0; i < n * n; i++)
                    {
                        if (room[i] >= 0) continue;
                        foreach (int j in Neighbours(i, n))
                            if (room[j] == r) { f.Add(i); break; }
                    }
                    if (f.Count > 0) { best = size[r]; pick = r; frontier = f; }
                }
                room[frontier[rng.Next(frontier.Count)]] = pick;
                size[pick]++;
            }
            return room;
        }

        // Una persona por fila y columna, y la habitación de la víctima con exactamente otra persona.
        static bool PlacePeople(MurdokuPuzzle p, MurdokuRng rng)
        {
            int n = p.Size;
            var cols = Range(n);
            for (int attempt = 0; attempt < 300; attempt++)
            {
                rng.Shuffle(cols);
                bool ok = true;
                for (int r = 0; r < n && ok; r++) ok = !p.Blocked(r * n + cols[r]);
                if (!ok) continue;

                var count = new int[p.RoomNames.Length];
                for (int r = 0; r < n; r++) count[p.Room[r * n + cols[r]]]++;
                var victimRows = new List<int>();
                for (int r = 0; r < n; r++)
                    if (count[p.Room[r * n + cols[r]]] == 2) victimRows.Add(r);
                if (victimRows.Count == 0) continue;

                int vr = victimRows[rng.Next(victimRows.Count)];
                var rows = Range(n);
                rows.Remove(vr);
                rng.Shuffle(rows);
                p.Solution = new int[n];
                for (int i = 0; i < n - 1; i++) p.Solution[i] = rows[i] * n + cols[rows[i]];
                p.Solution[n - 1] = vr * n + cols[vr];
                int vroom = p.Room[p.Solution[n - 1]];
                for (int i = 0; i < n - 1; i++)
                    if (p.Room[p.Solution[i]] == vroom) p.Murderer = i;
                return true;
            }
            return false;
        }

        // Preferencia de cada tipo de pista según el nivel (mayor = se elige antes; 0 = no se usa).
        static int Weight(ClueKind k, Difficulty d)
        {
            int l = (int)d;
            switch (k)
            {
                case ClueKind.OnObject: return new[] { 9, 8, 6, 4, 3, 1 }[l];
                case ClueKind.InRoom: return new[] { 10, 8, 6, 4, 2, 1 }[l];
                case ClueKind.BesideObject: return new[] { 6, 8, 8, 6, 4, 3 }[l];
                case ClueKind.InCorner: return new[] { 0, 2, 4, 4, 4, 3 }[l];
                case ClueKind.ByWindow: return new[] { 8, 8, 7, 6, 4, 3 }[l];
                case ClueKind.NotByWindow: return new[] { 0, 0, 1, 3, 6, 8 }[l];
                case ClueKind.RoomWithWindow: return new[] { 1, 1, 2, 2, 2, 2 }[l];
                case ClueKind.RoomWithoutWindow: return new[] { 1, 3, 4, 4, 5, 5 }[l];
                case ClueKind.NorthOf:
                case ClueKind.SouthOf:
                case ClueKind.WestOf:
                case ClueKind.EastOf: return new[] { 1, 2, 4, 5, 6, 6 }[l];
                case ClueKind.RowsNorth:
                case ClueKind.ColsWest: return new[] { 0, 2, 3, 5, 5, 4 }[l];
                case ClueKind.SameRoom: return new[] { 0, 2, 4, 6, 7, 7 }[l];
                case ClueKind.OtherRoom: return new[] { 0, 0, 2, 3, 5, 7 }[l];
                case ClueKind.Alone:
                case ClueKind.Accompanied: return new[] { 0, 1, 3, 4, 5, 7 }[l];
                case ClueKind.NotInRoom:
                case ClueKind.NotBesideObject: return new[] { 0, 0, 1, 3, 6, 9 }[l];
                default: return 0;
            }
        }

        // Pistas extra (redundantes) que se regalan en los niveles fáciles.
        static int ExtraClues(Difficulty d) => d == Difficulty.MuyFacil ? 3 : d == Difficulty.Facil ? 2 : d == Difficulty.Medio ? 1 : 0;

        static bool IsWindow(ClueKind k) => k >= ClueKind.ByWindow && k <= ClueKind.RoomWithoutWindow;

        static bool BuildClues(MurdokuPuzzle p, MurdokuRng rng)
        {
            // Todas las afirmaciones verdaderas sobre los sospechosos, con una puntuación aleatoria ponderada.
            var pool = new List<(int score, int order, Clue clue)>();
            foreach (var c in AllClues(p))
            {
                if (!p.Holds(c, p.Solution)) continue;
                int w = Weight(c.Kind, p.Level);
                if (w > 0) pool.Add((w * (200 + rng.Next(1000)), pool.Count, c));
            }
            pool.Sort((a, b) => a.score != b.score ? b.score - a.score : a.order - b.order); // orden total: igual en todo runtime

            // 0) las ventanas cuentan en todos los casos: uno o dos sospechosos empiezan con una pista de ventana.
            // 1) una pista por sospechoso; 2) añadir hasta que la solución sea única.
            var clues = new List<Clue>();
            var used = new bool[pool.Count];
            int windows = p.Size <= 6 ? 1 : 2;
            for (int i = 0; i < pool.Count && windows > 0; i++)
            {
                var c = pool[i].clue;
                if (!IsWindow(c.Kind) || Count(clues, c.Person) > 0) continue;
                clues.Add(c);
                used[i] = true;
                windows--;
            }
            for (int person = 0; person < p.Size - 1; person++)
            {
                if (Count(clues, person) > 0) continue;
                for (int i = 0; i < pool.Count; i++)
                    if (pool[i].clue.Person == person) { clues.Add(pool[i].clue); used[i] = true; break; }
            }
            if (clues.Count < p.Size - 1) return false;

            var found = new List<int[]>();
            while (true)
            {
                found.Clear();
                bool proven = p.Solve(clues, 2, found);
                if (proven && found.Count == 1) break;
                // Otra solución que haya que descartar; si no se encontró ninguna, vale cualquier pista nueva.
                int[] other = null;
                foreach (var f in found) if (!Same(f, p.Solution)) other = f;
                int add = -1;
                // Primero entre quienes tienen menos de 3 pistas; el paso 3 elimina luego las que sobren.
                for (int cap = 3; cap <= 6 && add < 0; cap += 3)
                    for (int i = 0; i < pool.Count && add < 0; i++)
                        if (!used[i] && (other == null || !p.Holds(pool[i].clue, other)) && Count(clues, pool[i].clue.Person) < cap) add = i;
                if (add < 0) return false;
                used[add] = true;
                clues.Add(pool[add].clue);
            }

            // 3) quitar pistas sobrantes (empezando por las menos deseadas) sin dejar a nadie sin ninguna.
            for (int i = clues.Count - 1; i >= 0; i--)
            {
                if (Count(clues, clues[i].Person) < 2 || IsWindow(clues[i].Kind)) continue;
                var c = clues[i];
                clues.RemoveAt(i);
                if (p.CountSolutions(clues) != 1) clues.Insert(i, c);
            }

            for (int person = 0; person < p.Size - 1; person++)
                if (Count(clues, person) > 3) return false;

            // 4) regalar algunas pistas en los niveles fáciles.
            int extra = ExtraClues(p.Level);
            for (int i = 0; i < pool.Count && extra > 0; i++)
            {
                var c = pool[i].clue;
                if (used[i] || Count(clues, c.Person) >= 2) continue;
                clues.Add(c);
                extra--;
            }

            // Las ventanas tienen que hacer falta: sin sus pistas el caso no puede quedar resuelto.
            if (p.CountSolutions(clues.FindAll(c => !IsWindow(c.Kind))) == 1) return false;

            clues.Sort((a, b) => a.Person.CompareTo(b.Person));
            p.Clues = clues;
            return true;
        }

        static IEnumerable<Clue> AllClues(MurdokuPuzzle p)
        {
            for (int person = 0; person < p.Size - 1; person++)
            {
                Clue C(ClueKind k, int a = 0, int b = 0) => new Clue { Person = person, Kind = k, A = a, B = b };
                for (int r = 0; r < p.RoomNames.Length; r++)
                {
                    yield return C(ClueKind.InRoom, r);
                    yield return C(ClueKind.NotInRoom, r);
                }
                for (int o = 0; o < p.Scenario.Objects.Length; o++)
                {
                    if (!p.HasObject(o)) continue;
                    if (p.Scenario.Objects[o].Walkable) yield return C(ClueKind.OnObject, o);
                    yield return C(ClueKind.BesideObject, o);
                    yield return C(ClueKind.NotBesideObject, o);
                }
                yield return C(ClueKind.ByWindow);
                yield return C(ClueKind.NotByWindow);
                yield return C(ClueKind.RoomWithWindow);
                yield return C(ClueKind.RoomWithoutWindow);
                yield return C(ClueKind.InCorner);
                yield return C(ClueKind.Alone);
                yield return C(ClueKind.Accompanied);
                for (int other = 0; other < p.Size; other++)
                {
                    if (other == person) continue;
                    yield return C(ClueKind.NorthOf, other);
                    yield return C(ClueKind.SouthOf, other);
                    yield return C(ClueKind.WestOf, other);
                    yield return C(ClueKind.EastOf, other);
                    for (int d = 1; d <= 3; d++)
                    {
                        yield return C(ClueKind.RowsNorth, other, d);
                        yield return C(ClueKind.ColsWest, other, d);
                    }
                    // sobre la víctima no: «misma habitación» delataría al asesino
                    if (other == p.Victim) continue;
                    yield return C(ClueKind.SameRoom, other);
                    yield return C(ClueKind.OtherRoom, other);
                }
            }
        }

        bool HasObject(int o)
        {
            foreach (int x in Object) if (x == o) return true;
            return false;
        }

        // ---------- Evaluación de pistas ----------

        static bool IsUnary(ClueKind k) => k <= ClueKind.InCorner;
        static bool IsPair(ClueKind k) => k >= ClueKind.NorthOf && k <= ClueKind.OtherRoom;

        bool UnaryHolds(Clue c, int cell)
        {
            switch (c.Kind)
            {
                case ClueKind.InRoom: return Room[cell] == c.A;
                case ClueKind.NotInRoom: return Room[cell] != c.A;
                case ClueKind.OnObject: return Object[cell] == c.A;
                case ClueKind.BesideObject: return Beside(cell, c.A);
                case ClueKind.NotBesideObject: return !Beside(cell, c.A);
                case ClueKind.InCorner: return IsCorner(cell);
                case ClueKind.ByWindow: return Window[cell] >= 0;
                case ClueKind.NotByWindow: return Window[cell] < 0;
                case ClueKind.RoomWithWindow: return HasWindow(Room[cell]);
                case ClueKind.RoomWithoutWindow: return !HasWindow(Room[cell]);
                default: return true;
            }
        }

        bool PairHolds(Clue c, int me, int other)
        {
            int n = Size, r = me / n, col = me % n, r2 = other / n, col2 = other % n;
            switch (c.Kind)
            {
                case ClueKind.NorthOf: return r < r2;
                case ClueKind.SouthOf: return r > r2;
                case ClueKind.WestOf: return col < col2;
                case ClueKind.EastOf: return col > col2;
                case ClueKind.RowsNorth: return r2 - r == c.B;
                case ClueKind.ColsWest: return col2 - col == c.B;
                case ClueKind.SameRoom: return Room[me] == Room[other];
                case ClueKind.OtherRoom: return Room[me] != Room[other];
                default: return true;
            }
        }

        /// <summary>true si la pista se cumple con las personas colocadas así (persona -> casilla).</summary>
        public bool Holds(Clue c, int[] at)
        {
            int me = at[c.Person];
            if (IsUnary(c.Kind)) return UnaryHolds(c, me);
            if (IsPair(c.Kind)) return PairHolds(c, me, at[c.A]);
            int others = 0;
            for (int i = 0; i < at.Length; i++)
                if (i != c.Person && Room[at[i]] == Room[me]) others++;
            return c.Kind == ClueKind.Alone ? others == 0 : others > 0;
        }

        /// <summary>Junto = arriba, abajo, izquierda o derecha, dentro de la misma habitación.</summary>
        public bool Beside(int cell, int obj)
        {
            foreach (int j in Neighbours(cell, Size))
                if (Object[j] == obj && Room[j] == Room[cell]) return true;
            return false;
        }

        bool HasWindow(int room)
        {
            for (int i = 0; i < Window.Length; i++)
                if (Window[i] >= 0 && Room[i] == room) return true;
            return false;
        }

        // Esquina: la habitación se corta en un lado vertical y en uno horizontal.
        bool IsCorner(int cell)
        {
            int n = Size, r = cell / n, c = cell % n;
            bool wallV = r == 0 || r == n - 1 || Room[cell - n] != Room[cell] || Room[cell + n] != Room[cell];
            bool wallH = c == 0 || c == n - 1 || Room[cell - 1] != Room[cell] || Room[cell + 1] != Room[cell];
            return wallV && wallH;
        }

        // ---------- Solucionador ----------

        public int CountSolutions(List<Clue> clues)
        {
            var found = new List<int[]>();
            return Solve(clues, 2, found) ? found.Count : 2; // sin terminar la búsqueda = no demostrado único
        }

        /// <summary>
        /// Busca hasta 'limit' soluciones. Los dominios son una máscara de columnas por fila; se asigna
        /// primero a quien tiene menos casillas posibles y se recortan las del resto.
        /// </summary>
        /// <returns>false si se agotó el presupuesto antes de terminar.</returns>
        public bool Solve(List<Clue> clues, int limit, List<int[]> found)
        {
            int n = Size;
            var s = new SearchState
            {
                Clues = clues, Limit = limit, Found = found, Budget = 60000,
                At = new int[n],
                Allowed = new int[n][],
                RoomCols = new int[RoomNames.Length * n],
                Dom = new int[n + 1][],
            };
            for (int i = 0; i <= n; i++) s.Dom[i] = new int[n * n]; // [persona * n + fila] = columnas posibles
            for (int i = 0; i < n; i++) s.At[i] = -1;
            for (int cell = 0; cell < n * n; cell++) s.RoomCols[Room[cell] * n + cell / n] |= 1 << (cell % n);
            foreach (var c in clues) if (c.Kind == ClueKind.Alone) s.AloneMask |= 1 << c.Person;

            for (int person = 0; person < n; person++)
                for (int cell = 0; cell < n * n; cell++)
                {
                    if (Blocked(cell)) continue;
                    bool ok = true;
                    foreach (var c in clues)
                        if (c.Person == person && IsUnary(c.Kind) && !UnaryHolds(c, cell)) { ok = false; break; }
                    if (ok) s.Dom[0][person * n + cell / n] |= 1 << (cell % n);
                }

            // Allowed[q][casilla de q * n*n + p*n + fila] = columnas que le quedan a p según las pistas entre ambos.
            for (int q = 0; q < n; q++)
            {
                var table = s.Allowed[q] = new int[n * n * n * n];
                for (int i = 0; i < table.Length; i++) table[i] = (1 << n) - 1;
            }
            foreach (var c in clues)
            {
                if (!IsPair(c.Kind)) continue;
                for (int a = 0; a < n * n; a++)
                    for (int b = 0; b < n * n; b++)
                    {
                        if (PairHolds(c, a, b)) continue;
                        // c.Person en 'a' y c.A en 'b' es imposible
                        s.Allowed[c.A][b * n * n + c.Person * n + a / n] &= ~(1 << (a % n));
                        s.Allowed[c.Person][a * n * n + c.A * n + b / n] &= ~(1 << (b % n));
                    }
            }

            Search(s, 0);
            return s.Budget >= 0;
        }

        class SearchState
        {
            public List<Clue> Clues;
            public List<int[]> Found;
            public int Limit, Budget, AloneMask;
            public int[] At, RoomCols;
            public int[][] Dom, Allowed;
        }

        void Search(SearchState s, int placed)
        {
            int n = Size;
            if (--s.Budget < 0) return;
            if (placed == n)
            {
                if (VictimOk(s.At) && RoomCluesOk(s.Clues, s.At)) s.Found.Add((int[])s.At.Clone());
                return;
            }

            var dom = s.Dom[placed];
            int best = -1, bestCount = int.MaxValue;
            for (int p = 0; p < n; p++)
            {
                if (s.At[p] >= 0) continue;
                int count = 0;
                for (int r = 0; r < n; r++)
                    for (int m = dom[p * n + r]; m != 0; m &= m - 1) count++;
                if (count < bestCount) { best = p; bestCount = count; }
            }
            if (bestCount == 0) return;

            for (int r = 0; r < n; r++)
            {
                for (int m = dom[best * n + r]; m != 0; m &= m - 1)
                {
                    int col = 0;
                    while ((m & (1 << col)) == 0) col++;
                    int cell = r * n + col;
                    s.At[best] = cell;
                    if (Prune(s, dom, s.Dom[placed + 1], best, cell)) Search(s, placed + 1);
                    s.At[best] = -1;
                    if (s.Found.Count >= s.Limit || s.Budget < 0) return;
                }
            }
        }

        // Copia en 'next' los dominios tras colocar a 'person' en 'cell'; false si alguien se queda sin sitio.
        bool Prune(SearchState s, int[] dom, int[] next, int person, int cell)
        {
            int n = Size, row = cell / n, colBit = 1 << (cell % n), rooms = RoomNames.Length;
            var at = s.At;

            // Reglas de habitación: «a solas» y la víctima, que solo puede compartirla con una persona.
            int taken = 0, once = 0, full = 0, closed = 0;
            for (int i = 0; i < n; i++)
            {
                if (at[i] < 0) continue;
                int bit = 1 << Room[at[i]];
                taken |= bit;
                if (i == Victim) continue;
                full |= once & bit;
                once |= bit;
            }
            for (int i = 0; i < n; i++)
            {
                if (at[i] < 0 || (s.AloneMask & (1 << i)) == 0) continue;
                for (int j = 0; j < n; j++)
                    if (j != i && at[j] >= 0 && Room[at[j]] == Room[at[i]]) return false;
                closed |= 1 << Room[at[i]];
            }
            if (at[Victim] >= 0)
            {
                int bit = 1 << Room[at[Victim]];
                if ((full & bit) != 0) return false;
                if ((once & bit) != 0) closed |= bit;
            }

            var allowed = s.Allowed[person];
            for (int p = 0; p < n; p++)
            {
                if (at[p] >= 0) continue;
                int banned = closed;
                if (p == Victim) banned |= full;
                if ((s.AloneMask & (1 << p)) != 0) banned |= taken;
                int any = 0;
                for (int r = 0; r < n; r++)
                {
                    int m = r == row ? 0 : dom[p * n + r] & ~colBit & allowed[cell * n * n + p * n + r];
                    for (int room = 0; room < rooms && m != 0; room++)
                        if ((banned & (1 << room)) != 0) m &= ~s.RoomCols[room * n + r];
                    next[p * n + r] = m;
                    any |= m;
                }
                if (any == 0) return false;
            }
            return true;
        }

        bool VictimOk(int[] at)
        {
            int count = 0;
            for (int i = 0; i < at.Length - 1; i++)
                if (Room[at[i]] == Room[at[Victim]]) count++;
            return count == 1;
        }

        bool RoomCluesOk(List<Clue> clues, int[] at)
        {
            foreach (var c in clues)
                if ((c.Kind == ClueKind.Alone || c.Kind == ClueKind.Accompanied) && !Holds(c, at)) return false;
            return true;
        }

        // ---------- Texto ----------

        public string Describe(Clue c)
        {
            string who = c.A >= 0 && c.A < People.Length ? People[c.A] : "";
            switch (c.Kind)
            {
                case ClueKind.InRoom: return "Estaba en " + RoomNames[c.A] + ".";
                case ClueKind.NotInRoom: return "No estaba en " + RoomNames[c.A] + ".";
                case ClueKind.OnObject: return "Estaba sobre " + Scenario.Objects[c.A].Phrase + ".";
                case ClueKind.BesideObject: return "Estaba junto a " + Scenario.Objects[c.A].Phrase + ".";
                case ClueKind.NotBesideObject: return "No estaba junto a " + Scenario.Objects[c.A].Phrase + ".";
                case ClueKind.InCorner: return "Estaba en un rincón de su habitación.";
                case ClueKind.ByWindow: return "Estaba junto a una ventana.";
                case ClueKind.NotByWindow: return "No estaba junto a ninguna ventana.";
                case ClueKind.RoomWithWindow: return "En su habitación había alguna ventana.";
                case ClueKind.RoomWithoutWindow: return "Su habitación no tenía ventanas.";
                case ClueKind.NorthOf: return "Estaba más al norte que " + who + ".";
                case ClueKind.SouthOf: return "Estaba más al sur que " + who + ".";
                case ClueKind.WestOf: return "Estaba más al oeste que " + who + ".";
                case ClueKind.EastOf: return "Estaba más al este que " + who + ".";
                case ClueKind.RowsNorth: return "Estaba " + c.B + (c.B == 1 ? " fila" : " filas") + " al norte de " + who + ".";
                case ClueKind.ColsWest: return "Estaba " + c.B + (c.B == 1 ? " columna" : " columnas") + " al oeste de " + who + ".";
                case ClueKind.SameRoom: return "Compartía habitación con " + who + ".";
                case ClueKind.OtherRoom: return "No estaba en la habitación de " + who + ".";
                case ClueKind.Alone: return "No había nadie más en su habitación.";
                default: return "Había alguien más en su habitación.";
            }
        }

        // ---------- Utilidades ----------

        internal static IEnumerable<int> Neighbours(int i, int n)
        {
            if (i >= n) yield return i - n;
            if (i < n * (n - 1)) yield return i + n;
            if (i % n > 0) yield return i - 1;
            if (i % n < n - 1) yield return i + 1;
        }

        static List<int> Range(int n)
        {
            var l = new List<int>(n);
            for (int i = 0; i < n; i++) l.Add(i);
            return l;
        }

        static bool Same(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static int Count(List<Clue> clues, int person)
        {
            int c = 0;
            foreach (var x in clues) if (x.Person == person) c++;
            return c;
        }
    }

    /// <summary>Xorshift propio: el mismo caso sale igual en el editor y en el móvil.</summary>
    class MurdokuRng
    {
        uint s;
        public MurdokuRng(uint seed) { s = seed == 0 ? 1u : seed * 2654435761u; if (s == 0) s = 1; }

        public int Next(int max)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (int)(s % (uint)max);
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
