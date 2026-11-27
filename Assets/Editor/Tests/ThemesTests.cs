using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VSDoku;

public class ThemesTests
{
    string saved;
    bool had;

    [SetUp] public void SetUp()
    {
        had = PlayerPrefs.HasKey(Themes.PrefKey);
        saved = PlayerPrefs.GetString(Themes.PrefKey, "");
    }

    [TearDown] public void TearDown()
    {
        if (had) PlayerPrefs.SetString(Themes.PrefKey, saved);
        else PlayerPrefs.DeleteKey(Themes.PrefKey);
        Themes.Reload();
    }

    [Test] public void DefaultIsClassic()
    {
        PlayerPrefs.DeleteKey(Themes.PrefKey);
        Themes.Reload();
        Assert.AreEqual("clasico", Themes.Current.Id);
    }

    [Test] public void UnknownIdFallsBackToClassic()
    {
        PlayerPrefs.SetString(Themes.PrefKey, "zzz");
        Themes.Reload();
        Assert.AreEqual("clasico", Themes.Current.Id);
    }

    [Test] public void SetPersists()
    {
        Assert.IsTrue(Themes.Set("clasico"));
        Assert.AreEqual("clasico", PlayerPrefs.GetString(Themes.PrefKey));
        Assert.AreEqual("clasico", Themes.Current.Id);
    }

    [Test] public void ComingSoonNotSelectable()
    {
        var before = Themes.Current.Id;
        Assert.IsFalse(Themes.Set("playa"));
        Assert.AreEqual(before, Themes.Current.Id);
    }

    [Test] public void AllHasExpectedOrder()
        => CollectionAssert.AreEqual(new[] { "clasico", "playa", "parque" }, Themes.All.Select(t => t.Id).ToArray());
}
