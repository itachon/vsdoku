using System.Linq;
using NUnit.Framework;
using VSDoku;

public class NumberGamesTests
{
    [Test] public void KenKenIsLatinAndUnique([Range(0, 5)] int level)
    {
        var p = KenKenPuzzle.Generate((Difficulty)level, new System.Random(level + 1));
        int n = p.Size;
        Assert.AreEqual(KenKenPuzzle.SizeFor((Difficulty)level), n);
        for (int i = 0; i < n; i++)
        {
            Assert.AreEqual(n, Enumerable.Range(0, n).Select(c => p.Solution[i * n + c]).Distinct().Count());
            Assert.AreEqual(n, Enumerable.Range(0, n).Select(r => p.Solution[r * n + i]).Distinct().Count());
        }
        Assert.LessOrEqual(p.Singles(), KenKenPuzzle.MaxSingles((Difficulty)level), "casillas regaladas");
        var found = p.Solve(2);
        Assert.AreEqual(1, found.Count);
        CollectionAssert.AreEqual(p.Solution, found[0]);
    }

    [Test] public void KakuroIsValidAndUnique([Range(0, 5)] int level)
    {
        var p = KakuroPuzzle.Generate((Difficulty)level, new System.Random(level + 1));
        Assert.AreEqual(KakuroPuzzle.SizeFor((Difficulty)level), p.Size);
        foreach (var run in p.Runs())
        {
            var digits = run.cells.Select(i => p.Solution[i]).ToArray();
            Assert.That(digits.Length, Is.InRange(2, 9));
            Assert.AreEqual(digits.Length, digits.Distinct().Count());
            Assert.AreEqual((run.across ? p.Across : p.Down)[run.clue], digits.Sum());
        }
        var found = p.Solve(2);
        Assert.AreEqual(1, found.Count);
        CollectionAssert.AreEqual(p.Solution, found[0]);
    }
}
