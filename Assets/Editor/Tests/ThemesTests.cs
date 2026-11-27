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
        Assert.IsTrue(Themes.Set("halloween"));
        Assert.AreEqual("halloween", PlayerPrefs.GetString(Themes.PrefKey));
        Themes.Reload();
        Assert.AreEqual("halloween", Themes.Current.Id);
    }

    [Test] public void ComingSoonNotSelectable()
    {
        Themes.Set("halloween");
        Assert.IsFalse(Themes.Set("playa"));
        Assert.AreEqual("halloween", Themes.Current.Id);
        Assert.AreEqual("halloween", PlayerPrefs.GetString(Themes.PrefKey));
    }

    [Test] public void AllHasExpectedOrder()
        => CollectionAssert.AreEqual(new[] { "clasico", "halloween", "playa", "parque" }, Themes.All.Select(t => t.Id).ToArray());

    [Test] public void HalloweenSelectable() => Assert.IsTrue(Themes.Set("halloween"));

    [Test] public void HalloweenFontHasDigitsAndLetters()
    {
        var f = Themes.All[1].Digits;
        Assert.IsNotNull(f);
        Assert.AreEqual("Creepster-Regular", f.name);
        foreach (char c in "0123456789ABCDEFGHI") Assert.IsTrue(f.HasCharacter(c), "falta " + c);
    }

    [Test] public void HalloweenHandlesRemoveBlindLock()
    {
        var h = new HalloweenTheme();
        foreach (var k in new[] { PunishmentKind.RemoveGivens, PunishmentKind.RemoveNumbers, PunishmentKind.BlindRemove, PunishmentKind.LockInput })
            Assert.IsTrue(h.Handles(k), k.ToString());
    }
}
