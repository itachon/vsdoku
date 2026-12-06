using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using VSDoku;

public class MurdokuTests
{
    [Test] public void ScenariosAreComplete()
    {
        Assert.AreEqual(0, MurdokuPuzzle.Variations % MurdokuScenario.All.Length, "rondas incompletas");
        foreach (var s in MurdokuScenario.All)
        {
            Assert.GreaterOrEqual(s.Rooms.Length, 6, s.Title);
            Assert.GreaterOrEqual(s.People.Length, 8, s.Title);
            var names = s.People.Concat(new[] { s.Victim }).ToArray();
            Assert.AreEqual(names.Length, names.Select(n => n[0]).Distinct().Count(), s.Title + ": iniciales repetidas");
        }
    }

    [Test] public void EveryObjectHasIcon()
    {
        foreach (var s in MurdokuScenario.All)
            foreach (var o in s.Objects)
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Sprite>("Murdoku/Objects/" + o.IconName), o.Label);
    }

    [Test] public void EveryCaseUsesWindows([Range(0, 5)] int level)
    {
        Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Sprite>("Murdoku/Objects/ventana"));
        for (int v = 0; v < MurdokuPuzzle.Variations; v++)
        {
            var p = MurdokuPuzzle.Generate((Difficulty)level, v);
            int n = p.Size;
            string id = "nivel " + level + " caso " + v;
            Assert.AreEqual(n - 1, p.Window.Count(w => w >= 0), id + ": ventanas");
            for (int i = 0; i < n * n; i++)
            {
                if (p.Window[i] < 0) continue;
                int[] edge = { i / n, n - 1 - i / n, i % n, n - 1 - i % n };
                Assert.AreEqual(0, edge[p.Window[i]], id + ": ventana fuera de la pared exterior");
                Assert.IsFalse(p.Blocked(i), id + ": ventana tapada por un objeto");
            }
            var others = p.Clues.Where(c => c.Kind < ClueKind.ByWindow || c.Kind > ClueKind.RoomWithoutWindow).ToList();
            Assert.Less(others.Count, p.Clues.Count, id + ": ninguna pista de ventana");
            Assert.AreNotEqual(1, p.CountSolutions(others), id + ": las pistas de ventana sobran");
        }
    }

    [Test] public void EveryCaseIsValidAndUnique([Range(0, 5)] int level)
    {
        var seen = new HashSet<string>();
        for (int v = 0; v < MurdokuPuzzle.Variations; v++)
        {
            var p = MurdokuPuzzle.Generate((Difficulty)level, v);
            int n = p.Size;
            string id = "nivel " + level + " caso " + v;
            Assert.AreEqual(n, p.Solution.Select(c => c / n).Distinct().Count(), id + ": filas");
            Assert.AreEqual(n, p.Solution.Select(c => c % n).Distinct().Count(), id + ": columnas");
            Assert.IsFalse(p.Solution.Any(p.Blocked), id + ": persona sobre un objeto");

            int vroom = p.Room[p.Solution[p.Victim]];
            var with = Enumerable.Range(0, n - 1).Where(i => p.Room[p.Solution[i]] == vroom).ToArray();
            CollectionAssert.AreEqual(new[] { p.Murderer }, with, id + ": asesino");

            foreach (var c in p.Clues) Assert.IsTrue(p.Holds(c, p.Solution), id + ": " + p.Describe(c));
            for (int i = 0; i < n - 1; i++)
                Assert.IsTrue(p.Clues.Any(c => c.Person == i), id + ": sin pista " + p.People[i]);

            var found = new List<int[]>();
            Assert.IsTrue(p.Solve(p.Clues, 2, found), id + ": búsqueda sin terminar");
            Assert.AreEqual(1, found.Count, id + ": soluciones");
            CollectionAssert.AreEqual(p.Solution, found[0], id);
            seen.Add(string.Join(",", p.Solution) + "/" + string.Join(",", p.Room));
        }
        Assert.AreEqual(MurdokuPuzzle.Variations, seen.Count, "casos repetidos");
    }

    // La tabla FirstAttempt solo acelera: si queda desfasada, la generación tarda mucho más en el móvil.
    [Test] public void FirstAttemptTableIsUpToDate([Range(0, 5)] int level)
    {
        for (int v = 0; v < MurdokuPuzzle.Variations; v++)
        {
            int a = MurdokuPuzzle.FirstAttempt[level * MurdokuPuzzle.Variations + v];
            if (MurdokuPuzzle.TryGenerate((Difficulty)level, v, a) != null) continue;
            int good = 0;
            while (good < 2000 && MurdokuPuzzle.TryGenerate((Difficulty)level, v, good) == null) good++;
            Assert.Fail("Nivel " + level + " caso " + v + ": el primer intento válido es " + good);
        }
    }

    [Test] public void SameCaseEveryTime()
    {
        var a = MurdokuPuzzle.Generate(Difficulty.Medio, 3);
        var b = MurdokuPuzzle.Generate(Difficulty.Medio, 3);
        CollectionAssert.AreEqual(a.Solution, b.Solution);
        CollectionAssert.AreEqual(a.Clues.Select(a.Describe).ToArray(), b.Clues.Select(b.Describe).ToArray());
    }
}
