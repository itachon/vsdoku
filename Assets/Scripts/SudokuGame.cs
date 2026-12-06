using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace VSDoku
{
    /// <summary>Se crea sola al iniciar la app: construye toda la interfaz (menú, partida, tiempos).</summary>
    public static class SudokuBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (UnityEngine.Object.FindAnyObjectByType<SudokuGame>() != null) return;
            new GameObject("SudokuGame").AddComponent<SudokuGame>();
        }
    }

    [Serializable]
    class SavedGame
    {
        public int difficulty;
        public int[] givens;
        public int[] solution;
        public int[] values;
        public int[] notes;
        public float elapsed;
        public int mistakes;
        public bool relaxed;
        public int punishMask = -1; // castigos activados en esta partida (-1 = partida antigua: todos)
        public int hints = -1;      // pistas que quedan (-1 = calcular)
    }

    class CellView
    {
        public Image bg;
        public Text value;
        public Text[] notes; // se crean al primer uso
        public RectTransform rect;
    }

    public partial class SudokuGame : MonoBehaviour
    {
        // ---------- Paleta ----------
        static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
        static ThemePalette Pal => Themes.Current.Palette;
        static Color ColBg => Pal.Bg;
        static Color ColInk => Pal.Ink;
        static Color ColMuted => Pal.Muted;
        static Color ColAccent => Pal.Accent;
        static Color ColAccentDark => Pal.AccentDark;
        static Color ColCard => Pal.Card;
        static Color ColGrid => Pal.GridThick;
        static Color ColThin => Pal.GridThin;
        static Color ColCell => Pal.Cell;
        static Color ColRelated => Pal.Related;
        static Color ColSame => Pal.Same;
        static Color ColSelected => Pal.Selected;
        static Color ColWrongBg => Pal.WrongBg;
        static Color ColWrong => Pal.Wrong;
        static Color ColUser => Pal.User;
        static Color ColGood => Pal.Good;

        const string SaveKey = "saved_game";
        const float RefW = 1080f, RefH = 1750f;

        // ---------- UI ----------
        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safeRoot;
        GameObject menuScreen, gameScreen, timesScreen, winOverlay, loadingOverlay, setupScreen, shopScreen, unlockOverlay;

        // Selección de castigos (antes de empezar) y pistas
        const string MaskKey = "punish_mask";
        Difficulty setupDifficulty;
        int enabledMask;          // castigos marcados en la pantalla de selección
        int gameMask;             // castigos activos en la partida en curso
        int hintsLeft;
        bool hintPlacing;
        Text setupTitle, setupInfo, setupStartLabel;
        readonly Image[] setupChecks = new Image[32];
        readonly Image[] setupRowBg = new Image[32];
        readonly Text[] setupLabels = new Text[32];
        readonly Text[] setupTags = new Text[32];
        Button hintButton;
        Text hintLabel;

        // Menú
        RectTransform menuBox;
        Button continueButton;
        Text continueLabel;

        // Partida
        Text timerText, difficultyText;
        readonly CellView[] cells = new CellView[81];
        readonly Button[] numButtons = new Button[10];
        Button notesButton, undoButton, eraseButton;
        readonly Image[] tabFills = new Image[DifficultyInfo.Count];
        Image notesFill;
        Text notesLabel;
        Text winTitle, winTime, winInfo;

        // Errores y castigos
        Text errorsText, toastText;
        Image toastImage;
        int mistakes;
        bool relaxed; // true si se borraron pistas imprescindibles (varias soluciones)
        float lockRemaining;
        float toastUntil;
        float lettersRemaining; // castigo "números como letras"
        int lastLettersSecond = -1;
        readonly bool[] asLetter = new bool[81];
        float blindRemaining;   // tablero oculto
        int blindRemoved;
        GameObject boardCover;
        Text boardCoverText;
        bool fxPlaying; // animación de castigo del tema en curso
        bool IsLocked { get { return lockRemaining > 0f || blindRemaining > 0f || fxPlaying; } }
        static Color ColToastPunish => Pal.Toast;

        // Sonido y efectos
        static readonly Color ColFlash = C("#BDEFD0");
        AudioSource audioSrc;
        AudioClip chimeClip, fanfareClip;
        readonly float[] flashUntil = new float[81];
        bool flashing;
        float flashEnd;

        class Star
        {
            public RectTransform rt;
            public Image img;
            public float x, y, speed, rot, rotSpeed, delay, sway, phase, size;
            public bool done;
        }
        RectTransform starRoot;
        Sprite starSprite;
        readonly List<Star> stars = new List<Star>();
        bool starsActive;
        // Rayos al recibir un castigo
        static readonly Vector2 BoardPos = new Vector2(0, -170);
        RectTransform boardRect, boltRoot, keypadArea;
        readonly List<int> struck = new List<int>(); // casillas borradas por el castigo actual

        static readonly string[] StarColors ={ "#FFD54A", "#FFE98A", "#FFB300", "#FFF3C4", "#FF9F1C" };

        // Tiempos
        Difficulty timesTab = Difficulty.MuyFacil;
        string timesGame = TimeStore.Classic;
        readonly Image[] timesGameFills = new Image[TimeStore.Games.Length];
        readonly Text[] timesGameLabels = new Text[TimeStore.Games.Length];
        readonly Button[] tabButtons = new Button[DifficultyInfo.Count];
        RectTransform timesContent;
        Text timesBest;

        // ---------- Estado ----------
        Difficulty difficulty;
        int[] givens = new int[81];
        int[] solution = new int[81];
        int[] values = new int[81];
        int[] notes = new int[81]; // bitmask: bit n = nota n
        int selected = -1;
        bool notesMode;
        bool playing;
        float elapsed;
        int lastShownSecond = -1;
        int lastW, lastH;
        readonly List<List<int[]>> undoStack = new List<List<int[]>>();

        // =====================================================================
        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            BuildEventSystem();
            BuildAudio();
            enabledMask = PlayerPrefs.GetInt(MaskKey, Punishments.AllMask) & Punishments.AllMask;
            BuildUI();
            Account.SignInFinished += OnSignInFinished;
            CloudSync.Changed += OnCloudData;
            Gems.Changed += RefreshGems;
            Store.Changed += RefreshGems;
            Store.Message += OnStoreMessage;
            Store.Purchased += PushPurchase;
            ShowMenu();      // el login es opcional: se juega sin cuenta
            RestoreSession(); // si había sesión guardada, se recupera en segundo plano
        }

        void OnDestroy()
        {
            Account.SignInFinished -= OnSignInFinished;
            CloudSync.Changed -= OnCloudData;
            Gems.Changed -= RefreshGems;
            Store.Changed -= RefreshGems;
            Store.Message -= OnStoreMessage;
            Store.Purchased -= PushPurchase;
        }

        void OnStoreMessage(string text) { if (this != null) ShowNotice(text); }

        // Todo lo que depende del tema; RebuildUI lo repite al cambiar de tema.
        void BuildUI()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = ColBg;
            }

            BuildCanvas();
            BuildMenu();
            BuildGame();
            BuildTimes();
            BuildSetup();
            BuildWinOverlay();
            BuildMurdoku();
            BuildMeowdoku();
            BuildNumbers();
            BuildShop();
            BuildUnlockDialog();
            BuildProfileScreens();
            BuildLevelUp();
            BuildAccountDeletion();
            BuildStars();
            BuildLightning();
            BuildLoading();
            BuildNotice();
            RefreshGems();
        }

        /// <summary>Destruye y vuelve a construir toda la interfaz con el tema actual y vuelve al menú.</summary>
        void RebuildUI()
        {
            StopAllCoroutines();
            ReleaseAvatar();
            Destroy(canvas.gameObject);
            menuBox = null;
            // Nada de la UI vieja debe quedar referenciado.
            Array.Clear(cells, 0, cells.Length);
            Array.Clear(numButtons, 0, numButtons.Length);
            Array.Clear(tabFills, 0, tabFills.Length);
            Array.Clear(tabButtons, 0, tabButtons.Length);
            Array.Clear(setupChecks, 0, setupChecks.Length);
            Array.Clear(setupRowBg, 0, setupRowBg.Length);
            Array.Clear(setupLabels, 0, setupLabels.Length);
            Array.Clear(setupTags, 0, setupTags.Length);
            Array.Clear(flashUntil, 0, flashUntil.Length);
            stars.Clear();
            variantBorders.Clear(); variantFills.Clear(); variantChecks.Clear();
            gemLabels.Clear(); shopPrices.Clear();
            struck.Clear();
            starsActive = flashing = fxPlaying = false;
            BuildUI();
            ShowMenu();
        }

        // Solo se llama desde el menú (las tarjetas de tema viven ahí).
        void SelectTheme(Theme t)
        {
            if (!Themes.IsUnlocked(t))
            {
                ShowNotice("Inicia sesión en tu perfil para desbloquear los temas");
                return;
            }
            if (t == Themes.Current || !Themes.Set(t.Id)) return;
            RebuildUI();
        }

        // Los temas dependen de tener cuenta: al cambiar eso (login, logout, sesión recuperada) se reconstruye la UI.
        bool themesUnlockedShown;

        void SyncThemes(string toast = null)
        {
            if (Themes.Unlocked == themesUnlockedShown) return;
            if (playing) return; // se aplicará al volver al menú
            themesUnlockedShown = Themes.Unlocked;
            Themes.Reload();
            // El login se hace desde el perfil o desde «Amigos»: no sacar al usuario de ahí.
            bool onProfile = profileScreen.activeSelf || friendsScreen.activeSelf;
            bool onShop = shopScreen.activeSelf; // ni de la tienda, si inició sesión para comprar
            RebuildUI();
            if (onProfile) ShowProfile();
            else if (onShop) ShowShop();
            if (toast != null && themesUnlockedShown) ShowNotice(toast);
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) ApplyScreenLayout();

            if (playing)
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, 1f);
                elapsed += step;
                if (blindRemaining > 0f)
                {
                    blindRemaining -= step;
                    if (blindRemaining <= 0f) EndBlind();
                    else SetBlindText();
                }
                else if (lockRemaining > 0f)
                {
                    lockRemaining -= step;
                    if (lockRemaining <= 0f) { lockRemaining = 0f; HideToast(); RefreshBoard(); }
                    else toastText.text = "¡Castigo! Teclado bloqueado: " + Mathf.CeilToInt(lockRemaining) + " s";
                }
                else if (toastImage.gameObject.activeSelf && Time.unscaledTime > toastUntil) HideToast();

                if (lettersRemaining > 0f)
                {
                    lettersRemaining -= step;
                    if (lettersRemaining <= 0f) EndLetters();
                    else if (Mathf.CeilToInt(lettersRemaining) != lastLettersSecond) UpdateErrorsText();
                }
                int s = Mathf.FloorToInt(elapsed);
                if (s != lastShownSecond)
                {
                    lastShownSecond = s;
                    timerText.text = TimeStore.Format(elapsed);
                }
            }

            UpdateMurdoku();
            UpdateMeowdoku();
            UpdateNumbers();
            UpdateCloud();
            if (noticeImage != null && noticeImage.gameObject.activeSelf && Time.unscaledTime > noticeUntil)
                noticeImage.gameObject.SetActive(false);
            if (starsActive) UpdateStars();
            if (flashing && Time.unscaledTime > flashEnd) { flashing = false; RefreshBoard(); }

            // Botón "atrás" de Android = tecla Escape
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (deleteOverlay.activeSelf) { if (!deletingAccount) deleteOverlay.SetActive(false); }
                else if (levelOverlay.activeSelf) { } // la subida de nivel se reclama con su botón
                else if (unlockOverlay.activeSelf) { unlockOverlay.SetActive(false); }
                else if (winOverlay.activeSelf) { ShowMenu(); }
                else if (MurdokuBack()) { }
                else if (MeowdokuBack()) { }
                else if (NumbersBack()) { }
                else if (ProfileBack()) { }
                else if (gameScreen.activeSelf) { SaveIfPlaying(); ShowMenu(); }
                else if (timesScreen.activeSelf || setupScreen.activeSelf || shopScreen.activeSelf) { ShowMenu(); }
                else Application.Quit();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { SaveIfPlaying(); SaveMurdoku(); SaveMeow(); SaveNumbers(); }
            SyncCloud(); // al salir sube lo pendiente; al volver trae lo de otros dispositivos
        }
        void OnApplicationQuit() { SaveIfPlaying(); SaveMurdoku(); SaveMeow(); SaveNumbers(); }

        // =====================================================================
        //  Construcción de UI
        // =====================================================================
        void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            go.AddComponent<GraphicRaycaster>();

            var bg = NewImage("Background", go.transform, ColBg);
            Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            BuildBackground();

            safeRoot = NewRect("SafeArea", go.transform);
            ApplyScreenLayout();
        }

        void ApplyScreenLayout()
        {
            lastW = Screen.width; lastH = Screen.height;
            scaler.scaleFactor = Mathf.Max(0.1f, Mathf.Min(Screen.width / RefW, Screen.height / RefH));
            Rect sa = Screen.safeArea;
            safeRoot.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            FitMenu();
        }

        // Si el menú no cabe en pantallas bajas (16:9), se encoge entero en vez de salirse.
        void FitMenu()
        {
            if (menuBox == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(menuBox);
            float avail = safeRoot.rect.height - 40f;
            menuBox.localScale = Vector3.one * Mathf.Min(1f, avail / Mathf.Max(1f, menuBox.rect.height));
        }

        RectTransform NewScreen(string name)
        {
            var rt = NewRect(name, safeRoot);
            Stretch(rt);
            return rt;
        }

        const float U = 2.77f; // px del boceto (390 de ancho) -> unidades de UI

        int selectedVariant = 0;
        readonly List<Image> variantBorders = new List<Image>();
        readonly List<RectTransform> variantFills = new List<RectTransform>();
        readonly List<GameObject> variantChecks = new List<GameObject>();

        // Fichas pastel decorativas por los bordes, detrás de todas las pantallas.
        void BuildBackground()
        {
            var root = NewRect("Tiles", canvas.transform);
            Stretch(root);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.8f; cg.blocksRaycasts = false; cg.interactable = false;
            // (id, ancla x, ancla y, desplazamiento del centro en u, tamaño en px del boceto, giro)
            (string id, float ax, float ay, float dx, float dy, float size, float rot)[] tiles =
            {
                ("killer", 1f, 1f, -33f, -83f, 104f, 12f),
                ("clasico", 0f, 0.588f, 11f, 0f, 96f, -14f),
                ("samurai", 1f, 0.271f, -19f, 0f, 110f, -8f),
                ("kakuro", 0f, 0.031f, 50f, 0f, 96f, 10f),
            };
            var theme = Themes.Current;
            for (int k = 0; k < tiles.Length && k < theme.BackgroundTiles.Length; k++)
            {
                var t = tiles[k];
                var img = NewImage("Tile_" + theme.BackgroundTiles[k], root, Color.white);
                img.sprite = theme.Tile(theme.BackgroundTiles[k]);
                img.raycastTarget = false;
                Set(img.rectTransform, new Vector2(t.ax, t.ay), new Vector2(0.5f, 0.5f),
                    new Vector2(t.dx, t.dy), new Vector2(t.size * U, t.size * U));
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, t.rot);
            }
        }

        // Botón con borde: el Image externo es el borde, 'fill' el relleno (objetivo del tinte).
        Button BorderedButton(Transform parent, Color border, Color fillColor, float bw, float radius,
                              UnityAction onClick, out Image fill)
        {
            var b = NewButton(parent, "", border, Color.white, 10, onClick);
            UiKit.Round(b.GetComponent<Image>(), radius);
            fill = NewImage("Fill", b.transform, fillColor);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(bw, bw);
            fill.rectTransform.offsetMax = new Vector2(-bw, -bw);
            UiKit.Round(fill, Mathf.Max(1f, radius - bw));
            b.targetGraphic = fill;
            return b;
        }

        Image Bar(Transform parent, Vector2 pivot, Vector2 pos, Vector2 size, Color c, float radius, float ax = 0.5f)
        {
            var img = NewImage("Bar", parent, c);
            img.raycastTarget = false;
            UiKit.Round(img, radius);
            Set(img.rectTransform, new Vector2(ax, 0.5f), pivot, pos, size);
            return img;
        }

        Text SectionLabel(Transform parent, string s)
        {
            var t = NewText(parent, s, 33, Pal.Label, TextAnchor.MiddleLeft, FontStyle.Bold);
            Fixed(t.gameObject, 45);
            return t;
        }

        // ---------- Menú ----------
        void BuildMenu()
        {
            var screen = NewScreen("Menu");
            menuScreen = screen.gameObject;

            var box = menuBox = NewRect("Box", screen);
            Set(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(956, 0));
            var vl = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 14 * U;
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Cabecera
            var header = NewRect("Header", box);
            Fixed(header.gameObject, 165);
            var title = NewText(header, "VERSUDOKU", 96, ColInk, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.Display);
            title.rectTransform.anchorMin = new Vector2(0, 0.3f);
            title.rectTransform.offsetMax = new Vector2(-188 * U, 0); // deja sitio a los botones de la derecha
            FitText(title, 48);
            var sub = NewText(header, "Sudoku y otros Dokus", 33, ColMuted, TextAnchor.MiddleLeft);
            sub.rectTransform.anchorMax = new Vector2(1, 0.3f);
            Image timesFill;
            var timesBtn = BorderedButton(header, UiKit.Border, ColCard, 1 * U, 14 * U, () => ShowTimes(difficulty), out timesFill);
            Set((RectTransform)timesBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(48 * U, 48 * U));
            // reloj dibujado con barras (el glifo ⏱ no está en las fuentes)
            var clock = timesFill.transform;
            Bar(clock, new Vector2(0.5f, 0.5f), new Vector2(0, -3), new Vector2(61, 61), Pal.Select, 30.5f);
            Bar(clock, new Vector2(0.5f, 0.5f), new Vector2(0, -3), new Vector2(47, 47), ColCard, 23.5f);
            Bar(clock, new Vector2(0.5f, 0.5f), new Vector2(0, 33), new Vector2(22, 6), Pal.Select, 3f);
            Bar(clock, new Vector2(0.5f, 0f), new Vector2(0, -3), new Vector2(6, 20), Pal.Select, 3f);
            Bar(clock, new Vector2(0f, 0.5f), new Vector2(0, -3), new Vector2(16, 6), Pal.Select, 3f);

            Image gemsFill;
            var gemsBtn = BorderedButton(header, UiKit.Border, ColCard, 1 * U, 14 * U, ShowShop, out gemsFill);
            Set((RectTransform)gemsBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-56 * U, 0), new Vector2(70 * U, 48 * U));
            GemIcon(gemsFill.transform, new Vector2(0, 0.5f), new Vector2(26, 0), 44);
            var gemsText = NewText(gemsFill.transform, "0", 40, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            gemsText.rectTransform.offsetMin = new Vector2(70, 0);
            gemsText.rectTransform.offsetMax = new Vector2(-12, 0);
            gemLabels.Add(gemsText);

            BuildMenuAvatarButton(header, new Vector2(-134 * U, 0));

            BuildThemeRow(box);

            // Continuar
            continueButton = NewButton(box, "", Pal.Continue, Color.white, 38, ContinueGame);
            continueLabel = continueButton.GetComponentInChildren<Text>();
            continueLabel.font = UiKit.Body;
            continueLabel.alignment = TextAnchor.MiddleRight;
            Set(continueLabel.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(660, 60));
            var cont = NewText(continueButton.transform, "Continuar", 44, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.SemiBold);
            Set(cont.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(290, 60));
            Fixed(continueButton.gameObject, 150);

            // Selector de juego, 3 columnas
            SectionLabel(box, "ELIGE EL JUEGO");
            var grid = NewRect("Variants", box);
            Fixed(grid.gameObject, 4 * 92 * U + 3 * 8 * U);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2((956 - 2 * 8 * U) / 3f, 92 * U);
            gl.spacing = new Vector2(8 * U, 8 * U);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            variantBorders.Clear(); variantFills.Clear(); variantChecks.Clear();
            for (int i = 0; i < GameVariants.All.Length; i++)
            {
                int idx = i;
                var v = GameVariants.All[i];
                Image fill;
                var btn = BorderedButton(grid, Color.Lerp(v.Pastel, v.Ink, 0.15f), v.Pastel, 1 * U, 18 * U,
                                         () => SelectVariant(idx), out fill);
                variantBorders.Add(btn.GetComponent<Image>());
                variantFills.Add(fill.rectTransform);

                var icon = NewImage("Icon", fill.transform, Color.white);
                icon.sprite = UiKit.Icon(v.Id);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Set(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(40 * U, 40 * U));
                var name = NewText(fill.transform, v.Name, 36, v.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                Set(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(280, 48));

                if (!Gems.IsUnlocked(i))
                {
                    var price = NewImage("Price", fill.transform, Color.white);
                    price.raycastTarget = false;
                    UiKit.Round(price, 6 * U);
                    Set(price.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6 * U, -6 * U), new Vector2(120, 42));
                    GemIcon(price.transform, new Vector2(0, 0.5f), new Vector2(12, 0), 24);
                    var pt = NewText(price.transform, Gems.PriceOf(i).ToString(), 26, v.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                    pt.rectTransform.offsetMin = new Vector2(36, 0);
                }
                if (v.Enabled)
                {
                    var chk = NewImage("Check", fill.transform, Pal.Select);
                    chk.raycastTarget = false;
                    UiKit.Round(chk, 10 * U);
                    Set(chk.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6 * U, -6 * U), new Vector2(20 * U, 20 * U));
                    NewText(chk.transform, "✓", 33, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); // Inter tiene ✓
                    variantChecks.Add(chk.gameObject);
                }
                else
                {
                    variantChecks.Add(null);
                    var chip = NewImage("Pronto", fill.transform, Color.white);
                    chip.raycastTarget = false;
                    UiKit.Round(chip, 6 * U);
                    Set(chip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6 * U, -6 * U), new Vector2(145, 42));
                    NewText(chip.transform, "PRONTO", 25, v.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                    btn.interactable = false;
                    btn.transition = Selectable.Transition.None; // sin tinte gris: el aspecto lo da el CanvasGroup
                    btn.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                }
            }
            // Meowdoku es el último de la lista (los precios van por posición) pero se muestra junto a los disponibles.
            variantBorders[9].transform.SetSiblingIndex(3);
            variantBorders[10].transform.SetSiblingIndex(5); // KenKen, junto a Kakuro
            RefreshVariants();

            // Dificultad 3x2
            SectionLabel(box, "DIFICULTAD");
            var dgrid = NewRect("Difficulties", box);
            Fixed(dgrid.gameObject, 2 * 58 * U + 8 * U);
            var dl = dgrid.gameObject.AddComponent<GridLayoutGroup>();
            dl.cellSize = new Vector2((956 - 2 * 8 * U) / 3f, 58 * U);
            dl.spacing = new Vector2(8 * U, 8 * U);
            dl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            dl.constraintCount = 3;
            for (int i = 0; i < DifficultyInfo.Count; i++)
            {
                var d = (Difficulty)i;
                bool hard = d == Difficulty.Imposible;
                Image fill;
                BorderedButton(dgrid, hard ? UiKit.Danger : UiKit.Border, hard ? UiKit.Danger : ColCard, hard ? 0f : 1 * U, 14 * U,
                               () => ChooseDifficulty(d), out fill);
                var lbl = NewText(fill.transform, DifficultyInfo.Name(d), 39, hard ? Pal.DangerText : ColInk,
                                  TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.SemiBold);
                Set(lbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(33, 20), new Vector2(250, 50));
                for (int k = 0; k < 6; k++)
                    Bar(fill.transform, new Vector2(0, 0.5f), new Vector2(33 + k * 33.5f, -24), new Vector2(10 * U, 4 * U),
                        hard ? Pal.DangerText : k <= i ? ColAccent : UiKit.Border, 2 * U, 0f);
            }
        }

        RectTransform accountRow;

        // Reconstruye los botones de «Cuenta» según haya sesión o no.
        void RefreshAccount()
        {
            if (accountRow == null) return;
            foreach (Transform c in accountRow) Destroy(c.gameObject);
            Image af; Text at;
            if (Account.IsSignedIn)
            {
                GameBtn(accountRow, "Cerrar sesión", UiKit.SemiBold, 36, ColAccentDark, SignOut, out af, out at);
                GameBtn(accountRow, "Eliminar cuenta", UiKit.SemiBold, 36, ColMuted, AskDeleteAccount, out af, out at);
            }
            else
            {
                var b = GameBtn(accountRow, signingIn ? "Abriendo…" : "Iniciar sesión (opcional)", UiKit.SemiBold, 36, ColAccentDark, StartSignIn, out af, out at);
                b.interactable = !signingIn;
            }
        }

        // Colores propios de cada tarjeta de tema (relleno, texto), como los pasteles de las variantes.
        static readonly Dictionary<string, (string fill, string ink)> ThemeCard = new Dictionary<string, (string fill, string ink)>
        {
            { "clasico", ("#FFFFFF", "#1B1F3B") }, { "halloween", ("#FFE1C7", "#9A3412") },
            { "playa", ("#DFF1FB", "#075985") }, { "parque", ("#FCE7F3", "#9D174D") },
        };

        // Fila «TEMA»: una tarjeta por tema; tocar otro disponible cambia el tema y reconstruye la UI.
        void BuildThemeRow(Transform box)
        {
            SectionLabel(box, "TEMA");
            var row = NewRect("Themes", box);
            Fixed(row.gameObject, 70 * U);
            var gl = row.gameObject.AddComponent<GridLayoutGroup>();
            int n = Themes.All.Count;
            gl.cellSize = new Vector2((956 - (n - 1) * 8 * U) / n, 70 * U);
            gl.spacing = new Vector2(8 * U, 0);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = n;
            foreach (var t in Themes.All)
            {
                var theme = t;
                Color cFill = ColCard, cInk = ColInk;
                if (ThemeCard.TryGetValue(t.Id, out var tc)) { cFill = C(tc.fill); cInk = C(tc.ink); }
                bool sel = t == Themes.Current;
                Image fill;
                var btn = BorderedButton(row, sel ? Pal.Select : Color.Lerp(cFill, cInk, 0.15f), cFill, (sel ? 2.5f : 1f) * U, 16 * U,
                                         () => SelectTheme(theme), out fill);

                var icon = NewImage("Icon", fill.transform, Color.white);
                icon.sprite = Resources.Load<Sprite>("Themes/" + t.Id + "/Icons/theme");
                if (icon.sprite == null) icon.sprite = UiKit.Icon("theme-" + t.Id);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Set(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 9.5f * U), new Vector2(29 * U, 29 * U));
                var name = NewText(fill.transform, t.Name, 33, cInk, TextAnchor.MiddleCenter, FontStyle.Normal, sel ? UiKit.Bold : UiKit.SemiBold);
                Set(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16 * U), new Vector2(220, 45));

                if (sel)
                {
                    var chk = NewImage("Check", fill.transform, Pal.Select);
                    chk.raycastTarget = false;
                    UiKit.Round(chk, 8 * U);
                    Set(chk.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4 * U, -4 * U), new Vector2(16 * U, 16 * U));
                    NewText(chk.transform, "✓", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); // Inter tiene ✓
                }
                bool locked = !Themes.IsUnlocked(t);
                if (locked || !t.Available)
                {
                    var chip = NewImage(locked ? "Bloqueado" : "Pronto", fill.transform, Color.white);
                    chip.raycastTarget = false;
                    UiKit.Round(chip, 5 * U);
                    Set(chip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4 * U, -4 * U), new Vector2(locked ? 165 : 105, 32));
                    NewText(chip.transform, locked ? "BLOQUEADO" : "PRONTO", 22, cInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                    btn.interactable = locked; // bloqueado: el toque avisa cómo desbloquear
                    btn.transition = Selectable.Transition.None;
                    btn.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                }
            }
        }

        void SelectVariant(int i)
        {
            if (i > 0 && i < GameVariants.All.Length && GameVariants.All[i].Enabled && !Gems.IsUnlocked(i))
            {
                ShowUnlock(i);
                return;
            }
            selectedVariant = GameVariants.Resolve(selectedVariant, i); // ignora variantes no habilitadas
            RefreshVariants();
        }

        void RefreshVariants()
        {
            for (int i = 0; i < variantBorders.Count; i++)
            {
                bool sel = i == selectedVariant;
                var v = GameVariants.All[i];
                variantBorders[i].color = sel ? Pal.Select : Color.Lerp(v.Pastel, v.Ink, 0.15f);
                float bw = (sel ? 2.5f : 1f) * U;
                variantFills[i].offsetMin = new Vector2(bw, bw);
                variantFills[i].offsetMax = new Vector2(-bw, -bw);
                if (variantChecks[i] != null) variantChecks[i].SetActive(sel);
            }
        }

        // ---------- Partida ----------
        const float CellSize = 104f, ThinGap = 3f, ThickGap = 8f, BoardPad = 8f;

        static float CellOffset(int index)
        {
            // posición (en px) de la casilla 'index' (0..8) dentro de una fila/columna
            float o = index * CellSize;
            for (int k = 1; k <= index; k++) o += (k % 3 == 0) ? ThickGap : ThinGap;
            return o;
        }

        void BuildGame()
        {
            var screen = NewScreen("Game");
            gameScreen = screen.gameObject;

            // Cabecera
            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, () => { SaveIfPlaying(); ShowMenu(); }, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));

            difficultyText = NewText(screen, "", 44, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(difficultyText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -25), new Vector2(380, 60));

            errorsText = NewText(screen, "", 30, ColMuted, TextAnchor.MiddleCenter);
            Set(errorsText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -85), new Vector2(440, 50));

            timerText = NewText(screen, "00:00", 56, ColInk, TextAnchor.MiddleRight, FontStyle.Normal, UiKit.Display);
            Set(timerText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(260, 100));

            // Tablero: tarjeta blanca con sombra (hermana, detrás), marco Ink y un bloque claro por caja 3x3
            float size = CellOffset(8) + CellSize + BoardPad * 2;
            var card = NewImage("BoardCard", screen, ColCard);
            card.raycastTarget = false;
            UiKit.Round(card, 36f);
            Set(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), BoardPos + new Vector2(0, 14), new Vector2(size + 28, size + 28));
            var sh = card.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.08f);
            sh.effectDistance = new Vector2(0, -8);

            var board = NewImage("Board", screen, ColGrid);
            UiKit.Round(board, 22f);
            Set(board.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), BoardPos, new Vector2(size, size));
            boardRect = board.rectTransform;

            float blk = 3 * CellSize + 2 * ThinGap;
            for (int b3 = 0; b3 < 9; b3++)
            {
                var blkImg = NewImage("Block" + b3, board.transform, ColThin);
                blkImg.raycastTarget = false;
                Set(blkImg.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(BoardPad + CellOffset(b3 % 3 * 3), -(BoardPad + CellOffset(b3 / 3 * 3))), new Vector2(blk, blk));
            }

            for (int i = 0; i < 81; i++)
            {
                int r = i / 9, c = i % 9;
                var img = NewImage("Cell" + i, board.transform, ColCell);
                Set(img.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(BoardPad + CellOffset(c), -(BoardPad + CellOffset(r))), new Vector2(CellSize, CellSize));
                var btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.transition = Selectable.Transition.None;
                int idx = i;
                btn.onClick.AddListener(() => SelectCell(idx));

                var t = NewText(img.transform, "", 64, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                cells[i] = new CellView { bg = img, value = t, rect = img.rectTransform };
            }

            // Tapa que oculta el tablero (castigo "tablero oculto")
            var cover = NewImage("Cover", board.transform, ColGrid);
            UiKit.Round(cover, 22f);
            Stretch(cover.rectTransform);
            boardCoverText = NewText(cover.transform, "", 64, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            boardCover = cover.gameObject;
            boardCover.SetActive(false);

            // Herramientas
            undoButton = GameBtn(screen, "Deshacer", UiKit.SemiBold, 36, ColAccentDark, Undo, out bf, out bl);
            Set((RectTransform)undoButton.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-500, 230), new Vector2(235, 120));

            var erase = eraseButton = GameBtn(screen, "Borrar", UiKit.SemiBold, 36, ColAccentDark, EraseSelected, out bf, out bl);
            Set((RectTransform)erase.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-245, 230), new Vector2(235, 120));

            hintButton = GameBtn(screen, "Pista", UiKit.SemiBold, 36, ColAccentDark, UseHint, out bf, out hintLabel);
            Set((RectTransform)hintButton.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(265, 230), new Vector2(235, 120));

            notesButton = GameBtn(screen, "Notas: NO", UiKit.SemiBold, 36, ColAccentDark, ToggleNotes, out notesFill, out notesLabel);
            Set((RectTransform)notesButton.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(10, 230), new Vector2(235, 120));

            // Teclado numérico
            for (int n = 1; n <= 9; n++)
            {
                int num = n;
                var b = GameBtn(screen, n.ToString(), Themes.Current.Digits, 64, Pal.KeypadDigit, () => PressNumber(num), out bf, out bl);
                Set((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0, 0),
                    new Vector2(-500 + (n - 1) * 112, 50), new Vector2(104, 150));
                numButtons[n] = b;
            }
            // Rectángulo del teclado (sin gráfico) para que los temas sitúen sus animaciones.
            keypadArea = NewRect("KeypadArea", screen);
            Set(keypadArea, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-500, 50), new Vector2(8 * 112 + 104, 150));

            // Aviso de errores / castigos (entre el tablero y las herramientas)
            toastImage = NewImage("Toast", screen, ColToastPunish);
            UiKit.Round(toastImage, 24f);
            Set(toastImage.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1185), new Vector2(1000, 110));
            toastImage.raycastTarget = false;
            toastText = NewText(toastImage.transform, "", 38, Pal.ToastText, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastImage.gameObject.SetActive(false);
        }

        // Tarjeta blanca con borde; la etiqueta vive sobre el relleno. Deshabilitado = alfa 0.4 (ver SetEnabled).
        Button GameBtn(Transform parent, string label, Font f, int size, Color fg, UnityAction onClick, out Image fill, out Text lbl)
        {
            var b = BorderedButton(parent, UiKit.Border, ColCard, 1 * U, 14 * U, onClick, out fill);
            Destroy(b.transform.GetChild(0).gameObject); // etiqueta vacía de NewButton, tapada por el relleno
            var cb = b.colors; cb.disabledColor = Color.white; b.colors = cb;
            b.gameObject.AddComponent<CanvasGroup>();
            lbl = NewText(fill.transform, label, size, fg, TextAnchor.MiddleCenter, FontStyle.Normal, f);
            return b;
        }

        static void SetEnabled(Button b, bool on)
        {
            b.interactable = on;
            b.GetComponent<CanvasGroup>().alpha = on ? 1f : 0.4f;
        }

        // ---------- Tiempos ----------
        void BuildTimes()
        {
            var screen = NewScreen("Times");
            timesScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));

            var title = NewText(screen, "Mejores tiempos", 56, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -30), new Vector2(640, 100));

            // Pestañas por juego
            var games = NewRect("Games", screen);
            Set(games, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1040, 90));
            for (int i = 0; i < TimeStore.Games.Length; i++)
            {
                string id = TimeStore.Games[i];
                Image gf; Text gl;
                var g = GameBtn(games, GameName(id), UiKit.SemiBold, 28, ColAccentDark, () => { timesGame = id; RefreshTimes(); }, out gf, out gl);
                Set((RectTransform)g.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 210, 0), new Vector2(200, 90));
                timesGameFills[i] = gf;
                timesGameLabels[i] = gl;
            }

            // Pestañas por nivel
            var tabs = NewRect("Tabs", screen);
            Set(tabs, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -255), new Vector2(1040, 90));
            for (int i = 0; i < DifficultyInfo.Count; i++)
            {
                var d = (Difficulty)i;
                Image tf; Text tl;
                var b = GameBtn(tabs, DifficultyInfo.Name(d), UiKit.SemiBold, 24, ColAccentDark, () => { timesTab = d; RefreshTimes(); }, out tf, out tl);
                tabFills[i] = tf;
                Set((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 175, 0), new Vector2(165, 90));
                tabButtons[i] = b;
            }

            timesBest = NewText(screen, "", 44, ColMuted, TextAnchor.MiddleCenter);
            Set(timesBest.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(1000, 90));

            // Lista con scroll
            var scrollRt = NewRect("Scroll", screen);
            scrollRt.anchorMin = new Vector2(0.5f, 0); scrollRt.anchorMax = new Vector2(0.5f, 1);
            scrollRt.pivot = new Vector2(0.5f, 1);
            scrollRt.sizeDelta = new Vector2(1000, 0);
            scrollRt.offsetMin = new Vector2(-500, 40);
            scrollRt.offsetMax = new Vector2(500, -470);

            var viewport = NewImage("Viewport", scrollRt, new Color(0, 0, 0, 0));
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();

            timesContent = NewRect("Content", viewport.transform);
            timesContent.anchorMin = new Vector2(0, 1); timesContent.anchorMax = new Vector2(1, 1);
            timesContent.pivot = new Vector2(0.5f, 1);
            timesContent.offsetMin = timesContent.offsetMax = Vector2.zero;
            var vl = timesContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            timesContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport.rectTransform;
            sr.content = timesContent;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40;
        }

        static string GameName(string id) => Array.Find(GameVariants.All, v => v.Id == id).Name;

        void RefreshTimes()
        {
            for (int i = 0; i < TimeStore.Games.Length; i++)
            {
                bool on = TimeStore.Games[i] == timesGame;
                timesGameFills[i].transform.parent.GetComponent<Image>().color = on ? ColAccent : UiKit.Border;
                timesGameFills[i].color = on ? ColAccent : ColCard;
                timesGameLabels[i].color = on ? Color.white : ColAccentDark;
            }
            for (int i = 0; i < tabButtons.Length; i++)
            {
                bool on = i == (int)timesTab;
                tabButtons[i].GetComponent<Image>().color = on ? ColAccent : UiKit.Border;
                tabFills[i].color = on ? ColAccent : ColCard;
                tabButtons[i].GetComponentInChildren<Text>().color = on ? Color.white : ColAccentDark;
            }

            for (int i = timesContent.childCount - 1; i >= 0; i--)
                Destroy(timesContent.GetChild(i).gameObject);

            var list = TimeStore.Load(timesGame, timesTab);
            timesBest.text = list.Count == 0
                ? "Sin partidas todavía"
                : "Mejor: " + TimeStore.Format(list[0].seconds) + "   ·   Partidas: " + list.Count;

            if (list.Count == 0)
            {
                var empty = NewText(timesContent, "Completa un " + (timesGame == TimeStore.Classic ? "sudoku" : GameName(timesGame)) + " de nivel\n\"" + DifficultyInfo.Name(timesTab) + "\" para ver tu tiempo aquí.",
                    38, ColMuted);
                Fixed(empty.gameObject, 260);
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                var row = NewImage("Row" + i, timesContent, i == 0 ? C("#E3F5EA") : ColCard);
                UiKit.Round(row, 16 * U);
                Fixed(row.gameObject, 110);

                var rank = NewText(row.transform, "#" + (i + 1), 44, i == 0 ? ColGood : ColMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
                Stretch(rank.rectTransform, new Vector2(0, 0), new Vector2(0.2f, 1), 30, 0);

                var time = NewText(row.transform, TimeStore.Format(list[i].seconds), 52, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
                Stretch(time.rectTransform, new Vector2(0.2f, 0), new Vector2(0.58f, 1), 0, 0);

                string date = new DateTime(list[i].dateTicks).ToString("dd/MM/yyyy HH:mm");
                var d = NewText(row.transform, date, 30, ColMuted, TextAnchor.MiddleRight);
                Stretch(d.rectTransform, new Vector2(0.58f, 0), new Vector2(1, 1), 0, 30);
            }
        }

        // ---------- Gemas y tienda ----------
        static readonly Color ColGem = C("#38BDF8");
        readonly List<Text> gemLabels = new List<Text>();            // saldo en el menú y en la tienda
        readonly List<(StoreItem item, Text price)> shopPrices = new List<(StoreItem, Text)>();
        int unlockIndex = -1;
        Text unlockTitle, unlockInfo, unlockActionLabel;

        // Gema dibujada: un cuadrado redondeado girado 45° (no hay glifo de gema en las fuentes).
        Image GemIcon(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var gem = NewImage("Gem", parent, ColGem);
            gem.raycastTarget = false;
            UiKit.Round(gem, size * 0.18f);
            float side = size / 1.4142f;
            Set(gem.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos + new Vector2(size / 2f * (anchor.x == 0 ? 1 : 0), 0), new Vector2(side, side));
            gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var shine = NewImage("Shine", gem.transform, new Color(1, 1, 1, 0.55f));
            shine.raycastTarget = false;
            UiKit.Round(shine, size * 0.08f);
            Set(shine.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(side * 0.18f, -side * 0.18f), new Vector2(side * 0.32f, side * 0.32f));
            return gem;
        }

        void RefreshGems()
        {
            if (this == null) return;
            string bal = Gems.Balance.ToString();
            foreach (var t in gemLabels) if (t != null) t.text = bal;
            foreach (var (item, price) in shopPrices)
                if (price != null)
                    price.text = item.Id == Store.RemoveAdsId && Store.NoAds ? "Comprado" : Store.PriceOf(item);
        }

        void ShowShop()
        {
            playing = false;
            HideAll();
            shopScreen.SetActive(true);
            RefreshGems();
        }

        void BuildShop()
        {
            var screen = NewScreen("Shop");
            shopScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));

            var title = NewText(screen, "Tienda", 76, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(800, 110));

            // Saldo
            var bal = NewRect("Balance", screen);
            Set(bal, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(400, 90));
            GemIcon(bal, new Vector2(0, 0.5f), new Vector2(40, 0), 64);
            var balText = NewText(bal, "0", 70, ColInk, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.Display);
            balText.rectTransform.offsetMin = new Vector2(150, 0);
            gemLabels.Add(balText);

            var hint = NewText(screen, "Gana gemas al terminar partidas: Muy fácil 1 … Imposible 6", 32, ColMuted, TextAnchor.MiddleCenter);
            Set(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(956, 50));

            var list = NewRect("Items", screen);
            Set(list, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(956, 0));
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 8 * U;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var fit = list.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (var it in Store.Items)
            {
                var item = it;
                bool ads = it.Id == Store.RemoveAdsId;
                Image fill;
                var row = BorderedButton(list, UiKit.Border, ColCard, 1 * U, 16 * U, () => BuyFromShop(item), out fill);
                Fixed(row.gameObject, 52 * U);
                if (ads)
                {
                    var name = NewText(fill.transform, "Sin anuncios para siempre", 40, ColInk, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.SemiBold);
                    name.rectTransform.offsetMin = new Vector2(40, 0);
                }
                else
                {
                    GemIcon(fill.transform, new Vector2(0, 0.5f), new Vector2(36, 0), 52);
                    var name = NewText(fill.transform, it.Gems + " gemas", 44, ColInk, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.SemiBold);
                    name.rectTransform.offsetMin = new Vector2(120, 0);
                }
                var price = NewText(fill.transform, "", 42, ColAccentDark, TextAnchor.MiddleRight, FontStyle.Normal, UiKit.Bold);
                price.rectTransform.offsetMax = new Vector2(-40, 0);
                shopPrices.Add((item, price));
            }

            shopScreen.SetActive(false);
        }

        // Diálogo «¿Desbloquear este juego por N gemas?»; si no alcanzan, lleva a la tienda.
        // El mismo cuadro pide iniciar sesión antes de comprar.
        Action dialogAction;

        void BuildUnlockDialog()
        {
            var overlay = NewImage("UnlockOverlay", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.45f));
            Stretch(overlay.rectTransform);
            unlockOverlay = overlay.gameObject;

            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 620));

            unlockTitle = NewText(card.transform, "", 60, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(unlockTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(800, 90));
            unlockInfo = NewText(card.transform, "", 40, ColMuted, TextAnchor.MiddleCenter);
            Set(unlockInfo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(800, 130));

            var action = NewButton(card.transform, "", ColAccent, Color.white, 46, () => dialogAction?.Invoke());
            Set((RectTransform)action.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(760, 120));
            unlockActionLabel = action.GetComponentInChildren<Text>();

            Image cf; Text cl;
            var cancel = GameBtn(card.transform, "Cancelar", UiKit.SemiBold, 44, ColAccentDark, () => unlockOverlay.SetActive(false), out cf, out cl);
            Set((RectTransform)cancel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(760, 110));

            unlockOverlay.SetActive(false);
        }

        void ShowUnlock(int index)
        {
            unlockIndex = index;
            int price = Gems.PriceOf(index), have = Gems.Balance;
            unlockTitle.text = "Desbloquear " + GameVariants.All[index].Name;
            unlockInfo.text = "Cuesta " + price + " gemas\nTienes " + have;
            unlockActionLabel.text = have >= price ? "Desbloquear" : "Conseguir gemas";
            dialogAction = ConfirmUnlock;
            unlockOverlay.transform.SetAsLastSibling();
            unlockOverlay.SetActive(true);
        }

        void ShowSignInToBuy()
        {
            unlockTitle.text = "Inicia sesión para comprar";
            unlockInfo.text = "Así tu compra queda guardada\nen tu cuenta y no se pierde";
            unlockActionLabel.text = "Iniciar sesión";
            dialogAction = () => { unlockOverlay.SetActive(false); StartSignIn(); };
            unlockOverlay.transform.SetAsLastSibling();
            unlockOverlay.SetActive(true);
        }

        void ConfirmUnlock()
        {
            unlockOverlay.SetActive(false);
            switch (Gems.TryUnlock(unlockIndex))
            {
                case Gems.UnlockResult.Unlocked:
                    selectedVariant = unlockIndex;
                    RebuildUI(); // las tarjetas se construyen con su estado (precio / check)
                    ShowNotice(GameVariants.All[selectedVariant].Name + " desbloqueado");
                    break;
                case Gems.UnlockResult.NotEnoughGems:
                    ShowShop();
                    break;
            }
        }

        // Aviso breve fuera de la partida (el toast de la partida vive dentro de la pantalla de juego).
        Image noticeImage;
        Text noticeText;
        float noticeUntil;

        void BuildNotice()
        {
            noticeImage = NewImage("Notice", safeRoot, ColInk);
            UiKit.Round(noticeImage, 24f);
            Set(noticeImage.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(900, 110));
            noticeImage.raycastTarget = false;
            noticeText = NewText(noticeImage.transform, "", 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            noticeImage.gameObject.SetActive(false);
        }

        void ShowNotice(string text)
        {
            if (noticeImage == null) return;
            noticeText.text = text;
            noticeImage.transform.SetAsLastSibling();
            noticeImage.gameObject.SetActive(true);
            noticeUntil = Time.unscaledTime + 3f;
        }

        // ---------- Pantalla de victoria ----------
        void BuildWinOverlay()
        {
            var overlay = NewImage("WinOverlay", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.45f));
            Stretch(overlay.rectTransform);
            winOverlay = overlay.gameObject;

            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 900));

            winTitle = NewText(card.transform, "¡Completado!", 76, ColGood, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(winTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(800, 110));

            winTime = NewText(card.transform, "00:00", 130, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(winTime.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(800, 160));

            winInfo = NewText(card.transform, "", 38, ColMuted, TextAnchor.MiddleCenter);
            Set(winInfo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -340), new Vector2(800, 130));

            var again = NewButton(card.transform, "Jugar de nuevo", ColAccent, Color.white, 48, () => StartNewGame(difficulty));
            Set((RectTransform)again.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 280), new Vector2(760, 120));

            Image tf, mf; Text tl;
            var times = GameBtn(card.transform, "Ver tiempos", UiKit.SemiBold, 44, ColAccentDark, () => ShowTimes(difficulty, TimeStore.Classic), out tf, out tl);
            Set((RectTransform)times.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(760, 110));
            tf.color = ColRelated;

            var menu = GameBtn(card.transform, "Menú principal", UiKit.SemiBold, 44, ColAccentDark, ShowMenu, out mf, out tl);
            Set((RectTransform)menu.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(760, 110));
            mf.color = ColRelated;

            winOverlay.SetActive(false);
        }

        // =====================================================================
        //  Inicio de sesión (opcional): Unity Player Accounts con correo, Google o Apple.
        //  Se hace desde la sección «Cuenta» del perfil; se puede jugar sin cuenta.
        // =====================================================================
        bool signingIn;

        // Recupera en segundo plano la sesión guardada (si la hay) y actualiza «Cuenta».
        async void RestoreSession()
        {
            await Account.TryRestoreAsync();
            if (this == null) return; // la app se cerró mientras tanto
            RefreshAccount();
            SyncThemes();
            SyncProfile();
        }

        async void StartSignIn()
        {
            if (signingIn) return;
            signingIn = true;
            RefreshAccount();
            await Account.StartSignInAsync(); // el resultado llega por OnSignInFinished
        }

        void OnSignInFinished(bool ok, string error)
        {
            signingIn = false;
            if (this == null) return;
            RefreshAccount();
            if (!ok && !string.IsNullOrEmpty(error)) ShowNotice(error);
            if (ok)
            {
                SyncThemes("¡Bienvenido! Te regalamos el tema Halloween");
                if (friendsScreen.activeSelf) ShowFriends();
                SyncProfile();
            }
        }

        // Al volver del navegador sin terminar el login, el botón vuelve a estar disponible.
        void OnApplicationFocus(bool focus)
        {
            if (!focus || !signingIn) return;
            StartCoroutine(ReleaseLoginButton());
        }

        IEnumerator ReleaseLoginButton()
        {
            yield return new WaitForSecondsRealtime(3f); // margen para que llegue el resultado del login
            if (!signingIn || Account.IsSignedIn) yield break;
            signingIn = false;
            RefreshAccount();
        }

        Text loadingText;

        void BuildLoading()
        {
            var overlay = NewImage("Loading", safeRoot, new Color(ColBg.r, ColBg.g, ColBg.b, 0.95f));
            Stretch(overlay.rectTransform);
            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 260));
            var csh = card.gameObject.AddComponent<Shadow>();
            csh.effectColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.12f);
            csh.effectDistance = new Vector2(0, -8);
            var t = loadingText = NewText(card.transform, "", 56, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Stretch(t.rectTransform);
            loadingOverlay = overlay.gameObject;
            loadingOverlay.SetActive(false);
        }

        // =====================================================================
        //  Selección de castigos (antes de empezar)
        // =====================================================================
        void BuildSetup()
        {
            var screen = NewScreen("Setup");
            setupScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));

            setupTitle = NewText(screen, "", 50, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(setupTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -30), new Vector2(660, 100));

            setupInfo = NewText(screen, "", 38, ColMuted);
            Set(setupInfo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1000, 60));

            var all = GameBtn(screen, "Marcar todos", UiKit.SemiBold, 34, ColAccentDark,
                () => { enabledMask = Punishments.AllMask; RefreshSetup(); }, out bf, out bl);
            Set((RectTransform)all.transform, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(-10, -215), new Vector2(490, 80));
            var none = GameBtn(screen, "Desmarcar todos", UiKit.SemiBold, 34, ColAccentDark,
                () => { enabledMask = 0; RefreshSetup(); }, out bf, out bl);
            Set((RectTransform)none.transform, new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(10, -215), new Vector2(490, 80));

            int n = Punishments.All.Length;
            const float rowH = 84f, gap = 8f;
            var list = NewRect("List", screen);
            Set(list, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -315), new Vector2(1000, n * rowH + (n - 1) * gap));
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                Image rf; Text rl;
                var row = GameBtn(list, "", UiKit.SemiBold, 30, ColInk, () => ToggleSetupPunishment(idx), out rf, out rl);
                Set((RectTransform)row.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -i * (rowH + gap)), new Vector2(1000, rowH));
                setupRowBg[i] = rf;

                var box = NewImage("Box", row.transform, ColMuted);
                UiKit.Round(box, 4 * U);
                Set(box.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(50, 50));
                box.raycastTarget = false;
                var fill = NewImage("Fill", box.transform, Color.white);
                UiKit.Round(fill, 3 * U);
                Set(fill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 42));
                fill.raycastTarget = false;
                var check = NewImage("Check", fill.transform, ColAccent);
                UiKit.Round(check, 2 * U);
                Set(check.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                check.raycastTarget = false;
                setupChecks[i] = check;

                var label = NewText(row.transform, (i + 1) + ". " + Punishments.All[i].Title, 31, ColInk, TextAnchor.MiddleLeft);
                Stretch(label.rectTransform, new Vector2(0, 0), new Vector2(0.78f, 1), 95, 0);
                setupLabels[i] = label;

                var chip = NewImage("Chip", row.transform, Pal.Chip);
                chip.raycastTarget = false;
                UiKit.Round(chip, 12 * U);
                Set(chip.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(210, 46));
                var tag = NewText(chip.transform, "", 24, ColAccentDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                setupTags[i] = tag;
            }

            var start = NewButton(screen, "", ColAccent, Color.white, 46, () =>
            {
                PlayerPrefs.SetInt(MaskKey, enabledMask);
                PlayerPrefs.Save();
                StartNewGame(setupDifficulty);
            });
            setupStartLabel = start.GetComponentInChildren<Text>();
            Set((RectTransform)start.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1000, 130));
        }

        void ShowSetup(Difficulty d)
        {
            playing = false;
            setupDifficulty = d;
            HideAll();
            setupScreen.SetActive(true);
            RefreshSetup();
        }

        void ToggleSetupPunishment(int i)
        {
            enabledMask ^= 1 << i;
            RefreshSetup();
        }

        void RefreshSetup()
        {
            int total = Punishments.All.Length;
            int on = Punishments.CountEnabled(enabledMask);
            int hints = Punishments.HintsFor(enabledMask);
            setupTitle.text = "Castigos · " + DifficultyInfo.Name(setupDifficulty);
            setupInfo.text = on + " de " + total + " castigos   ·   " + hints + (hints == 1 ? " pista" : " pistas");
            for (int i = 0; i < total; i++)
            {
                bool enabled = Punishments.IsEnabled(enabledMask, i);
                setupChecks[i].gameObject.SetActive(enabled);
                setupRowBg[i].color = enabled ? ColCard : C("#EEF0F5");
                setupLabels[i].color = enabled ? ColInk : ColMuted;
                bool inWin = Punishments.InWindow(setupDifficulty, i);
                setupTags[i].text = inWin ? "en este nivel" : "";
                setupTags[i].transform.parent.gameObject.SetActive(inWin);
            }
            setupStartLabel.text = "Empezar   ·   " + hints + (hints == 1 ? " pista" : " pistas");
        }

        // =====================================================================
        //  Pistas
        // =====================================================================
        void UseHint()
        {
            if (!playing || IsLocked || hintsLeft <= 0) return;

            // Casilla elegida si está vacía o mal; si no, una vacía o errónea al azar.
            int idx = selected;
            if (idx < 0 || givens[idx] != 0 || (values[idx] != 0 && !IsWrong(idx)))
            {
                var pool = new List<int>();
                for (int i = 0; i < 81; i++)
                    if (givens[i] == 0 && (values[i] == 0 || IsWrong(i))) pool.Add(i);
                if (pool.Count == 0) return;
                idx = pool[UnityEngine.Random.Range(0, pool.Count)];
            }

            int v = HintValue(idx);
            if (v == 0) return;

            hintsLeft--;
            bool prevNotes = notesMode;
            notesMode = false;
            selected = idx;
            hintPlacing = true;
            PressNumber(v);
            hintPlacing = false;
            notesMode = prevNotes;
            RefreshBoard();
        }

        // Número correcto para la casilla 'idx'.
        int HintValue(int idx)
        {
            if (!relaxed) return solution[idx];
            // Varias soluciones: buscar una que respete pistas y tus números válidos.
            var fixedv = new int[81];
            for (int i = 0; i < 81; i++)
                if (i != idx && (givens[i] != 0 || (values[i] != 0 && !IsWrong(i)))) fixedv[i] = values[i];
            var s = SudokuPuzzle.SolveAny(fixedv);
            if (s == null)
            {
                // Tus números no llevan a ninguna solución: usar solo las pistas.
                for (int i = 0; i < 81; i++) fixedv[i] = givens[i];
                s = SudokuPuzzle.SolveAny(fixedv);
            }
            return s != null ? s[idx] : solution[idx];
        }

        // =====================================================================
        //  Navegación
        // =====================================================================
        void HideAll()
        {
            ClearStars();
            HideToast();
            menuScreen.SetActive(false);
            gameScreen.SetActive(false);
            timesScreen.SetActive(false);
            setupScreen.SetActive(false);
            winOverlay.SetActive(false);
            loadingOverlay.SetActive(false);
            shopScreen.SetActive(false);
            unlockOverlay.SetActive(false);
            HideMurdoku();
            HideMeowdoku();
            HideNumbers();
            HideProfile();
            levelOverlay.SetActive(false);
            deleteOverlay.SetActive(false);
        }

        void ShowMenu()
        {
            playing = false;
            HideAll();
            menuScreen.SetActive(true);
            RefreshMenuAvatar();
            RefreshLevel();
            ShowLevelUpIfPending();

            var saved = LoadSave();
            continueButton.gameObject.SetActive(saved != null);
            if (saved != null)
                continueLabel.text = "Clásico · " + DifficultyInfo.Name((Difficulty)saved.difficulty)
                                     + " · " + TimeStore.Format(saved.elapsed);
            FitMenu();
        }

        // Sin indicar juego, se muestra el elegido en el menú.
        void ShowTimes(Difficulty tab, string game = null)
        {
            playing = false;
            game = game ?? GameVariants.All[selectedVariant].Id;
            timesGame = Array.IndexOf(TimeStore.Games, game) >= 0 ? game : TimeStore.Classic;
            timesTab = tab;
            HideAll();
            timesScreen.SetActive(true);
            RefreshTimes();
        }

        // =====================================================================
        //  Lógica de partida
        // =====================================================================
        void StartNewGame(Difficulty d)
        {
            StopAllCoroutines();
            // Si se cortó una animación de castigo: desbloquear y limpiar su capa.
            fxPlaying = false;
            boardRect.anchoredPosition = BoardPos;
            foreach (Transform c in boltRoot) Destroy(c.gameObject);
            // Objetos vivos que un tema puede estar animando (casillas, cronómetro): a su estado construido.
            for (int i = 0; i < 81; i++)
            {
                cells[i].rect.localScale = Vector3.one;
                cells[i].rect.anchoredPosition = new Vector2(BoardPad + CellOffset(i % 9), -(BoardPad + CellOffset(i / 9)));
            }
            timerText.color = ColInk;
            timerText.rectTransform.anchoredPosition = new Vector2(-40, -30);
            StartCoroutine(StartNewGameRoutine(d));
        }

        IEnumerator StartNewGameRoutine(Difficulty d)
        {
            HideAll();
            loadingText.text = "Generando sudoku…";
            loadingOverlay.SetActive(true);
            yield return null;
            yield return null; // deja pintar el cartel antes de generar
            yield return Ads.ShowFirstGameAd(); // anuncio solo en la primera partida del jugador

            var puzzle = SudokuPuzzle.Generate(d);
            difficulty = d;
            Array.Copy(puzzle.Givens, givens, 81);
            Array.Copy(puzzle.Solution, solution, 81);
            Array.Copy(puzzle.Givens, values, 81);
            Array.Clear(notes, 0, 81);
            elapsed = 0;
            mistakes = 0;
            relaxed = false;
            gameMask = enabledMask;
            hintsLeft = Punishments.HintsFor(gameMask);
            BeginPlaying();
        }

        void ContinueGame()
        {
            var s = LoadSave();
            if (s == null) { ShowMenu(); return; }
            difficulty = (Difficulty)s.difficulty;
            Array.Copy(s.givens, givens, 81);
            Array.Copy(s.solution, solution, 81);
            Array.Copy(s.values, values, 81);
            Array.Copy(s.notes, notes, 81);
            elapsed = s.elapsed;
            mistakes = s.mistakes;
            relaxed = s.relaxed;
            gameMask = s.punishMask >= 0 ? (s.punishMask & Punishments.AllMask) : Punishments.AllMask;
            hintsLeft = s.hints >= 0 ? s.hints : Punishments.HintsFor(gameMask);
            BeginPlaying();
        }

        void BeginPlaying()
        {
            selected = -1;
            notesMode = false;
            undoStack.Clear();
            lastShownSecond = -1;
            HideAll();
            gameScreen.SetActive(true);
            difficultyText.text = DifficultyInfo.Name(difficulty);
            timerText.text = TimeStore.Format(elapsed);
            playing = true;
            fxPlaying = false;
            lockRemaining = 0f;
            blindRemaining = 0f;
            boardCover.SetActive(false);
            lettersRemaining = 0f;
            Array.Clear(asLetter, 0, 81);
            HideToast();
            UpdateErrorsText();
            RefreshBoard();
        }

        void SelectCell(int idx)
        {
            if (!playing || fxPlaying) return;
            selected = idx;
            RefreshBoard();
        }

        void PressNumber(int n)
        {
            if (!playing || IsLocked || selected < 0 || givens[selected] != 0) return;
            int i = selected;
            var step = new List<int[]>();
            int completedBefore = notesMode ? 0 : CompletedMask();
            bool madeMistake = false;

            if (notesMode)
            {
                if (values[i] != 0) return;
                Record(step, i);
                notes[i] ^= 1 << n;
            }
            else
            {
                Record(step, i);
                asLetter[i] = false; // lo nuevo siempre se ve como número
                if (values[i] == n)
                {
                    values[i] = 0;
                }
                else
                {
                    values[i] = n;
                    madeMistake = IsWrong(i);
                    notes[i] = 0;
                    // quitar la nota n de las casillas relacionadas
                    int r = i / 9, c = i % 9, br = r / 3 * 3, bc = c / 3 * 3;
                    for (int k = 0; k < 81; k++)
                    {
                        int kr = k / 9, kc = k % 9;
                        bool peer = kr == r || kc == c || (kr / 3 * 3 == br && kc / 3 * 3 == bc);
                        if (peer && (notes[k] & (1 << n)) != 0)
                        {
                            Record(step, k);
                            notes[k] &= ~(1 << n);
                        }
                    }
                }
            }
            undoStack.Add(step);
            RefreshBoard();
            bool won = CheckWin();
            int newly = notesMode ? 0 : (CompletedMask() & ~completedBefore);
            if (!won && newly != 0) OnUnitsCompleted(newly);
            if (madeMistake && !hintPlacing) RegisterMistake();
        }

        void EraseSelected()
        {
            if (!playing || IsLocked || selected < 0 || givens[selected] != 0) return;
            if (values[selected] == 0 && notes[selected] == 0) return;
            var step = new List<int[]>();
            Record(step, selected);
            values[selected] = 0;
            notes[selected] = 0;
            asLetter[selected] = false;
            undoStack.Add(step);
            RefreshBoard();
        }

        void ToggleNotes()
        {
            notesMode = !notesMode;
            RefreshBoard();
        }

        void Undo()
        {
            if (!playing || IsLocked || undoStack.Count == 0) return;
            var step = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            for (int k = step.Count - 1; k >= 0; k--)
            {
                var ch = step[k];
                values[ch[0]] = ch[1];
                notes[ch[0]] = ch[2];
            }
            RefreshBoard();
        }

        void Record(List<int[]> step, int idx)
        {
            step.Add(new[] { idx, values[idx], notes[idx] });
        }

        bool CheckWin()
        {
            for (int i = 0; i < 81; i++)
                if (values[i] == 0 || IsWrong(i)) return false;

            playing = false;
            ClearSave();

            float t = elapsed;
            var before = TimeStore.Load(difficulty);
            int rank = 1;
            foreach (var r in before) if (r.seconds <= t) rank++;
            bool best = TimeStore.Add(difficulty, t);
            int reward = Gems.RewardFor(difficulty);
            Gems.Add(reward);
            int xp = GainXp(difficulty);

            timerText.text = TimeStore.Format(t);
            winTime.text = TimeStore.Format(t);
            winTitle.text = best ? "¡Nuevo récord!" : "¡Completado!";
            winInfo.text = DifficultyInfo.Name(difficulty) + "\nPuesto #" + rank + " de " + (before.Count + 1)
                           + "\nErrores: " + mistakes + "   ·   +" + reward + (reward == 1 ? " gema" : " gemas") + "   ·   +" + xp + " XP";
            winOverlay.SetActive(true);
            PlaySound(fanfareClip);
            StartStarShower();
            ShowLevelUpIfPending();
            return true;
        }

        // =====================================================================
        //  Pintado del tablero
        // =====================================================================
        void RefreshBoard()
        {
            int selVal = selected >= 0 ? values[selected] : 0;
            int sr = selected >= 0 ? selected / 9 : -1;
            int sc = selected >= 0 ? selected % 9 : -1;

            int[] counts = new int[10];

            for (int i = 0; i < 81; i++)
            {
                var cv = cells[i];
                int r = i / 9, c = i % 9;
                int v = values[i];
                bool given = givens[i] != 0;
                bool wrong = IsWrong(i);
                if (v != 0 && !wrong) counts[v]++;

                Color bg = ColCell;
                if (selected >= 0)
                {
                    bool related = r == sr || c == sc || (r / 3 == sr / 3 && c / 3 == sc / 3);
                    if (related) bg = ColRelated;
                    if (selVal != 0 && v == selVal) bg = ColSame;
                    if (i == selected) bg = ColSelected;
                }
                if (wrong) bg = ColWrongBg; // también en la casilla seleccionada, para que el error se vea
                if (Time.unscaledTime < flashUntil[i]) bg = ColFlash;
                cv.bg.color = bg;

                cv.value.text = v == 0 ? ""
                    : (asLetter[i] && !given) ? ((char)('A' + v - 1)).ToString()
                    : v.ToString();
                cv.value.color = wrong ? ColWrong : (given ? ColInk : ColUser);
                cv.value.font = given ? Themes.Current.GivenDigits : Themes.Current.UserDigits;

                RefreshNotes(cv, v == 0 ? notes[i] : 0);
            }

            for (int n = 1; n <= 9; n++)
            {
                bool done = counts[n] >= 9;
                SetEnabled(numButtons[n], !done && !IsLocked);
            }

            notesLabel.text = notesMode ? "Notas: SÍ" : "Notas: NO";
            notesFill.color = notesMode ? ColAccent : ColCard;
            notesLabel.color = notesMode ? Color.white : ColAccentDark;
            SetEnabled(undoButton, undoStack.Count > 0 && !IsLocked);
            SetEnabled(eraseButton, !IsLocked);
            SetEnabled(notesButton, !IsLocked);
            hintLabel.text = "Pista (" + hintsLeft + ")";
            SetEnabled(hintButton, hintsLeft > 0 && !IsLocked);
        }

        void RefreshNotes(CellView cv, int mask)
        {
            if (mask == 0 && cv.notes == null) return;
            if (cv.notes == null)
            {
                cv.notes = new Text[10];
                float s = CellSize / 3f;
                for (int n = 1; n <= 9; n++)
                {
                    var t = NewText(cv.rect, n.ToString(), 26, ColMuted);
                    int col = (n - 1) % 3, row = (n - 1) / 3;
                    Set(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * s, -row * s), new Vector2(s, s));
                    cv.notes[n] = t;
                }
            }
            for (int n = 1; n <= 9; n++)
                cv.notes[n].gameObject.SetActive((mask & (1 << n)) != 0);
        }

        // =====================================================================
        //  Errores y castigos (1 castigo por cada error)
        // =====================================================================
        void RegisterMistake()
        {
            mistakes++;
            UpdateErrorsText();
            // 1 castigo por cada error, solo entre los castigos elegidos para esta partida
            var p = Punishments.Pick(difficulty, gameMask);
            if (p != null)
            {
                struck.Clear();
                var before = (int[])values.Clone();
                float elapsedBefore = elapsed;
                // Lo que se veía antes del castigo (PressNumber ya repintó el tablero con el error).
                var look = new CellLook[81];
                for (int i = 0; i < 81; i++)
                {
                    var cv = cells[i];
                    look[i] = new CellLook { Text = cv.value.text, Color = cv.value.color, Font = cv.value.font, Bg = cv.bg.color,
                                             Notes = values[i] == 0 ? notes[i] : 0 };
                }
                fxPlaying = true; // bloquea ya, para que ApplyPunishment pinte el teclado deshabilitado
                ApplyPunishment(p);
                var fx = MakeFx(p.Kind, new List<int>(struck), struck.ConvertAll(i => before[i]));
                fx.Punishment = p;
                fx.AddedSeconds = elapsed - elapsedBefore;
                fx.PrevLook = look;
                StartCoroutine(PlayFx(fx));
            }
            else ShowToast("¡Error! (castigos desactivados)", 2.5f, C("#E08A00"));
        }

        PunishmentFx MakeFx(PunishmentKind kind, List<int> cells, List<int> prev) => new PunishmentFx
        {
            Kind = kind, Cells = cells, PrevValues = prev, Blind = blindRemaining > 0f,
            Board = boardRect, FxLayer = boltRoot, Keypad = keypadArea, Timer = timerText.rectTransform,
            CellPos = CellPos, Play = PlaySound, Host = this,
            StillLocked = () => lockRemaining > 0f,
            StillBlind = () => blindRemaining > 0f,
        };

        // Avanza la animación a mano: si el tema lanza una excepción, se registra y el juego se desbloquea igual.
        IEnumerator PlayFx(PunishmentFx fx)
        {
            IEnumerator anim = null;
            try { anim = Themes.Current.Play(fx); } catch (Exception e) { Debug.LogException(e); }
            while (anim != null)
            {
                object step;
                try { if (!anim.MoveNext()) break; step = anim.Current; }
                catch (Exception e) { Debug.LogException(e); break; }
                yield return step;
            }
            fxPlaying = false;
            RefreshBoard();
        }

        void UpdateErrorsText()
        {
            string s = "Errores: " + mistakes + "   ·   cada error = castigo";
            if (lettersRemaining > 0f)
            {
                lastLettersSecond = Mathf.CeilToInt(lettersRemaining);
                s += "   ·   letras " + lastLettersSecond + " s";
            }
            errorsText.text = s;
        }

        void EndLetters()
        {
            var was = new List<int>();
            for (int i = 0; i < 81; i++) if (asLetter[i] && values[i] != 0) was.Add(i);
            lettersRemaining = 0f;
            Array.Clear(asLetter, 0, 81);
            UpdateErrorsText();
            RefreshBoard();
            Themes.Current.OnLettersEnd(MakeFx(PunishmentKind.Letters, was, was.ConvertAll(i => values[i])));
        }

        void ApplyPunishment(Punishment p)
        {
            string msg = "¡Castigo! " + p.Title;
            switch (p.Kind)
            {
                case PunishmentKind.AddTime:
                    elapsed += p.Amount;
                    timerText.text = TimeStore.Format(elapsed);
                    lastShownSecond = -1;
                    break;

                case PunishmentKind.RemoveGivens:
                {
                    var pool = new List<int>();
                    // No se borran pistas que delatan un error del jugador: sin ellas el error dejaría de verse.
                    for (int i = 0; i < 81; i++) if (givens[i] != 0 && !ExposesMistake(i)) pool.Add(i);
                    for (int k = pool.Count - 1; k > 0; k--)
                    {
                        int j = UnityEngine.Random.Range(0, k + 1);
                        int tmp = pool[k]; pool[k] = pool[j]; pool[j] = tmp;
                    }
                    int removed = 0;

                    // 1ª pasada: primero se quitan pistas que mantienen la solución única.
                    if (!relaxed)
                    {
                        for (int k = 0; k < pool.Count && removed < p.Amount; )
                        {
                            int idx = pool[k];
                            givens[idx] = 0;
                            if (SudokuPuzzle.HasUniqueSolution(givens))
                            {
                                ClearCell(idx);
                                pool.RemoveAt(k);
                                removed++;
                            }
                            else
                            {
                                givens[idx] = solution[idx];
                                k++;
                            }
                        }
                    }

                    // 2ª pasada: si faltan, se quitan igual. El sudoku pasa a tener varias
                    // soluciones y se juzga por conflictos (modo "relajado").
                    while (removed < p.Amount && pool.Count > 0)
                    {
                        int idx = pool[pool.Count - 1];
                        pool.RemoveAt(pool.Count - 1);
                        givens[idx] = 0;
                        ClearCell(idx);
                        removed++;
                        relaxed = true;
                    }
                    if (removed == 0)
                    {
                        elapsed += p.Seconds;
                        lastShownSecond = -1;
                        msg = "¡Castigo! +" + Mathf.RoundToInt(p.Seconds) + " segundos al tiempo";
                    }
                    else
                    {
                        msg = removed == 1 ? "¡Castigo! Se borra 1 número original"
                                           : "¡Castigo! Se borran " + removed + " números originales";
                    }
                    break;
                }

                case PunishmentKind.LockInput:
                    lockRemaining = p.Amount;
                    msg = "¡Castigo! Teclado bloqueado: " + p.Amount + " s";
                    break;

                case PunishmentKind.Letters:
                {
                    int count = 0;
                    for (int i = 0; i < 81; i++)
                    {
                        bool mine = givens[i] == 0 && values[i] != 0;
                        asLetter[i] = mine;
                        if (mine) count++;
                    }
                    if (count == 0)
                    {
                        elapsed += 20;
                        lastShownSecond = -1;
                        msg = "¡Castigo! +20 segundos al tiempo";
                        break;
                    }
                    lettersRemaining = p.Seconds;
                    lastLettersSecond = -1;
                    UpdateErrorsText();
                    msg = "¡Castigo! Tus números son letras (A=1 … I=9)";
                    break;
                }

                case PunishmentKind.ClearNotes:
                    Array.Clear(notes, 0, 81);
                    undoStack.Clear();
                    break;

                case PunishmentKind.RemoveNumbers:
                {
                    int count = RemoveCorrectNumbers(p.Amount);
                    if (count == 0)
                    {
                        // Nada que borrar: se compensa con tiempo extra
                        elapsed += 20;
                        lastShownSecond = -1;
                        msg = "¡Castigo! +20 segundos al tiempo";
                        break;
                    }
                    msg = "¡Castigo! Se borran " + count + " de tus números";
                    break;
                }

                case PunishmentKind.BlindRemove:
                {
                    // Se tapa el tablero, se borran los números sin que se vea cuáles
                    // y al acabar el tiempo se vuelve a mostrar.
                    int count = RemoveCorrectNumbers(p.Amount);
                    if (count == 0)
                    {
                        elapsed += 20;
                        lastShownSecond = -1;
                        msg = "¡Castigo! +20 segundos al tiempo";
                        break;
                    }
                    blindRemoved = count;
                    blindRemaining = p.Seconds;
                    boardCover.SetActive(true);
                    SetBlindText();
                    ShowToast(toastText.text, p.Seconds + 1f, ColToastPunish);
                    RefreshBoard();
                    return;
                }

                case PunishmentKind.NewPuzzle:
                {
                    // Solo se conservan los números correctos del jugador: si se conservaran los
                    // erróneos, el sudoku nuevo se construiría a su alrededor y el error pasaría a ser correcto.
                    var keep = new int[81];
                    for (int i = 0; i < 81; i++)
                        if (givens[i] == 0 && values[i] != 0 && !IsWrong(i)) keep[i] = values[i];
                    var np = SudokuPuzzle.GenerateAround(difficulty, keep);
                    if (np == null)
                    {
                        elapsed += 60;
                        lastShownSecond = -1;
                        msg = "¡Castigo! +60 segundos al tiempo";
                        break;
                    }
                    Array.Copy(np.Givens, givens, 81);
                    Array.Copy(np.Solution, solution, 81);
                    relaxed = false; // el sudoku nuevo vuelve a tener solución única
                    for (int i = 0; i < 81; i++) values[i] = givens[i] != 0 ? givens[i] : keep[i];
                    Array.Clear(notes, 0, 81);
                    undoStack.Clear();
                    selected = -1;
                    ShowToast("¡Castigo! Sudoku nuevo con tus números", 3.5f, ColToastPunish);
                    RefreshBoard();
                    CheckWin(); // por si tus números ya completan el sudoku nuevo
                    return;
                }

                case PunishmentKind.ResetBoard:
                    for (int i = 0; i < 81; i++) if (givens[i] == 0 && values[i] != 0) struck.Add(i);
                    Array.Copy(givens, values, 81);
                    Array.Clear(notes, 0, 81);
                    undoStack.Clear();
                    break;
            }

            ShowToast(msg, 3.5f, ColToastPunish);
            RefreshBoard();
        }

        void ClearCell(int idx)
        {
            struck.Add(idx);
            values[idx] = 0;
            notes[idx] = 0;
            asLetter[idx] = false;
        }

        // ¿El número de la casilla i (puesto por el jugador) es un error?
        //  - Modo normal (solución única): error si no coincide con la solución.
        //  - Modo relajado (se borraron pistas imprescindibles y hay varias soluciones):
        //    error solo si repite número en su fila, columna o caja.
        bool IsWrong(int i)
        {
            if (values[i] == 0 || givens[i] != 0) return false;
            return relaxed ? Conflicts(i) : values[i] != solution[i];
        }

        // ¿La pista g repite número con algún error del jugador en su fila, columna o caja?
        bool ExposesMistake(int g)
        {
            int r = g / 9, c = g % 9;
            for (int k = 0; k < 81; k++)
            {
                if (k == g || values[k] != givens[g] || !IsWrong(k)) continue;
                int kr = k / 9, kc = k % 9;
                if (kr == r || kc == c || (kr / 3 == r / 3 && kc / 3 == c / 3)) return true;
            }
            return false;
        }

        bool Conflicts(int i)
        {
            int v = values[i];
            if (v == 0) return false;
            int r = i / 9, c = i % 9, br = r / 3 * 3, bc = c / 3 * 3;
            for (int k = 0; k < 81; k++)
            {
                if (k == i || values[k] != v) continue;
                int kr = k / 9, kc = k % 9;
                if (kr == r || kc == c || (kr / 3 * 3 == br && kc / 3 * 3 == bc)) return true;
            }
            return false;
        }

        // Borra hasta 'amount' números que el jugador había puesto bien. Devuelve cuántos borró.
        int RemoveCorrectNumbers(int amount)
        {
            var pool = new List<int>();
            for (int i = 0; i < 81; i++)
                if (givens[i] == 0 && values[i] != 0 && !IsWrong(i)) pool.Add(i);
            int count = Mathf.Min(amount, pool.Count);
            for (int k = 0; k < count; k++)
            {
                int j = UnityEngine.Random.Range(0, pool.Count);
                struck.Add(pool[j]);
                values[pool[j]] = 0;
                notes[pool[j]] = 0;
                pool.RemoveAt(j);
            }
            if (count > 0) undoStack.Clear();
            return count;
        }

        void SetBlindText()
        {
            int s = Mathf.CeilToInt(blindRemaining);
            boardCoverText.text = "Tablero oculto\n" + s;
            toastText.text = "¡Castigo! Tablero oculto: " + s + " s";
        }

        void EndBlind()
        {
            blindRemaining = 0f;
            boardCover.SetActive(false);
            RefreshBoard();
            ShowToast("¡Castigo! Se borraron " + blindRemoved + " de tus números", 3.5f, ColToastPunish);
        }

        void ShowToast(string text, float seconds, Color color)
        {
            toastText.text = text;
            toastImage.color = color;
            toastImage.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + seconds;
        }

        void HideToast()
        {
            if (toastImage != null) toastImage.gameObject.SetActive(false);
        }

        // =====================================================================
        //  Líneas / bloques completados, sonido y estrellas
        // =====================================================================
        // Unidades: 0-8 filas, 9-17 columnas, 18-26 cajas.
        static int UnitCell(int u, int k)
        {
            if (u < 9) return u * 9 + k;
            if (u < 18) return k * 9 + (u - 9);
            int b = u - 18;
            return (b / 3 * 3 + k / 3) * 9 + (b % 3 * 3 + k % 3);
        }

        // Bit u activo = la unidad u está completa y correcta.
        int CompletedMask()
        {
            int mask = 0;
            for (int u = 0; u < 27; u++)
            {
                bool ok = true;
                for (int k = 0; k < 9 && ok; k++)
                {
                    int idx = UnitCell(u, k);
                    if (values[idx] == 0 || IsWrong(idx)) ok = false;
                }
                if (ok) mask |= 1 << u;
            }
            return mask;
        }

        void OnUnitsCompleted(int mask)
        {
            PlaySound(chimeClip);
            float until = Time.unscaledTime + 0.6f;
            for (int u = 0; u < 27; u++)
            {
                if ((mask & (1 << u)) == 0) continue;
                for (int k = 0; k < 9; k++) flashUntil[UnitCell(u, k)] = until;
            }
            flashing = true;
            flashEnd = until;
            RefreshBoard();
        }

        void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSrc != null) audioSrc.PlayOneShot(clip, 0.9f);
        }

        void BuildAudio()
        {
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.spatialBlend = 0f;
            // Campanita ascendente (Do-Mi-Sol agudos)
            chimeClip = Synth(new[] { 1046.5f, 1318.5f, 1568f }, new[] { 0f, 0.08f, 0.16f }, 1.0f);
            // Fanfarria de victoria: arpegio + acorde final
            fanfareClip = Synth(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1046.5f, 1318.5f, 1568f },
                                new[] { 0f, 0.12f, 0.24f, 0.36f, 0.6f, 0.6f, 0.6f }, 2.4f);
        }

        // Sintetiza notas con decaimiento (tipo campana) en un AudioClip mono.
        static AudioClip Synth(float[] freqs, float[] starts, float length)
        {
            const int rate = 44100;
            int n = (int)(rate * length);
            var data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int s0 = (int)(starts[k] * rate);
                float f = freqs[k];
                for (int s = s0; s < n; s++)
                {
                    float t = (s - s0) / (float)rate;
                    float env = Mathf.Exp(-t * 4f) * Mathf.Min(1f, t * 300f);
                    if (env < 0.0005f) break;
                    float ph = 2f * Mathf.PI * f * t;
                    data[s] += (Mathf.Sin(ph) + 0.35f * Mathf.Sin(2f * ph) + 0.12f * Mathf.Sin(3f * ph)) * env * 0.22f;
                }
            }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create("synth", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- Capa de efectos de castigo (la usan los temas) ----------
        void BuildLightning()
        {
            boltRoot = NewRect("Lightning", safeRoot);
            Stretch(boltRoot);
        }

        Vector2 CellPos(int i)
        {
            var r = cells[i].rect;
            return boltRoot.InverseTransformPoint(r.TransformPoint(r.rect.center));
        }

        // ---------- Lluvia de estrellas ----------
        void BuildStars()
        {
            if (starSprite == null) starSprite = MakeStarSprite();
            starRoot = NewRect("Stars", safeRoot);
            Stretch(starRoot);
            for (int i = 0; i < 70; i++)
            {
                var img = NewImage("Star", starRoot, Color.white);
                img.sprite = starSprite;
                img.raycastTarget = false;
                Set(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
                img.gameObject.SetActive(false);
                stars.Add(new Star { rt = img.rectTransform, img = img, done = true });
            }
        }

        void StartStarShower()
        {
            float w = starRoot.rect.width, h = starRoot.rect.height;
            foreach (var s in stars)
            {
                s.size = UnityEngine.Random.Range(36f, 90f);
                s.x = UnityEngine.Random.Range(-w / 2f, w / 2f);
                s.y = h / 2f + s.size;
                s.speed = UnityEngine.Random.Range(350f, 800f);
                s.rot = UnityEngine.Random.Range(0f, 360f);
                s.rotSpeed = UnityEngine.Random.Range(-180f, 180f);
                s.delay = UnityEngine.Random.Range(0.05f, 3.5f);
                s.sway = UnityEngine.Random.Range(20f, 70f);
                s.phase = UnityEngine.Random.Range(0f, 6.28f);
                s.rt.sizeDelta = new Vector2(s.size, s.size);
                s.img.color = C(StarColors[UnityEngine.Random.Range(0, StarColors.Length)]);
                s.img.gameObject.SetActive(false);
                s.done = false;
            }
            starsActive = true;
        }

        void UpdateStars()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float h = starRoot.rect.height;
            bool any = false;
            foreach (var s in stars)
            {
                if (s.done) continue;
                any = true;
                if (s.delay > 0f)
                {
                    s.delay -= dt;
                    if (s.delay > 0f) continue;
                    s.img.gameObject.SetActive(true);
                }
                s.y -= s.speed * dt;
                s.rot += s.rotSpeed * dt;
                s.phase += dt * 2f;
                s.rt.anchoredPosition = new Vector2(s.x + Mathf.Sin(s.phase) * s.sway, s.y);
                s.rt.localRotation = Quaternion.Euler(0, 0, s.rot);
                if (s.y < -h / 2f - s.size)
                {
                    s.done = true;
                    s.img.gameObject.SetActive(false);
                }
            }
            if (!any) starsActive = false;
        }

        void ClearStars()
        {
            starsActive = false;
            foreach (var s in stars)
            {
                s.done = true;
                s.img.gameObject.SetActive(false);
            }
        }

        // Estrella de 5 puntas dibujada por código (blanca, se tiñe con Image.color).
        static Sprite MakeStarSprite()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? 0.48f : 0.2f;
                poly[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    int cov = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / 3f) / N, (y + (sy + 0.5f) / 3f) / N);
                            if (InPoly(poly, p)) cov++;
                        }
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(cov * 255 / 9));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool InPoly(Vector2[] p, Vector2 pt)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if ((p[i].y > pt.y) != (p[j].y > pt.y) &&
                    pt.x < (p[j].x - p[i].x) * (pt.y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    inside = !inside;
            }
            return inside;
        }

        // =====================================================================
        //  Guardado de la partida en curso
        // =====================================================================
        void SaveIfPlaying()
        {
            if (!playing) return;
            var s = new SavedGame
            {
                difficulty = (int)difficulty,
                givens = givens, solution = solution, values = values, notes = notes,
                elapsed = elapsed,
                mistakes = mistakes,
                relaxed = relaxed,
                punishMask = gameMask,
                hints = hintsLeft
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        static SavedGame LoadSave()
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var s = JsonUtility.FromJson<SavedGame>(json);
                if (s == null || s.givens == null || s.givens.Length != 81 || s.solution == null || s.solution.Length != 81
                    || s.values == null || s.values.Length != 81 || s.notes == null || s.notes.Length != 81
                    || s.difficulty < 0 || s.difficulty >= DifficultyInfo.Count) return null;
                return s;
            }
            catch (Exception) { return null; }
        }

        static void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        // =====================================================================
        //  Helpers de UI
        // =====================================================================
        internal static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Stretch(RectTransform rt, Vector2 aMin, Vector2 aMax, float left, float right)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = new Vector2(left, 0); rt.offsetMax = new Vector2(-right, 0);
        }

        internal static void Set(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Fixed(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        internal static Image NewImage(string name, Transform parent, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text NewText(Transform parent, string s, int size, Color color,
                     TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, Font f = null)
        {
            var rt = NewRect("Text", parent);
            Stretch(rt);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f ?? (style == FontStyle.Bold ? UiKit.Bold : UiKit.Body);
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = FontStyle.Normal; // el peso viene de la fuente
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        Button NewButton(Transform parent, string label, Color bg, Color fg, int fontSize, UnityAction onClick)
        {
            var img = NewImage("Button", parent, bg);
            UiKit.Round(img, 16 * 2.77f);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.5f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);
            NewText(img.transform, label, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.SemiBold);
            return btn;
        }
    }
}
