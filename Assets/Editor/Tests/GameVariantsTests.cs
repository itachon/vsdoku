using System.Linq;
using NUnit.Framework;
using VSDoku;

public class GameVariantsTests
{
    [Test] public void HasElevenVariantsInOrder()
    {
        Assert.AreEqual(11, GameVariants.All.Length);
        Assert.AreEqual("clasico", GameVariants.All[0].Id);
        Assert.AreEqual("murdoku", GameVariants.All[2].Id);
        Assert.AreEqual("sudokux", GameVariants.All[8].Id);
        Assert.AreEqual("meowdoku", GameVariants.All[9].Id);
        Assert.AreEqual("kenken", GameVariants.All[10].Id);
    }

    [Test] public void OnlyFinishedGamesEnabled()
        => CollectionAssert.AreEqual(new[] { "clasico", "murdoku", "kakuro", "meowdoku", "kenken" }, GameVariants.All.Where(v => v.Enabled).Select(v => v.Id).ToArray());

    [Test] public void EveryVariantHasIcon()
    {
        foreach (var v in GameVariants.All) Assert.IsNotNull(UiKit.Icon(v.Id), v.Id);
    }

    [Test] public void Resolve_IgnoresDisabledAndOutOfRange()
    {
        Assert.AreEqual(0, GameVariants.Resolve(0, 1));
        Assert.AreEqual(0, GameVariants.Resolve(0, -1));
        Assert.AreEqual(0, GameVariants.Resolve(0, 99));
        Assert.AreEqual(0, GameVariants.Resolve(5, 0));
    }
}
