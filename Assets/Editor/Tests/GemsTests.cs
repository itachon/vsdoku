using NUnit.Framework;
using UnityEngine;
using VSDoku;

public class GemsTests
{
    [SetUp] public void SetUp() => Gems.ResetAll();
    [TearDown] public void TearDown() => Gems.ResetAll();

    [Test] public void RewardGrowsWithLevel()
    {
        Assert.AreEqual(1, Gems.RewardFor(Difficulty.MuyFacil));
        Assert.AreEqual(3, Gems.RewardFor(Difficulty.Medio));
        Assert.AreEqual(6, Gems.RewardFor(Difficulty.Imposible));
    }

    [Test] public void PriceByPosition()
    {
        Assert.AreEqual(0, Gems.PriceOf(0));   // Clásico, gratis
        Assert.AreEqual(10, Gems.PriceOf(1));
        Assert.AreEqual(0, Gems.PriceOf(2));   // Murdoku, gratis
        Assert.AreEqual(0, Gems.PriceOf(3));   // Kakuro, gratis
        Assert.AreEqual(40, Gems.PriceOf(4));
        Assert.AreEqual(80, Gems.PriceOf(8));
    }

    [Test] public void ClassicAlwaysUnlocked() => Assert.IsTrue(Gems.IsUnlocked(0));

    [Test] public void MurdokuIsUnlockedWithoutGems()
    {
        Assert.IsTrue(Gems.IsUnlocked(2));
        Assert.IsTrue(Gems.IsUnlocked(9)); // Meowdoku también es gratis
        Assert.AreEqual(2, GameVariants.Resolve(0, 2));
    }

    [Test] public void SpendNeedsEnoughGems()
    {
        Gems.Add(5);
        Assert.IsFalse(Gems.TrySpend(6));
        Assert.AreEqual(5, Gems.Balance);
        Assert.IsTrue(Gems.TrySpend(5));
        Assert.AreEqual(0, Gems.Balance);
    }

    [Test] public void ComingSoonGamesCannotBeBought()
    {
        Gems.Add(1000);
        Assert.AreEqual(Gems.UnlockResult.NotAvailable, Gems.TryUnlock(1)); // Killer aún no está hecho
        Assert.AreEqual(1000, Gems.Balance);
        Assert.IsFalse(Gems.IsUnlocked(1));
    }

    [Test] public void ClassicIsAlreadyUnlocked()
        => Assert.AreEqual(Gems.UnlockResult.AlreadyUnlocked, Gems.TryUnlock(0));
}
