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
        Themes.SignedIn = () => true; // por defecto, con cuenta (temas desbloqueados)
    }

    [TearDown] public void TearDown()
    {
        Themes.SignedIn = () => Account.IsSignedIn;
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

    [Test] public void GuestOnlyHasClassic()
    {
        Themes.SignedIn = () => false;
        Assert.IsFalse(Themes.Set("halloween"));
        Assert.IsTrue(Themes.Set("clasico"));
        Assert.IsFalse(Themes.IsUnlocked(Themes.All[1]));
        Assert.IsTrue(Themes.IsUnlocked(Themes.All[0]));
    }

    [Test] public void SavedHalloweenFallsBackToClassicForGuest()
    {
        PlayerPrefs.SetString(Themes.PrefKey, "halloween");
        Themes.SignedIn = () => false;
        Themes.Reload();
        Assert.AreEqual("clasico", Themes.Current.Id);
        Themes.SignedIn = () => true; // al iniciar sesión se recupera
        Themes.Reload();
        Assert.AreEqual("halloween", Themes.Current.Id);
    }

    [Test] public void HalloweenFontHasDigitsAndLetters()
    {
        var f = Themes.All[1].Digits;
        Assert.IsNotNull(f);
        Assert.AreEqual("Creepster-Regular", f.name);
        foreach (char c in "0123456789ABCDEFGHI") Assert.IsTrue(f.HasCharacter(c), "falta " + c);
    }

    [Test] public void HalloweenHandlesEveryKind()
    {
        var h = new HalloweenTheme();
        foreach (PunishmentKind k in System.Enum.GetValues(typeof(PunishmentKind)))
            Assert.IsTrue(h.Handles(k), k.ToString());
    }

    // Compensación (castigo que solo sumó tiempo, sin casillas): en Halloween va el reloj de arena.
    [Test] public void HalloweenCompensationPlaysHourglass()
    {
        var fx = new PunishmentFx { Kind = PunishmentKind.RemoveNumbers, Cells = new System.Collections.Generic.List<int>(), AddedSeconds = 20f };
        StringAssert.Contains("Hourglass", new HalloweenTheme().Play(fx).GetType().Name);
    }

    [Test] public void ClassicAlwaysPlaysLightning()
    {
        foreach (PunishmentKind k in System.Enum.GetValues(typeof(PunishmentKind)))
        {
            var fx = new PunishmentFx { Kind = k, Cells = new System.Collections.Generic.List<int>() };
            Assert.AreEqual(typeof(LightningFx), new ClassicTheme().Play(fx).GetType().DeclaringType, k.ToString());
        }
    }
}
