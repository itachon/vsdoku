using System.Collections.Generic;
using NUnit.Framework;
using VSDoku;

public class CloudDataTests
{
    static Dictionary<string, string> Snap(params string[] pairs)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i < pairs.Length; i += 2) d[pairs[i]] = pairs[i + 1];
        return d;
    }

    static Dictionary<string, string> Merge(Dictionary<string, string> old, Dictionary<string, string> local,
        Dictionary<string, string> cloud) => CloudData.Merge(old, local, cloud);

    [Test] public void NewDeviceReceivesEverythingFromTheCloud()
    {
        var cloud = Snap("gems_balance", "i:40", "level_number", "i:3", "theme_id", "s:halloween");
        CollectionAssert.AreEquivalent(cloud, Merge(Snap(), Snap(), cloud));
    }

    [Test] public void TheSideThatChangedWins()
    {
        var old = Snap("gems_balance", "i:10", "saved_game", "s:a");
        Assert.AreEqual("i:30", Merge(old, old, Snap("gems_balance", "i:30", "saved_game", "s:a"))["gems_balance"]);
        // Una partida terminada (borrada) en el dispositivo no reaparece desde la nube.
        Assert.IsFalse(Merge(old, Snap("gems_balance", "i:10"), old).ContainsKey("saved_game"));
    }

    [Test] public void GemsEarnedAndSpentOnBothSidesAreAdded()
    {
        var r = Merge(Snap("gems_balance", "i:100"), Snap("gems_balance", "i:70"), Snap("gems_balance", "i:120"));
        Assert.AreEqual("i:90", r["gems_balance"]);
    }

    [Test] public void FirstLinkKeepsTheBestProgress()
    {
        var local = Snap("gems_balance", "i:5", "level_number", "i:4", "level_xp", "i:10", "meow_best_1", "f:90", "no_ads", "i:0");
        var cloud = Snap("gems_balance", "i:50", "level_number", "i:2", "level_xp", "i:80", "meow_best_1", "f:60", "no_ads", "i:1");
        var r = Merge(Snap(), local, cloud);
        Assert.AreEqual("i:50", r["gems_balance"]);
        Assert.AreEqual("i:4", r["level_number"]);
        Assert.AreEqual("i:10", r["level_xp"]); // la experiencia acompaña a su nivel
        Assert.AreEqual("f:60", r["meow_best_1"]);
        Assert.AreEqual("i:1", r["no_ads"]);
    }

    [Test] public void TimesAndSolvedCasesAreNotLost()
    {
        var local = Snap("times_0", "s:{\"items\":[{\"seconds\":50,\"dateTicks\":1}]}", "murdoku2_0_0", "s:{\"solved\":false}");
        var cloud = Snap("times_0", "s:{\"items\":[{\"seconds\":40,\"dateTicks\":2}]}", "murdoku2_0_0", "s:{\"solved\":true,\"best\":33}");
        var r = Merge(Snap(), local, cloud);
        StringAssert.Contains("50", r["times_0"]);
        StringAssert.Contains("40", r["times_0"]);
        StringAssert.Contains("\"solved\":true", r["murdoku2_0_0"]);
    }

    [Test] public void EachGameKeepsItsOwnTimes()
    {
        var keys = new HashSet<string>();
        foreach (var game in TimeStore.Games)
            for (int d = 0; d < DifficultyInfo.Count; d++)
            {
                var key = TimeStore.Key(game, (Difficulty)d);
                Assert.IsTrue(keys.Add(key), key);
                Assert.IsTrue(CloudData.Keys.ContainsKey(key), key);
            }
        Assert.AreEqual("times_3", TimeStore.Key(TimeStore.Classic, (Difficulty)3)); // los ya guardados
    }

    [Test] public void SnapshotSurvivesJson()
    {
        var s = Snap("gems_balance", "i:7", "profile_data", "s:{\"nickname\":\"Ñandú\"}", "kenken_best_2", "f:12.5");
        Assert.IsTrue(CloudData.Same(s, CloudData.FromJson(CloudData.ToJson(s))));
        Assert.IsNull(CloudData.FromJson("no es json"));
        Assert.IsNull(CloudData.FromJson("{\"version\":99,\"items\":[]}"));
    }

    [Test] public void PlayerDataIsListed()
    {
        foreach (var key in new[] { "gems_balance", "level_number", "level_xp", "profile_avatar", "profile_data",
                     "theme_id", "saved_game", "times_0", "times_murdoku_0", "times_meowdoku_5", "times_kakuro_2",
                     "times_kenken_3", "murdoku2_0_0", "kakuro_save_0", "meow_best_0" })
            Assert.IsTrue(CloudData.Keys.ContainsKey(key), key);
    }
}
