using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VSDoku;

public class UiKitTests
{
    [Test] public void RoundedSprite_HasNineSliceBorder()
        => Assert.AreEqual(new Vector4(28, 28, 28, 28), UiKit.RoundedSprite.border);

    [Test] public void RoundedSprite_CornerTransparentCenterOpaque()
    {
        var tex = UiKit.RoundedSprite.texture;
        Assert.Less(tex.GetPixel(0, 0).a, 0.05f);
        Assert.AreEqual(1f, tex.GetPixel(32, 32).a);
    }

    [Test] public void Round_SetsSlicedAndMultiplier()
    {
        var go = new GameObject("t", typeof(Image));
        var img = go.GetComponent<Image>();
        UiKit.Round(img, 48f);
        Assert.AreEqual(Image.Type.Sliced, img.type);
        Assert.AreEqual(0.5f, img.pixelsPerUnitMultiplier);
        Object.DestroyImmediate(go);
    }

    [Test] public void Fonts_NeverNull()
    {
        Assert.IsNotNull(UiKit.Body);
        Assert.IsNotNull(UiKit.Bold);
        Assert.IsNotNull(UiKit.Display);
    }
}
