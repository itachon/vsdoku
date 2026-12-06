using System.Linq;
using NUnit.Framework;
using VSDoku;

public class MeowdokuTests
{
    [Test] public void EveryLevelGivesAValidUniqueBoard([Range(0, 5)] int level)
    {
        var d = (Difficulty)level;
        var rng = new System.Random(level + 1);
        for (int k = 0; k < 10; k++)
        {
            var p = MeowdokuPuzzle.Generate(d, rng);
            int n = p.Size;
            Assert.AreEqual(MeowdokuPuzzle.SizeFor(d), n);
            Assert.AreEqual(n, p.Solution.Distinct().Count(), "una por columna");
            Assert.AreEqual(n, Enumerable.Range(0, n).Select(r => p.Region[r * n + p.Solution[r]]).Distinct().Count(), "uno por zona");
            for (int r = 1; r < n; r++)
                Assert.Greater(System.Math.Abs(p.Solution[r] - p.Solution[r - 1]), 1, "gatos que se tocan");
            for (int z = 0; z < n; z++) Assert.IsTrue(p.Connected(z), "zona partida");

            Assert.IsTrue(p.Balanced(MeowdokuPuzzle.MaxSingles(d)), "zonas descompensadas");
            for (int z = 0; z < n; z++)
                Assert.GreaterOrEqual(p.RegionSize(z), MeowdokuPuzzle.MinRegion(d), "zona demasiado pequeña");

            var found = p.Solve(2);
            Assert.AreEqual(1, found.Count);
            CollectionAssert.AreEqual(p.Solution, found[0]);
            Assert.That(p.Rate(), Is.InRange(MeowdokuPuzzle.MinTier(d), MeowdokuPuzzle.MaxTier(d)), "dificultad");
        }
    }

    [Test] public void Clash_CoversRowColumnRegionAndDiagonal()
    {
        var p = new MeowdokuPuzzle { Size = 4, Region = new[] { 0, 0, 1, 1, 0, 0, 1, 1, 2, 2, 3, 3, 2, 2, 3, 0 }, Solution = new int[4] };
        Assert.IsTrue(p.Clash(0, 3), "fila");
        Assert.IsTrue(p.Clash(0, 12), "columna");
        Assert.IsTrue(p.Clash(0, 15), "zona");
        Assert.IsTrue(p.Clash(6, 9), "diagonal");
        Assert.IsFalse(p.Clash(0, 11));
    }

    [Test] public void IconsExist()
    {
        foreach (var name in new[] { "gato", "gato_feliz", "gato_triste", "corazon", "equis", "equis_error" })
            Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Sprite>("Meowdoku/" + name), name);
        Assert.IsNotNull(UiKit.Icon("meowdoku"));
    }
}
