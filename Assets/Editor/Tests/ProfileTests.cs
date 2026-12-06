using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VSDoku;

public class ProfileTests
{
    const string DataKey = "profile_data", AvatarKey = "profile_avatar";
    string oldData, oldAvatar;

    // Las pruebas usan PlayerPrefs: se conserva el perfil real del editor.
    [SetUp] public void Backup()
    {
        oldData = PlayerPrefs.GetString(DataKey, null);
        oldAvatar = PlayerPrefs.GetString(AvatarKey, null);
        PlayerPrefs.DeleteKey(DataKey);
        PlayerPrefs.DeleteKey(AvatarKey);
    }

    [TearDown] public void Restore()
    {
        Put(DataKey, oldData);
        Put(AvatarKey, oldAvatar);
    }

    static void Put(string key, string value)
    {
        if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetString(key, value);
    }

    [Test] public void Data_RoundTripTrimsAndLimits()
    {
        ProfileStore.SaveData(new UserData { nickname = "  Ana  ", fullName = new string('x', 100) });
        var d = ProfileStore.LoadData();
        Assert.AreEqual("Ana", d.nickname);
        Assert.AreEqual(ProfileStore.MaxLength, d.fullName.Length);
    }

    [Test] public void Avatar_RoundTripKeepsEveryPart()
    {
        var c = AvatarConfig.Random(new System.Random(3));
        ProfileStore.SaveAvatar(c);
        var loaded = ProfileStore.LoadAvatar();
        foreach (var p in AvatarParts.All) Assert.AreEqual(p.Get(c), p.Get(loaded), p.Name);
    }

    [Test] public void Avatar_DamagedOrOutOfRangeDataIsRepaired()
    {
        PlayerPrefs.SetString(AvatarKey, "{no es json");
        Assert.AreEqual(0, ProfileStore.LoadAvatar().hair);
        PlayerPrefs.SetString(AvatarKey, "{\"hair\":999,\"eyes\":-4}");
        var c = ProfileStore.LoadAvatar();
        Assert.AreEqual(AvatarParts.Hair.Count - 1, c.hair);
        Assert.AreEqual(0, c.eyes);
    }

    [Test] public void Parts_AllAreEditableInSomeCategory()
        => CollectionAssert.AreEquivalent(AvatarParts.All,
               AvatarParts.Categories.Concat(AvatarParts.Wardrobe).SelectMany(c => c.Parts).ToArray());

    [Test] public void Wardrobe_CopyTakesOnlyClothes()
    {
        var from = new AvatarConfig { top = 3, hat = 2, hair = 5 };
        var to = new AvatarConfig();
        AvatarParts.CopyWardrobe(from, to);
        Assert.AreEqual(3, to.top);
        Assert.AreEqual(2, to.hat);
        Assert.AreEqual(0, to.hair);
    }

    // Un perfil guardado antes de que existiera el vestuario conserva la ropa de siempre.
    [Test] public void Avatar_OldDataGetsDefaultClothes()
    {
        PlayerPrefs.SetString(AvatarKey, "{\"hair\":2,\"outfit\":3}");
        var c = ProfileStore.LoadAvatar();
        Assert.AreEqual(3, c.outfit);
        Assert.AreEqual(0, c.hat);
        Assert.AreEqual("#33405C", AvatarParts.OutfitColors[c.bottomColor]);
        Assert.AreEqual("#2B3040", AvatarParts.OutfitColors[c.shoeColor]);
    }

    [Test] public void Public_ProfileNeverCarriesTheFullName()
    {
        ProfileStore.SaveData(new UserData { nickname = "Ana", fullName = "Nombre Secreto" });
        var json = PublicProfile.Mine().ToJson();
        StringAssert.Contains("Ana", json);
        StringAssert.DoesNotContain("Secreto", json);
    }

    [Test] public void Public_ForeignDataIsRepaired()
    {
        var p = PublicProfile.FromJson("{\"nickname\":\"" + new string('z', 200) + "\",\"avatar\":{\"top\":99,\"hat\":-1}}");
        Assert.AreEqual(ProfileStore.MaxLength, p.nickname.Length);
        Assert.AreEqual(AvatarParts.Top.Count - 1, p.avatar.top);
        Assert.AreEqual(0, p.avatar.hat);
        Assert.IsNull(PublicProfile.FromJson("no es json"));
        Assert.IsNull(PlayerNetwork.CleanCode("corto"));
        Assert.IsNull(PlayerNetwork.CleanCode("<color=red>hola</color>"));
        Assert.AreEqual("AbCdEf123456", PlayerNetwork.CleanCode("  AbCdEf123456 "));
    }

    [Test] public void Model_ClothesFitEveryBody()
    {
        var names = Model.GetComponentsInChildren<Renderer>(true).Select(r => r.name).ToList();
        foreach (var part in AvatarParts.Wardrobe.SelectMany(w => w.Parts).Concat(new[] { AvatarParts.Hair }))
            for (int i = 0; i < part.Count; i++)
                for (int sex = 0; sex < 2; sex++)
                    for (int body = 0; body < AvatarParts.Body.Count; body++)
                        for (int hat = 0; hat < 2; hat++)
                        {
                            var c = new AvatarConfig { sex = sex, body = body, hat = hat, gloves = 1, back = 1 };
                            part.Set(c, i);
                            foreach (var piece in AvatarStage.VisibleParts(c))
                                CollectionAssert.Contains(names, piece, part.Name + " " + i);
                        }
    }

    static GameObject Model => Resources.Load<GameObject>(AvatarStage.ModelPath);

    // Cada opción de cada característica tiene su pieza en el modelo 3D.
    [Test] public void Model_HasEveryPieceTheEditorOffers()
    {
        var names = Model.GetComponentsInChildren<Renderer>(true).Select(r => r.name).ToList();
        foreach (int sex in new[] { 0, 1 })
            foreach (var part in AvatarParts.All)
                for (int i = 0; i < part.Count; i++)
                    for (int face = 0; face < AvatarParts.Face.Count; face++)
                    {
                        var c = new AvatarConfig { sex = sex, face = face, beard = 1, glasses = 1, hat = 1, gloves = 1, back = 1 };
                        part.Set(c, i);
                        foreach (var piece in AvatarStage.VisibleParts(c))
                            CollectionAssert.Contains(names, piece, part.Name + " " + i);
                    }
    }

    [Test] public void Model_EveryMaterialCanBePainted()
    {
        foreach (var r in Model.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                Assert.IsTrue(AvatarStage.KnowsMaterial(m.name), r.name + ": " + m.name);
    }

    [Test] public void Model_IdleLoops()
    {
        var clip = Model.GetComponent<Animation>().clip;
        Assert.AreEqual("Idle", clip.name);
        Assert.AreEqual(WrapMode.Loop, clip.wrapMode);
        Assert.AreEqual(6f, clip.length, 0.1f);
    }

    [Test] public void Toon_ShaderIsIncluded() => Assert.IsNotNull(Resources.Load<Shader>("Avatar3D/AvatarToon"));
}
