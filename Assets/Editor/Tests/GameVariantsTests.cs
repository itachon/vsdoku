using System.Linq;
using NUnit.Framework;
using VSDoku;

public class GameVariantsTests
{
    [Test] public void HasNineVariantsInOrder()
    {
        Assert.AreEqual(9, GameVariants.All.Length);
        Assert.AreEqual("clasico", GameVariants.All[0].Id);
        Assert.AreEqual("murdoku", GameVariants.All[2].Id);
        Assert.AreEqual("sudokux", GameVariants.All[8].Id);
    }

    [Test] public void OnlyClassicEnabled()
        => Assert.IsTrue(GameVariants.All.Count(v => v.Enabled) == 1 && GameVariants.All[0].Enabled);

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
