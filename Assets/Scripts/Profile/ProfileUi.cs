using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VSDoku
{
    // Área del usuario: perfil (personaje, datos, estadísticas, cuenta) y editor del personaje.
    public partial class SudokuGame
    {
        GameObject profileScreen, avatarScreen;

        // Perfil
        RawImage menuPortrait;
        Text profileName, profileSubtitle;
        InputField nickField, nameField;
        Text statGems, statSolved, statGames;

        // Editor
        AvatarConfig draft; // copia que se edita; solo se guarda con «Guardar»
        int avatarCategory;
        RectTransform optionsContent;
        readonly List<Image> categoryFills = new List<Image>();
        readonly List<Text> categoryLabels = new List<Text>();

        // Personaje 3D: uno animado (perfil y editor) y otro para las fotos fijas.
        AvatarStage liveStage, photoStage;
        Texture2D menuPhoto;
        readonly List<Texture2D> thumbPhotos = new List<Texture2D>();
        static Sprite disc;

        const float ProfileWidth = 956f;

        void BuildProfileScreens()
        {
            // Las cámaras del personaje están lejos y en su propia capa; la principal no la necesita.
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << AvatarStage.Layer);
            liveStage = new AvatarStage("AvatarLive", new Vector3(500, 500, 0), true, ColCard);
            photoStage = new AvatarStage("AvatarPhoto", new Vector3(500, 520, 0), false, ColCard);
            liveStage.Active = false;
            photoStage.Active = false;
            BuildProfile();
            BuildAvatarEditor();
            BuildWardrobe();
            BuildSocialScreens();
        }

        // =====================================================================
        //  Botón del menú
        // =====================================================================
        void BuildMenuAvatarButton(Transform header, Vector2 pos)
        {
            Image fill;
            var b = BorderedButton(header, UiKit.Border, ColCard, 1 * U, 14 * U, ShowProfile, out fill);
            Set((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), pos, new Vector2(48 * U, 48 * U));
            menuPortrait = NewPortrait(fill.transform, new Vector2(0.5f, 0.5f), Vector2.zero, 44 * U);
            BuildLevelBadge(b.transform);
        }

        // La foto se hace un frame después: al arrancar la app el renderizador aún no está listo.
        void RefreshMenuAvatar()
        {
            if (menuPortrait != null) StartCoroutine(TakeMenuPhoto());
        }

        IEnumerator TakeMenuPhoto()
        {
            yield return null;
            if (menuPortrait == null) yield break;
            if (menuPhoto != null) Destroy(menuPhoto);
            menuPhoto = photoStage.Snapshot(ProfileStore.LoadAvatar(), true, 128, 128);
            photoStage.Active = false;
            menuPortrait.texture = menuPhoto;
            menuPortrait.enabled = true;
        }

        // =====================================================================
        //  Perfil
        // =====================================================================
        void BuildProfile()
        {
            var screen = NewScreen("Profile");
            profileScreen = screen.gameObject;
            ScreenHeader(screen, "‹ Menú", ShowMenu, "Mi perfil");

            var content = NewScroll(screen, 160, 20);

            // Tarjeta principal: figura de cuerpo entero, retrato (avatar), nombre y acceso al editor
            var hero = NewImage("Hero", content, ColCard);
            UiKit.Round(hero, 28 * U);
            Fixed(hero.gameObject, 700);
            Pedestal(hero.transform, new Vector2(0, 0), new Vector2(230, 43));
            NewLiveView(hero.transform, liveStage.Full, new Vector2(0, 0.5f), new Vector2(230, 0), new Vector2(380, 570));
            var portrait = NewPortrait(hero.transform, new Vector2(1, 1), new Vector2(-250, -145), 240);
            portrait.texture = liveStage.Head;
            portrait.enabled = true;
            profileName = NewText(hero.transform, "", 56, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(profileName.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-250, -315), new Vector2(460, 70));
            FitText(profileName, 30);
            profileSubtitle = NewText(hero.transform, "", 34, ColMuted, TextAnchor.MiddleCenter);
            Set(profileSubtitle.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-250, -385), new Vector2(460, 60));
            FitText(profileSubtitle, 22);
            var wardrobe = NewButton(hero.transform, "Vestuario", ColAccent, Color.white, 42, ShowWardrobe);
            Set((RectTransform)wardrobe.transform, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-250, 150), new Vector2(440, 110));
            Image ef; Text el;
            var edit = GameBtn(hero.transform, "Editar personaje", UiKit.SemiBold, 38, ColAccentDark, ShowAvatarEditor, out ef, out el);
            Set((RectTransform)edit.transform, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-250, 30), new Vector2(440, 100));

            BuildLevelCard(content);

            var friends = NewRow(content, "Friends", 120);
            Image ff; Text fl;
            GameBtn(friends, "Amigos y perfiles", UiKit.SemiBold, 40, ColAccentDark, ShowFriends, out ff, out fl);

            SectionLabel(content, "MIS DATOS");
            nickField = NewField(content, "Apodo");
            nameField = NewField(content, "Nombre completo");

            SectionLabel(content, "MIS ESTADÍSTICAS");
            var stats = NewRow(content, "Stats", 170);
            statGems = StatTile(stats, "Gemas");
            statSolved = StatTile(stats, "Sudokus resueltos");
            statGames = StatTile(stats, "Juegos abiertos");

            // Cuenta (opcional): iniciar sesión, o cerrar sesión / eliminar la cuenta (requisito de Unity Player Accounts).
            SectionLabel(content, "CUENTA");
            accountRow = NewRow(content, "Account", 48 * U);
            RefreshAccount();
            var privacy = NewRow(content, "Privacy", 100);
            Image pf; Text pl;
            GameBtn(privacy, "Política de privacidad", UiKit.SemiBold, 36, ColAccentDark, OpenPrivacyPolicy, out pf, out pl);

            var note = NewText(content, "Con sesión iniciada, tu apodo y tu personaje con su ropa se publican para quien vea tu perfil. " +
                                        "Tu nombre completo nunca se publica.", 28, ColMuted);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            Fixed(note.gameObject, 110);

            profileScreen.SetActive(false);
        }

        void ShowProfile()
        {
            playing = false;
            HideAll();
            profileScreen.SetActive(true);

            var data = ProfileStore.LoadData();
            nickField.SetTextWithoutNotify(data.nickname);
            nameField.SetTextWithoutNotify(data.fullName);
            RefreshProfileHeading(data);

            ShowLive(ProfileStore.LoadAvatar());
            PublishProfile();
            RefreshLevel();

            statGems.text = Gems.Balance.ToString();
            int solved = 0;
            for (int d = 0; d < DifficultyInfo.Count; d++) solved += TimeStore.Load((Difficulty)d).Count;
            statSolved.text = solved.ToString();
            int open = 0, total = 0;
            for (int i = 0; i < GameVariants.All.Length; i++)
            {
                if (!GameVariants.All[i].Enabled) continue;
                total++;
                if (Gems.IsUnlocked(i)) open++;
            }
            statGames.text = open + "/" + total;
        }

        void RefreshProfileHeading(UserData data)
        {
            profileName.text = data.nickname.Length > 0 ? data.nickname
                             : data.fullName.Length > 0 ? data.fullName : "Jugador";
            // Con apodo, debajo va el nombre; sin ningún dato, la invitación a completarlos.
            profileSubtitle.text = data.nickname.Length > 0 ? data.fullName
                                 : data.fullName.Length > 0 ? "" : "Completa tus datos";
        }

        void SaveProfileData()
        {
            var data = new UserData { nickname = nickField.text, fullName = nameField.text };
            ProfileStore.SaveData(data);
            RefreshProfileHeading(data);
            PublishProfile();
        }

        InputField NewField(Transform parent, string label)
        {
            var border = NewImage(label, parent, UiKit.Border);
            UiKit.Round(border, 14 * U);
            Fixed(border.gameObject, 115);
            var fill = NewImage("Fill", border.transform, ColCard);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(U, U);
            fill.rectTransform.offsetMax = new Vector2(-U, -U);
            UiKit.Round(fill, 13 * U);

            var area = NewRect("TextArea", border.transform);
            Stretch(area);
            area.offsetMin = new Vector2(36, 10);
            area.offsetMax = new Vector2(-36, -10);
            area.gameObject.AddComponent<RectMask2D>();

            var hint = NewText(area, label, 40, ColMuted, TextAnchor.MiddleLeft);
            var text = NewText(area, "", 40, ColInk, TextAnchor.MiddleLeft);
            text.supportRichText = false;

            var field = border.gameObject.AddComponent<InputField>();
            field.targetGraphic = border;
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = ProfileStore.MaxLength;
            field.lineType = InputField.LineType.SingleLine;
            field.customCaretColor = true;
            field.caretColor = ColInk;
            field.onEndEdit.AddListener(_ => SaveProfileData());
            return field;
        }

        Text StatTile(Transform row, string label)
        {
            var tile = NewImage(label, row, ColCard);
            UiKit.Round(tile, 16 * U);
            var value = NewText(tile.transform, "0", 64, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            value.rectTransform.offsetMin = new Vector2(0, 45);
            var name = NewText(tile.transform, label, 28, ColMuted, TextAnchor.LowerCenter);
            name.rectTransform.offsetMin = new Vector2(0, 25);
            return value;
        }

        // =====================================================================
        //  Editor del personaje
        // =====================================================================
        void BuildAvatarEditor()
        {
            var screen = NewScreen("AvatarEditor");
            avatarScreen = screen.gameObject;
            ScreenHeader(screen, "‹ Volver", ShowProfile, "Mi personaje"); // volver descarta los cambios

            var save = NewButton(screen, "Guardar", ColAccent, Color.white, 38, SaveAvatarDraft);
            Set((RectTransform)save.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(230, 90));

            // Vista previa: cuerpo entero y primer plano de la cara
            var card = NewImage("Preview", screen, ColCard);
            card.raycastTarget = false;
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(ProfileWidth, 640));
            Pedestal(card.transform, new Vector2(0, 0), new Vector2(260, 43));
            var figure = NewLiveView(card.transform, liveStage.Full, new Vector2(0, 0.5f), new Vector2(260, 0), new Vector2(410, 615));
            figure.raycastTarget = true; // arrastrar gira la figura
            figure.gameObject.AddComponent<AvatarSpin>().Stage = liveStage;
            var closeUp = NewPortrait(card.transform, new Vector2(1, 1), new Vector2(-240, -220), 380);
            closeUp.texture = liveStage.Head;
            closeUp.enabled = true;
            Image rf; Text rl;
            var random = GameBtn(card.transform, "Al azar", UiKit.SemiBold, 38, ColAccentDark, RandomAvatar, out rf, out rl);
            Set((RectTransform)random.transform, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-240, 60), new Vector2(340, 110));

            // Apartados, 6 por fila
            var tabs = NewRect("Categories", screen);
            Set(tabs, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -810), new Vector2(ProfileWidth, 192));
            var gl = tabs.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2((ProfileWidth - 5 * 12) / 6f, 90);
            gl.spacing = new Vector2(12, 12);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 6;
            categoryFills.Clear(); categoryLabels.Clear();
            for (int i = 0; i < AvatarParts.Categories.Length; i++)
            {
                int idx = i;
                Image fill; Text label;
                GameBtn(tabs, AvatarParts.Categories[i].Name, UiKit.SemiBold, 32, ColAccentDark,
                        () => { avatarCategory = idx; RefreshOptions(); }, out fill, out label);
                categoryFills.Add(fill);
                categoryLabels.Add(label);
            }

            optionsContent = NewScroll(screen, 1022, 20);
            avatarScreen.SetActive(false);
        }

        void ShowAvatarEditor()
        {
            playing = false;
            draft = ProfileStore.LoadAvatar();
            avatarCategory = 0;
            HideAll();
            avatarScreen.SetActive(true);
            RefreshEditorPreview();
            RefreshOptions();
        }

        void SaveAvatarDraft()
        {
            ProfileStore.SaveAvatar(draft);
            ShowProfile(); // publica el cambio
            ShowNotice("¡Personaje guardado!");
        }

        void RandomAvatar()
        {
            var random = AvatarConfig.Random(new System.Random());
            AvatarParts.CopyWardrobe(draft, random); // la ropa se cambia en el vestuario
            draft = random;
            RefreshEditorPreview();
            RefreshOptions();
        }

        void ChooseOption(AvatarPart part, int value)
        {
            if (part.Get(draft) == value) return;
            part.Set(draft, value);
            if (part == AvatarParts.Sex && value == 1) draft.beard = 0; // al pasar a mujer se quita la barba (se puede volver a poner)
            RefreshEditorPreview();
            RefreshOptions();
        }

        void RefreshEditorPreview() => ShowLive(draft);

        void ShowLive(AvatarConfig c)
        {
            liveStage.Active = true;
            liveStage.Apply(c);
        }

        // Reconstruye las opciones del apartado activo (las miniaturas muestran el resultado real).
        void RefreshOptions()
        {
            for (int i = 0; i < categoryFills.Count; i++)
            {
                bool on = i == avatarCategory;
                categoryFills[i].color = on ? ColAccent : ColCard;
                categoryLabels[i].color = on ? Color.white : ColAccentDark;
            }

            for (int i = optionsContent.childCount - 1; i >= 0; i--)
            {
                var child = optionsContent.GetChild(i).gameObject;
                child.SetActive(false); // Destroy es diferido: que no cuente en el layout de este frame
                Destroy(child);
            }
            ReleaseThumbs();

            foreach (var part in AvatarParts.Categories[avatarCategory].Parts)
            {
                SectionLabel(optionsContent, part.Name.ToUpperInvariant());
                if (part.Colors != null) BuildSwatches(part);
                else BuildThumbs(part);
            }
        }

        void BuildSwatches(AvatarPart part)
        {
            var grid = NewGrid(optionsContent, part.Count, 5, 110);
            for (int i = 0; i < part.Count; i++)
            {
                int value = i;
                bool sel = part.Get(draft) == i;
                Image fill;
                var b = BorderedButton(grid, sel ? Pal.Select : UiKit.Border, ColCard, (sel ? 3f : 1f) * U, 16 * U,
                                       () => ChooseOption(part, value), out fill);
                b.targetGraphic = fill;
                var color = NewImage("Color", b.transform, ThemePalette.C(part.Colors[i]));
                color.raycastTarget = false;
                UiKit.Round(color, 12 * U);
                Stretch(color.rectTransform);
                color.rectTransform.offsetMin = new Vector2(20, 20);
                color.rectTransform.offsetMax = new Vector2(-20, -20);
            }
        }

        void BuildThumbs(AvatarPart part)
        {
            var grid = NewGrid(optionsContent, part.Count, 4, 230);
            for (int i = 0; i < part.Count; i++)
            {
                int value = i;
                bool sel = part.Get(draft) == i;
                Image fill;
                BorderedButton(grid, sel ? Pal.Select : UiKit.Border, ColCard, (sel ? 3f : 1f) * U, 16 * U,
                               () => ChooseOption(part, value), out fill);

                var sample = draft.Clone();
                part.Set(sample, i);
                int w = part.Zoom ? 170 : 116, h = part.Zoom ? 170 : 174;
                var picture = NewRect("Photo", fill.transform).gameObject.AddComponent<RawImage>();
                picture.raycastTarget = false;
                Set(picture.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(w, h));
                var photo = photoStage.Snapshot(sample, part.Zoom, w, h);
                thumbPhotos.Add(photo);
                picture.texture = photo;

                var name = NewText(fill.transform, part.Options[i], 28, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.SemiBold);
                Set(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(220, 40));
                FitText(name, 18);
            }
            photoStage.Active = false;
        }

        // =====================================================================
        //  Navegación
        // =====================================================================
        void HideProfile()
        {
            profileScreen.SetActive(false);
            avatarScreen.SetActive(false);
            HideWardrobe();
            HideSocial();
            liveStage.Active = false;
            liveStage.FaceFront();
        }

        bool ProfileBack()
        {
            if (avatarScreen.activeSelf || wardrobeScreen.activeSelf || friendsScreen.activeSelf) { ShowProfile(); return true; }
            if (publicScreen.activeSelf) { ShowFriends(); return true; }
            if (profileScreen.activeSelf) { ShowMenu(); return true; }
            return false;
        }

        // =====================================================================
        //  Imágenes y piezas de UI
        // =====================================================================
        RawImage NewLiveView(Transform parent, Texture texture, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var view = NewRect("Figure", parent).gameObject.AddComponent<RawImage>();
            view.texture = texture;
            view.raycastTarget = false;
            Set(view.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, size);
            return view;
        }

        // Retrato redondo: un disco de color que recorta la imagen que lleva dentro.
        RawImage NewPortrait(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var back = NewImage("Portrait", parent, Color.Lerp(ColAccent, Color.white, 0.8f));
            back.sprite = Disc;
            back.raycastTarget = false;
            Set(back.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            back.gameObject.AddComponent<Mask>();
            var view = NewRect("View", back.transform).gameObject.AddComponent<RawImage>();
            view.raycastTarget = false;
            view.enabled = false; // sin textura se vería un cuadro blanco
            Stretch(view.rectTransform);
            return view;
        }

        static Sprite Disc
        {
            get
            {
                if (disc != null) return disc;
                const int S = 256;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                        byte a = (byte)(255 * Mathf.Clamp01(S / 2f - Mathf.Sqrt(dx * dx + dy * dy)));
                        pixels[y * S + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                return disc = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        void ReleaseThumbs()
        {
            foreach (var t in thumbPhotos) Destroy(t);
            thumbPhotos.Clear();
        }

        // Al reconstruir la UI (cambio de tema) se rehacen los escenarios y las fotos.
        void ReleaseAvatar()
        {
            ReleaseThumbs();
            ReleaseWardrobeThumbs();
            if (menuPhoto != null) Destroy(menuPhoto);
            liveStage?.Dispose();
            photoStage?.Dispose();
        }

        void ScreenHeader(Transform screen, string backLabel, UnityAction back, string title)
        {
            Image bf; Text bl;
            var b = GameBtn(screen, backLabel, UiKit.SemiBold, 38, ColAccentDark, back, out bf, out bl);
            Set((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));
            var t = NewText(screen, title, 56, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(500, 90));
        }

        // Peana sobre la que se apoya la figura.
        void Pedestal(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var baseImg = NewImage("Pedestal", parent, UiKit.Border);
            baseImg.raycastTarget = false;
            baseImg.sprite = Disc;
            Set(baseImg.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(270, 54));
        }

        // Lista vertical con desplazamiento entre 'top' (desde arriba) y 'bottom' (desde abajo).
        RectTransform NewScroll(Transform screen, float top, float bottom)
        {
            var scrollRt = NewRect("Scroll", screen);
            scrollRt.anchorMin = new Vector2(0.5f, 0); scrollRt.anchorMax = new Vector2(0.5f, 1);
            scrollRt.offsetMin = new Vector2(-ProfileWidth / 2f, bottom);
            scrollRt.offsetMax = new Vector2(ProfileWidth / 2f, -top);

            var viewport = NewImage("Viewport", scrollRt, new Color(0, 0, 0, 0));
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = NewRect("Content", viewport.transform);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 16;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport.rectTransform;
            sr.content = content;
            sr.horizontal = false;
            sr.scrollSensitivity = 40;
            return content;
        }

        RectTransform NewRow(Transform parent, string name, float height)
        {
            var row = NewRect(name, parent);
            Fixed(row.gameObject, height);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8 * U;
            hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            return row;
        }

        RectTransform NewGrid(Transform parent, int count, int columns, float cellHeight)
        {
            const float Gap = 14f;
            var grid = NewRect("Options", parent);
            int rows = (count + columns - 1) / columns;
            Fixed(grid.gameObject, rows * cellHeight + (rows - 1) * Gap);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2((ProfileWidth - (columns - 1) * Gap) / columns, cellHeight);
            gl.spacing = new Vector2(Gap, Gap);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = columns;
            return grid;
        }

        static void FitText(Text t, int minSize)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }
}
