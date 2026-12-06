using NUnit.Framework;
using UnityEngine;
using VSDoku;

public class LevelsTests
{
    const string LevelKey = "level_number", XpKey = "level_xp";
    int oldLevel, oldXp;

    // Las pruebas usan PlayerPrefs: se conserva el progreso real del editor.
    [SetUp] public void Backup()
    {
        oldLevel = PlayerPrefs.GetInt(LevelKey, 0);
        oldXp = PlayerPrefs.GetInt(XpKey, 0);
        PlayerPrefs.DeleteKey(LevelKey);
        PlayerPrefs.DeleteKey(XpKey);
    }

    [TearDown] public void Restore()
    {
        Put(LevelKey, oldLevel);
        Put(XpKey, oldXp);
    }

    static void Put(string key, int value)
    {
        if (value == 0) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetInt(key, value);
    }

    [Test] public void NewPlayerStartsAtLevelOne()
    {
        Assert.AreEqual(1, Levels.Level);
        Assert.AreEqual(0, Levels.Xp);
        Assert.IsFalse(Levels.Pending);
        Assert.IsFalse(Levels.Claim());
    }

    [Test] public void HarderPuzzlesGiveMoreExperience()
    {
        for (int d = 1; d < DifficultyInfo.Count; d++)
            Assert.Greater(Levels.XpFor((Difficulty)d), Levels.XpFor((Difficulty)(d - 1)));
    }

    [Test] public void LevelIsNotAppliedUntilClaimed()
    {
        Levels.Add(120);
        Assert.AreEqual(1, Levels.Level);
        Assert.IsTrue(Levels.Pending);
        Assert.IsTrue(Levels.Claim());
        Assert.AreEqual(2, Levels.Level);
        Assert.AreEqual(20, Levels.Xp); // lo que sobra pasa al nivel siguiente
        Assert.IsFalse(Levels.Pending);
    }

    [Test] public void SeveralPendingLevelsAreClaimedOneByOne()
    {
        Levels.Add(Levels.Needed(1) + Levels.Needed(2));
        Assert.IsTrue(Levels.Claim());
        Assert.IsTrue(Levels.Pending);
        Assert.IsTrue(Levels.Claim());
        Assert.AreEqual(3, Levels.Level);
        Assert.AreEqual(0, Levels.Xp);
    }
}
