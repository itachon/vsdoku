using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    [Serializable]
    class MurdokuSave
    {
        public int[] at;     // persona -> casilla (-1 = sin colocar)
        public bool[] marks; // casillas descartadas con ×
        public float elapsed;
        public int hints = SudokuGame.MurdokuHints;
        public bool solved;
        public float best;
    }

    /// <summary>Pantallas de Murdoku: lista de casos, partida y caso resuelto.</summary>
    public partial class SudokuGame
    {
        internal const int MurdokuHints = 3;
        const float MkBoard = 840f;

        static readonly string[] MkRoomColors = { "#FDE2E4", "#DDEBFB", "#E2F3DC", "#FFF1C7", "#EBE3FB", "#D9F2EF" };
        static readonly string[] MkPeopleColors =
            { "#DC2626", "#2563EB", "#15803D", "#B45309", "#7C3AED", "#0E7490", "#BE185D", "#4D7C0F" };
        static Color MkDark => C("#1B1F3B");

        GameObject mkListScreen, mkScreen, mkWin;
        Text mkListTitle, mkTitle, mkStory, mkTimer, mkHintLabel, mkMarkLabel, mkWinText;
        RectTransform mkListContent;
        readonly Image[] mkRowFill = new Image[MurdokuPuzzle.Variations];
        readonly Text[] mkRowState = new Text[MurdokuPuzzle.Variations];
        RectTransform mkBoardRect, mkLegend, mkChips, mkClues;
        Image mkMarkFill;
        Image[] mkBadges;
        Text[] mkBadgeText;
        Image[] mkCrosses;
        readonly List<Image> mkChipFills = new List<Image>();
        readonly List<Image> mkClueFills = new List<Image>();

        Difficulty mkLevel;
        MurdokuPuzzle mk;
        MurdokuSave mkState;
        int mkPerson;
        bool mkMarking, mkPlaying;
        int mkShownSecond = -1;

        // v2: al añadir las ventanas cambiaron todos los casos y lo guardado antes ya no vale.
        static string MkKey(Difficulty d, int v) => "murdoku2_" + (int)d + "_" + v;

        static MurdokuSave MkLoad(Difficulty d, int v)
        {
            string json = PlayerPrefs.GetString(MkKey(d, v), "");
            if (!string.IsNullOrEmpty(json))
            {
                try { var s = JsonUtility.FromJson<MurdokuSave>(json); if (s != null) return s; }
                catch (Exception) { }
            }
            return new MurdokuSave();
        }

        void SaveMurdoku()
        {
            if (mk == null || mkState == null) return;
            PlayerPrefs.SetString(MkKey(mk.Level, mk.Variation), JsonUtility.ToJson(mkState));
            PlayerPrefs.Save();
        }

        void ChooseDifficulty(Difficulty d)
        {
            string game = GameVariants.All[selectedVariant].Id;
            if (game == "murdoku") ShowCases(d);
            else if (game == "meowdoku") StartCoroutine(OpenMeow(d, false));
            else if (game == "kakuro" || game == "kenken") StartCoroutine(OpenNumbers(game, d, false));
            else ShowSetup(d);
        }

        // ---------- Construcción ----------
        void BuildMurdoku()
        {
            mkPlaying = false;
            mk = null;
            BuildMurdokuList();
            BuildMurdokuBoard();
            BuildMurdokuWin();
            HideMurdoku();
        }

        void BuildMurdokuList()
        {
            var screen = NewScreen("MurdokuCases");
            mkListScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));
            mkListTitle = NewText(screen, "", 44, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(mkListTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(120, -30), new Vector2(760, 90));

            // Los casos no caben en una pantalla: lista con scroll
            var scrollRt = NewRect("Cases", screen);
            scrollRt.anchorMin = new Vector2(0.5f, 0); scrollRt.anchorMax = new Vector2(0.5f, 1);
            scrollRt.offsetMin = new Vector2(-500, 30);
            scrollRt.offsetMax = new Vector2(500, -160);
            var viewport = NewImage("Viewport", scrollRt, new Color(0, 0, 0, 0));
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            mkListContent = NewRect("Content", viewport.transform);
            mkListContent.anchorMin = new Vector2(0, 1); mkListContent.anchorMax = new Vector2(1, 1);
            mkListContent.pivot = new Vector2(0.5f, 1);
            mkListContent.sizeDelta = new Vector2(0, MurdokuPuzzle.Variations * 150);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = mkListContent;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            for (int i = 0; i < MurdokuPuzzle.Variations; i++)
            {
                int v = i;
                var scenario = MurdokuScenario.All[i % MurdokuScenario.All.Length];
                Image fill; Text lbl;
                var row = GameBtn(mkListContent, "", UiKit.SemiBold, 30, ColInk, () => StartCoroutine(OpenCase(v)), out fill, out lbl);
                Set((RectTransform)row.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -i * 150), new Vector2(1000, 136));
                mkRowFill[i] = fill;
                var name = NewText(fill.transform, (i + 1) + ". " + scenario.Title, 40, ColInk, TextAnchor.MiddleLeft, FontStyle.Bold);
                name.rectTransform.offsetMin = new Vector2(36, 44);
                var story = NewText(fill.transform, scenario.Story, 27, ColMuted, TextAnchor.MiddleLeft);
                story.rectTransform.offsetMin = new Vector2(36, 0);
                story.rectTransform.offsetMax = new Vector2(0, -52);
                mkRowState[i] = NewText(fill.transform, "", 30, ColAccentDark, TextAnchor.MiddleRight, FontStyle.Bold);
                mkRowState[i].rectTransform.offsetMin = new Vector2(0, 44);
                mkRowState[i].rectTransform.offsetMax = new Vector2(-30, 0);
            }
        }

        void BuildMurdokuBoard()
        {
            var screen = NewScreen("Murdoku");
            mkScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Casos", UiKit.SemiBold, 34, ColAccentDark, () => ShowCases(mkLevel), out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -20), new Vector2(200, 80));
            mkTitle = NewText(screen, "", 38, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(mkTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(580, 80));
            mkTimer = NewText(screen, "", 46, ColInk, TextAnchor.MiddleRight, FontStyle.Normal, UiKit.Display);
            Set(mkTimer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -20), new Vector2(220, 80));
            mkStory = NewText(screen, "", 28, ColMuted);
            Set(mkStory.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(1040, 42));

            var board = NewImage("Board", screen, MkDark);
            mkBoardRect = board.rectTransform;
            Set(mkBoardRect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -164), new Vector2(MkBoard + 12, MkBoard + 12));

            mkLegend = NewRect("Legend", screen);
            Set(mkLegend, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1034), new Vector2(1040, 100));
            mkChips = NewRect("Suspects", screen);
            Set(mkChips, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1142), new Vector2(1040, 104));

            // Pistas del caso, con scroll
            var panel = NewImage("CluesPanel", screen, ColCard);
            UiKit.Round(panel, 24f);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0); panel.rectTransform.anchorMax = new Vector2(0.5f, 1);
            panel.rectTransform.offsetMin = new Vector2(-520, 150);
            panel.rectTransform.offsetMax = new Vector2(520, -1258);
            panel.gameObject.AddComponent<RectMask2D>();
            mkClues = NewRect("Content", panel.transform);
            mkClues.anchorMin = new Vector2(0, 1); mkClues.anchorMax = new Vector2(1, 1);
            mkClues.pivot = new Vector2(0.5f, 1);
            mkClues.offsetMin = mkClues.offsetMax = Vector2.zero;
            var vl = mkClues.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 4; vl.padding = new RectOffset(10, 10, 10, 10);
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            mkClues.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = mkClues;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            // Herramientas
            var mark = GameBtn(screen, "", UiKit.SemiBold, 34, ColAccentDark, () => { mkMarking = !mkMarking; RefreshMurdoku(); },
                               out mkMarkFill, out mkMarkLabel);
            Set((RectTransform)mark.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-520, 25), new Vector2(250, 110));
            var hint = GameBtn(screen, "", UiKit.SemiBold, 34, ColAccentDark, UseMurdokuHint, out bf, out mkHintLabel);
            Set((RectTransform)hint.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-256, 25), new Vector2(220, 110));
            var clear = GameBtn(screen, "Vaciar", UiKit.SemiBold, 34, ColAccentDark, ClearMurdoku, out bf, out bl);
            Set((RectTransform)clear.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-22, 25), new Vector2(200, 110));
            var check = NewButton(screen, "Acusar", ColAccent, Color.white, 42, CheckMurdoku);
            Set((RectTransform)check.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(192, 25), new Vector2(328, 110));
        }

        void BuildMurdokuWin()
        {
            var overlay = NewImage("MurdokuWin", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.45f));
            Stretch(overlay.rectTransform);
            mkWin = overlay.gameObject;

            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 800));
            var title = NewText(card.transform, "¡Caso resuelto!", 72, ColGood, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(840, 110));
            mkWinText = NewText(card.transform, "", 40, ColInk);
            Set(mkWinText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(840, 320));

            Image nf, lf; Text tl;
            var next = GameBtn(card.transform, "Siguiente caso", UiKit.SemiBold, 44, ColAccentDark,
                () => StartCoroutine(OpenCase((mk.Variation + 1) % MurdokuPuzzle.Variations)), out nf, out tl);
            Set((RectTransform)next.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(760, 120));
            var list = GameBtn(card.transform, "Ver los casos", UiKit.SemiBold, 44, ColAccentDark, () => ShowCases(mkLevel), out lf, out tl);
            Set((RectTransform)list.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(760, 110));
        }

        // ---------- Navegación ----------
        void HideMurdoku()
        {
            if (mkPlaying) SaveMurdoku();
            mkPlaying = false;
            mkListScreen.SetActive(false);
            mkScreen.SetActive(false);
            mkWin.SetActive(false);
        }

        /// <summary>Botón «atrás» dentro de Murdoku; false si no se está en ninguna de sus pantallas.</summary>
        bool MurdokuBack()
        {
            if (mkWin.activeSelf || mkScreen.activeSelf) { ShowCases(mkLevel); return true; }
            if (mkListScreen.activeSelf) { ShowMenu(); return true; }
            return false;
        }

        void ShowCases(Difficulty d)
        {
            playing = false;
            mkLevel = d;
            HideAll();
            mkListScreen.SetActive(true);
            int n = MurdokuPuzzle.SizeFor(d);
            mkListTitle.text = "Murdoku · " + DifficultyInfo.Name(d) + " · " + n + "×" + n;
            mkListContent.anchoredPosition = Vector2.zero;
            for (int v = 0; v < MurdokuPuzzle.Variations; v++)
            {
                var s = MkLoad(d, v);
                mkRowState[v].text = s.solved ? "✓ " + TimeStore.Format(s.best) : s.elapsed > 0 ? "En curso" : "";
                mkRowFill[v].color = s.solved ? Color.Lerp(ColCard, ColGood, 0.15f) : ColCard;
            }
        }

        IEnumerator OpenCase(int variation)
        {
            HideAll();
            loadingText.text = "Preparando el caso…";
            loadingOverlay.SetActive(true);
            yield return null;
            yield return null; // deja pintar el cartel antes de generar
            yield return Ads.ShowFirstGameAd();

            mk = MurdokuPuzzle.Generate(mkLevel, variation);
            mkState = MkLoad(mkLevel, variation);
            int n = mk.Size;
            if (mkState.at == null || mkState.at.Length != n || mkState.marks == null || mkState.marks.Length != n * n)
            {
                mkState.at = new int[n];
                mkState.marks = new bool[n * n];
                for (int i = 0; i < n; i++) mkState.at[i] = -1;
            }
            if (mkState.solved) ResetCase(); // repetir un caso resuelto empieza de cero

            mkMarking = false;
            mkPerson = 0;
            mkShownSecond = -1;
            BuildCase();
            HideAll();
            mkScreen.SetActive(true);
            mkPlaying = true;
            RefreshMurdoku();
        }

        // Empezar de nuevo un caso ya resuelto (conserva el mejor tiempo).
        void ResetCase()
        {
            for (int i = 0; i < mkState.at.Length; i++) mkState.at[i] = -1;
            Array.Clear(mkState.marks, 0, mkState.marks.Length);
            mkState.elapsed = 0;
            mkState.hints = MurdokuHints;
            mkState.solved = false;
        }

        static void MkClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                child.SetActive(false); // Destroy es diferido: que no cuente en el layout
                Destroy(child);
            }
        }

        // Plano, leyenda, fichas de personas y lista de pistas del caso cargado.
        void BuildCase()
        {
            int n = mk.Size;
            mkTitle.text = mk.Scenario.Title;
            mkStory.text = mk.Scenario.Story;

            MkClearChildren(mkBoardRect);
            mkBadges = new Image[n * n];
            mkBadgeText = new Text[n * n];
            mkCrosses = new Image[n * n];
            float size = MkBoard / n;
            for (int i = 0; i < n * n; i++)
            {
                int idx = i, r = i / n, c = i % n;
                // Paredes: línea gruesa entre habitaciones distintas, fina dentro de la misma.
                float left = c > 0 && mk.Room[i - 1] != mk.Room[i] ? 4f : 1f;
                float right = c < n - 1 && mk.Room[i + 1] != mk.Room[i] ? 4f : 1f;
                float top = r > 0 && mk.Room[i - n] != mk.Room[i] ? 4f : 1f;
                float bottom = r < n - 1 && mk.Room[i + n] != mk.Room[i] ? 4f : 1f;

                var cell = NewImage("Cell" + i, mkBoardRect, C(MkRoomColors[mk.Room[i]]));
                Set(cell.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(6 + c * size + left, -(6 + r * size + top)), new Vector2(size - left - right, size - top - bottom));
                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = cell;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => TapMurdokuCell(idx));

                int o = mk.Object[i];
                if (o >= 0) MkDrawObject(cell.transform, mk.Scenario.Objects[o], size);

                mkCrosses[i] = CrossImage(cell.transform, size * 0.45f);
                mkCrosses[i].color = new Color(1, 1, 1, 0.8f);
                var badge = NewImage("Badge", cell.transform, Color.white);
                badge.raycastTarget = false;
                // sobre un objeto, la ficha va en la esquina para que se siga viendo el icono
                float b = size * (o >= 0 ? 0.46f : 0.58f);
                UiKit.Round(badge, b / 2f);
                var corner = o >= 0 ? new Vector2(1, 1) : new Vector2(0.5f, 0.5f);
                Set(badge.rectTransform, corner, corner, Vector2.zero, new Vector2(b, b));
                mkBadgeText[i] = NewText(badge.transform, "", Mathf.RoundToInt(b * 0.6f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                mkBadges[i] = badge;
            }

            // Ventanas: encima de las casillas, montadas sobre la pared exterior.
            for (int i = 0; i < n * n; i++)
                if (mk.Window[i] >= 0) MkDrawWindow(i / n, i % n, mk.Window[i], size);

            MkClearChildren(mkLegend);
            for (int r = 0; r < mk.RoomNames.Length; r++)
            {
                var item = NewImage("Room", mkLegend, C(MkRoomColors[r]));
                item.raycastTarget = false;
                UiKit.Round(item, 14f);
                Set(item.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(r % 3 * 350, -(r / 3) * 52), new Vector2(340, 46));
                NewText(item.transform, mk.RoomNames[r], 27, MkDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            MkClearChildren(mkChips);
            mkChipFills.Clear();
            float step = Mathf.Min(150f, 1040f / n), start = (1040f - step * n) / 2f;
            for (int p = 0; p < n; p++)
            {
                int person = p;
                Image fill; Text lbl;
                var chip = GameBtn(mkChips, "", UiKit.Bold, 30, ColInk, () => SelectPerson(person), out fill, out lbl);
                Set((RectTransform)chip.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(start + p * step + 4, 0), new Vector2(step - 8, 104));
                var initial = NewText(fill.transform, mk.People[p].Substring(0, 1), 44, MkColor(p), TextAnchor.MiddleCenter, FontStyle.Bold);
                initial.rectTransform.offsetMin = new Vector2(0, 30);
                var name = NewText(fill.transform, mk.People[p], mk.People[p].Length > 7 ? 18 : 23, ColInk);
                name.rectTransform.offsetMax = new Vector2(0, -56);
                mkChipFills.Add(fill);
            }

            MkClearChildren(mkClues);
            mkClueFills.Clear();
            var rules = NewText(mkClues, "Una persona por fila y columna; nadie sobre: "
                + string.Join(", ", Array.ConvertAll(Array.FindAll(mk.Scenario.Objects, x => !x.Walkable), x => x.Label.ToLower())) + ".\n"
                + "«Junto» = arriba, abajo o al lado, en la misma habitación. El norte está arriba.\n"
                + "Junto a una ventana = en una casilla con ventana en su pared.\n"
                + "El asesino es quien quedó a solas con " + mk.People[mk.Victim] + " (la víctima).", 25, ColMuted);
            Fixed(rules.gameObject, 142);
            for (int p = 0; p < n; p++)
            {
                var lines = new List<string>();
                foreach (var clue in mk.Clues)
                    if (clue.Person == p) lines.Add(mk.Describe(clue));
                if (p == mk.Victim) lines.Add("La víctima: estaba a solas con su asesino.");

                int person = p;
                Image fill;
                var row = BorderedButton(mkClues, UiKit.Border, ColCard, 1 * U, 10 * U, () => SelectPerson(person), out fill);
                Fixed(row.gameObject, 24 + lines.Count * 40);
                var who = NewText(fill.transform, mk.People[p], 31, MkColor(p), TextAnchor.UpperLeft, FontStyle.Bold);
                who.rectTransform.offsetMin = new Vector2(20, 0);
                who.rectTransform.offsetMax = new Vector2(0, -10);
                var text = NewText(fill.transform, string.Join("\n", lines), 29, ColInk, TextAnchor.UpperLeft);
                text.rectTransform.offsetMin = new Vector2(220, 0);
                text.rectTransform.offsetMax = new Vector2(0, -10);
                mkClueFills.Add(fill);
            }
            mkClues.anchoredPosition = Vector2.zero;
        }

        // Icono y nombre del objeto, sin fondo: las reglas dicen sobre cuáles no se puede estar.
        void MkDrawObject(Transform cell, MurdokuObject obj, float size)
        {
            var icon = NewImage("Object", cell, Color.white);
            icon.sprite = Resources.Load<Sprite>("Murdoku/Objects/" + obj.IconName);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Set(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -size * 0.04f),
                new Vector2(size * 0.72f, size * 0.72f));
            var label = NewText(cell, obj.Label, Mathf.RoundToInt(Mathf.Min(28, size * 0.17f)), MkDark,
                                TextAnchor.LowerCenter, FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(0, size * 0.04f);
        }

        // side: 0 norte, 1 sur, 2 oeste, 3 este. El dibujo es horizontal; en los lados se gira.
        void MkDrawWindow(int row, int col, int side, float size)
        {
            var img = NewImage("Window", mkBoardRect, Color.white);
            img.sprite = Resources.Load<Sprite>("Murdoku/Objects/ventana");
            img.raycastTarget = false;
            float length = size * 0.8f, along = (side < 2 ? col : row) * size + size / 2f;
            float edge = side == 0 || side == 2 ? 4f : MkBoard + 8f; // centro de la pared, desde la esquina del marco
            var pos = side < 2 ? new Vector2(6 + along, -edge) : new Vector2(edge, -(6 + along));
            Set(img.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), pos, new Vector2(length, 22));
            if (side >= 2) img.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        Color MkColor(int person) => person == mk.Victim ? MkDark : C(MkPeopleColors[person]);

        // ---------- Partida ----------
        void UpdateMurdoku()
        {
            if (!mkPlaying) return;
            mkState.elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f);
            int s = Mathf.FloorToInt(mkState.elapsed);
            if (s == mkShownSecond) return;
            mkShownSecond = s;
            mkTimer.text = TimeStore.Format(mkState.elapsed);
        }

        void SelectPerson(int p)
        {
            mkPerson = p;
            mkMarking = false;
            RefreshMurdoku();
        }

        int PersonAt(int cell) => Array.IndexOf(mkState.at, cell);

        void TapMurdokuCell(int cell)
        {
            if (!mkPlaying) return;
            int here = PersonAt(cell);
            if (mk.Blocked(cell))
            {
                ShowNotice("Ahí no cabe nadie: " + mk.Scenario.Objects[mk.Object[cell]].Label);
                return;
            }
            if (mkMarking)
            {
                if (here < 0) mkState.marks[cell] = !mkState.marks[cell];
            }
            else if (here == mkPerson) mkState.at[mkPerson] = -1;
            else if (here >= 0) mkPerson = here;
            else
            {
                mkState.at[mkPerson] = cell;
                mkState.marks[cell] = false;
                SelectNextUnplaced();
            }
            RefreshMurdoku();
        }

        void SelectNextUnplaced()
        {
            for (int k = 1; k <= mk.Size; k++)
            {
                int p = (mkPerson + k) % mk.Size;
                if (mkState.at[p] < 0) { mkPerson = p; return; }
            }
        }

        void RefreshMurdoku()
        {
            int n = mk.Size;
            for (int i = 0; i < n * n; i++)
            {
                int p = PersonAt(i);
                mkBadges[i].gameObject.SetActive(p >= 0);
                bool cross = p < 0 && mkState.marks[i];
                if (cross != mkCrosses[i].gameObject.activeSelf)
                {
                    mkCrosses[i].gameObject.SetActive(cross);
                    if (cross) Pop(mkCrosses[i].rectTransform);
                }
                if (p < 0) continue;
                // aviso si comparte fila o columna con otra persona
                bool clash = false;
                for (int q = 0; q < n; q++)
                {
                    int other = mkState.at[q];
                    if (q != p && other >= 0 && (other / n == i / n || other % n == i % n)) clash = true;
                }
                mkBadges[i].color = clash ? C("#FF0033") : MkColor(p);
                mkBadgeText[i].text = mk.People[p].Substring(0, 1) + (clash ? "!" : "");
            }
            for (int p = 0; p < n; p++)
            {
                bool sel = p == mkPerson;
                mkChipFills[p].color = sel ? ColSelected : mkState.at[p] >= 0 ? ColRelated : ColCard;
                mkClueFills[p].color = sel ? ColSelected : ColCard;
            }
            mkMarkLabel.text = mkMarking ? "Marcar ×: SÍ" : "Marcar ×: NO";
            mkMarkFill.color = mkMarking ? ColSelected : ColCard;
            mkHintLabel.text = "Pista (" + mkState.hints + ")";
        }

        void ClearMurdoku()
        {
            if (!mkPlaying) return;
            for (int i = 0; i < mkState.at.Length; i++) mkState.at[i] = -1;
            Array.Clear(mkState.marks, 0, mkState.marks.Length);
            mkPerson = 0;
            RefreshMurdoku();
        }

        // Coloca en su sitio a la persona elegida (o a la primera que esté mal).
        void UseMurdokuHint()
        {
            if (!mkPlaying) return;
            if (mkState.hints <= 0) { ShowNotice("No quedan pistas en este caso"); return; }
            int p = mkPerson;
            if (mkState.at[p] == mk.Solution[p])
                for (p = 0; p < mk.Size && mkState.at[p] == mk.Solution[p]; p++) { }
            if (p >= mk.Size) return;

            int cell = mk.Solution[p], here = PersonAt(cell);
            if (here >= 0) mkState.at[here] = -1;
            mkState.at[p] = cell;
            mkState.marks[cell] = false;
            mkState.hints--;
            mkPerson = p;
            SelectNextUnplaced();
            RefreshMurdoku();
            ShowNotice("Pista: " + mk.People[p] + " ya está en su sitio");
        }

        void CheckMurdoku()
        {
            if (!mkPlaying) return;
            int missing = 0, wrong = 0;
            for (int p = 0; p < mk.Size; p++)
            {
                if (mkState.at[p] < 0) missing++;
                else if (mkState.at[p] != mk.Solution[p]) wrong++;
            }
            if (missing > 0) { ShowNotice(missing == 1 ? "Falta 1 persona por colocar" : "Faltan " + missing + " personas por colocar"); return; }
            if (wrong > 0) { ShowNotice("Algo no encaja: " + wrong + " mal colocadas"); return; }

            mkPlaying = false;
            bool first = mkState.best <= 0f; // las gemas solo la primera vez que se resuelve el caso
            if (first || mkState.elapsed < mkState.best) mkState.best = Mathf.Max(0.01f, mkState.elapsed);
            mkState.solved = true;
            SaveMurdoku();
            // Repetir un caso ya resuelto no cuenta: la solución se conoce.
            if (first) TimeStore.Add("murdoku", mk.Level, mkState.elapsed);
            int reward = first ? Gems.RewardFor(mk.Level) : 0;
            Gems.Add(reward);
            int xp = first ? GainXp(mk.Level) : 0; // como las gemas: solo la primera vez
            PlaySound(fanfareClip);

            mkWinText.text = "El asesino es " + mk.People[mk.Murderer] + ".\nEstaba a solas con " + mk.People[mk.Victim]
                             + " en " + mk.RoomNames[mk.Room[mk.Solution[mk.Victim]]] + ".\n\nTiempo: " + TimeStore.Format(mkState.elapsed)
                             + (reward > 0 ? "\n+" + reward + (reward == 1 ? " gema" : " gemas") + "   ·   +" + xp + " XP" : "");
            mkWin.transform.SetAsLastSibling();
            mkWin.SetActive(true);
            ShowLevelUpIfPending();
        }
    }
}
