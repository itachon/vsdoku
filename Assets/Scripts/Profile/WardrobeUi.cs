using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VSDoku
{
    // Vestuario: la figura grande, botones redondos a los lados y la ropa en una cuadrícula.
    public partial class SudokuGame
    {
        GameObject wardrobeScreen;
        RectTransform wardrobeContent;
        int wardrobeCategory;
        readonly List<Image> wardrobeTabs = new List<Image>();
        readonly List<Texture2D> wardrobePhotos = new List<Texture2D>();

        static readonly Color WardrobePurple = new Color32(122, 92, 214, 255);
        static readonly Color WardrobePanel = new Color32(94, 66, 176, 255);
        static readonly Color WardrobeInk = new Color32(62, 40, 130, 255);

        void BuildWardrobe()
        {
            var screen = NewScreen("Wardrobe");
            wardrobeScreen = screen.gameObject;
            var back = NewImage("Background", screen, WardrobePurple);
            Stretch(back.rectTransform);

            var title = NewText(screen, "Vestuario", 56, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(500, 90));

            var floor = NewImage("Floor", screen, WardrobePanel);
            floor.raycastTarget = false;
            floor.sprite = Disc;
            Set(floor.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -895), new Vector2(430, 80));
            var figure = NewLiveView(screen, liveStage.Full, new Vector2(0.5f, 1), new Vector2(0, -525), new Vector2(590, 885));
            figure.raycastTarget = true; // arrastrar gira la figura
            figure.gameObject.AddComponent<AvatarSpin>().Stage = liveStage;

            RoundButton(screen, "Volver", 0, 0, ShowProfile); // descarta lo que no se guardó
            RoundButton(screen, "Cara", 0, 1, () => { StoreWardrobe(); ShowAvatarEditor(); });
            RoundButton(screen, "Azar", 0, 2, RandomWardrobe);
            RoundButton(screen, "Guardar", 1, 0, SaveWardrobe);
            RoundButton(screen, "Girar", 1, 1, () => liveStage.Turn(45f));
            RoundButton(screen, "Deshacer", 1, 2, () => { draft = ProfileStore.LoadAvatar(); RefreshWardrobe(); });

            var tabs = NewRect("Tabs", screen);
            Set(tabs, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -960), new Vector2(1040, 100));
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10;
            row.childControlWidth = true; row.childControlHeight = true;
            row.childForceExpandWidth = true; row.childForceExpandHeight = true;
            wardrobeTabs.Clear();
            for (int i = 0; i < AvatarParts.Wardrobe.Length; i++)
            {
                int index = i;
                Image fill; Text label;
                GameBtn(tabs, AvatarParts.Wardrobe[i].Name, UiKit.SemiBold, 32, WardrobeInk, () =>
                {
                    wardrobeCategory = index;
                    wardrobeContent.anchoredPosition = Vector2.zero;
                    RefreshWardrobe();
                }, out fill, out label);
                FitText(label, 20);
                wardrobeTabs.Add(fill);
            }

            var panel = NewImage("Panel", screen, WardrobePanel);
            UiKit.Round(panel, 24 * U);
            panel.rectTransform.anchorMin = Vector2.zero;
            panel.rectTransform.anchorMax = Vector2.one;
            panel.rectTransform.offsetMin = new Vector2(20, 10);
            panel.rectTransform.offsetMax = new Vector2(-20, -1075);
            wardrobeContent = NewScroll(screen, 1095, 30);
            wardrobeScreen.SetActive(false);
        }

        // side: 0 izquierda, 1 derecha; slot: de arriba abajo.
        void RoundButton(Transform screen, string label, int side, int slot, UnityAction onClick)
        {
            var b = NewButton(screen, "", Color.white, Color.white, 10, onClick);
            var image = b.GetComponent<Image>();
            image.sprite = Disc;
            image.type = Image.Type.Simple;
            var text = b.GetComponentInChildren<Text>();
            text.text = label;
            text.color = WardrobeInk;
            text.font = UiKit.SemiBold;
            text.fontSize = 32;
            text.rectTransform.offsetMin = new Vector2(10, 0);
            text.rectTransform.offsetMax = new Vector2(-10, 0);
            FitText(text, 20);
            Set((RectTransform)b.transform, new Vector2(side, 1), new Vector2(0.5f, 0.5f),
                new Vector2(side == 0 ? 105 : -105, -220 - slot * 185), new Vector2(150, 150));
        }

        void ShowWardrobe()
        {
            playing = false;
            draft = ProfileStore.LoadAvatar();
            wardrobeCategory = 0;
            HideAll();
            wardrobeScreen.SetActive(true);
            wardrobeContent.anchoredPosition = Vector2.zero;
            RefreshWardrobe();
        }

        void HideWardrobe()
        {
            wardrobeScreen.SetActive(false);
            ReleaseWardrobeThumbs();
        }

        void StoreWardrobe()
        {
            ProfileStore.SaveAvatar(draft);
            PublishProfile();
        }

        void SaveWardrobe()
        {
            StoreWardrobe();
            ShowProfile();
            ShowNotice("¡Ropa guardada!");
        }

        void RandomWardrobe()
        {
            AvatarParts.CopyWardrobe(AvatarConfig.Random(new System.Random()), draft);
            RefreshWardrobe();
        }

        void ReleaseWardrobeThumbs()
        {
            foreach (var t in wardrobePhotos) Destroy(t);
            wardrobePhotos.Clear();
        }

        void RefreshWardrobe()
        {
            ShowLive(draft);
            for (int i = 0; i < wardrobeTabs.Count; i++)
                wardrobeTabs[i].color = i == wardrobeCategory ? Pal.Select : Color.white;
            Clear(wardrobeContent);
            ReleaseWardrobeThumbs();

            foreach (var part in AvatarParts.Wardrobe[wardrobeCategory].Parts)
            {
                var heading = NewText(wardrobeContent, part.Name.ToUpperInvariant(), 28, Color.white, TextAnchor.LowerLeft,
                                      FontStyle.Normal, UiKit.SemiBold);
                Fixed(heading.gameObject, 40);
                if (part.Colors != null) ColorGrid(part);
                else ClothesGrid(part);
            }
            photoStage.Active = false;
        }

        void ColorGrid(AvatarPart part)
        {
            var grid = NewGrid(wardrobeContent, part.Count, 7, 104);
            for (int i = 0; i < part.Count; i++)
            {
                int value = i;
                bool selected = part.Get(draft) == i;
                Image fill;
                var b = BorderedButton(grid, selected ? Pal.Select : Color.white, ThemePalette.C(part.Colors[i]),
                                       (selected ? 4f : 1.5f) * U, 18 * U, () => PickClothes(part, value), out fill);
                b.targetGraphic = fill;
            }
        }

        void ClothesGrid(AvatarPart part)
        {
            var grid = NewGrid(wardrobeContent, part.Count, 4, 224);
            for (int i = 0; i < part.Count; i++)
            {
                int value = i;
                bool selected = part.Get(draft) == i;
                Image fill;
                BorderedButton(grid, selected ? Pal.Select : Color.white, Color.white, (selected ? 4f : 1f) * U, 18 * U,
                               () => PickClothes(part, value), out fill);

                var sample = draft.Clone();
                part.Set(sample, i);
                var photo = ClothesPhoto(part, sample);
                if (photo != null)
                {
                    wardrobePhotos.Add(photo);
                    var picture = NewRect("Photo", fill.transform).gameObject.AddComponent<RawImage>();
                    picture.raycastTarget = false;
                    picture.texture = photo;
                    Set(picture.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(170, 170));
                }
                var name = NewText(fill.transform, part.Options[i], photo != null ? 26 : 32, WardrobeInk,
                                   TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.SemiBold);
                if (photo != null) Set(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(210, 36));
                FitText(name, 18);
            }
        }

        // La miniatura enseña solo la prenda. «Ninguno» no tiene foto.
        Texture2D ClothesPhoto(AvatarPart part, AvatarConfig c)
        {
            const int Size = 170;
            string body = "_" + c.sex + "_" + c.body;
            if (part == AvatarParts.Top || part == AvatarParts.Pattern)
                return photoStage.SnapshotPiece(c, "Top_" + c.top + body, 0.88f, 0.36f, false, Size);
            if (part == AvatarParts.Bottom)
                return photoStage.SnapshotPiece(c, "Bottom_" + c.bottom + body, 0.47f, 0.30f, false, Size);
            if (part == AvatarParts.Shoes)
                return photoStage.SnapshotPiece(c, "Shoes_" + c.shoes + body, 0.14f, 0.26f, false, Size);
            if (part == AvatarParts.Hat && c.hat > 0)
            {
                float[] center = { 0, 1.80f, 1.78f, 1.86f, 1.68f, 1.97f };
                float[] half = { 0, 0.38f, 0.38f, 0.40f, 0.50f, 0.24f };
                return photoStage.SnapshotPiece(c, "Hat_" + c.hat, center[c.hat], half[c.hat], false, Size);
            }
            if (part == AvatarParts.Gloves && c.gloves > 0)
                return photoStage.SnapshotPiece(c, "Gloves_" + c.gloves + body, 0.60f, 0.46f, false, Size);
            if (part == AvatarParts.Back && c.back > 0)
            {
                // Mochila y capa se fotografían por detrás.
                float center = c.back == 1 ? 0.91f : c.back == 2 ? 1.02f : 0.70f;
                float half = c.back == 1 ? 0.30f : c.back == 2 ? 0.70f : 0.46f;
                return photoStage.SnapshotPiece(c, "Back_" + c.back + body, center, half, c.back != 2, Size);
            }
            return null;
        }

        void PickClothes(AvatarPart part, int value)
        {
            if (part.Get(draft) == value) return;
            part.Set(draft, value);
            RefreshWardrobe();
        }
    }
}
