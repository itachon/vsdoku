using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    [Serializable]
    class NumberSave
    {
        public int size;
        public int[] solution;
        public bool[] white;           // Kakuro
        public int[] across, down;     // Kakuro
        public int[] cage, target, op; // KenKen
        public int[] values, notes;
        public float elapsed;
        public int hints = SudokuGame.NumHints;
    }

    /// <summary>Partida de Kakuro y de KenKen: comparten tablero, teclado, notas y pistas.</summary>
    public partial class SudokuGame
    {
        internal const int NumHints = 3;
        const float NumBoard = 1000f;

        GameObject numScreen, numOver;
        Text numTitle, numTimer, numRules, numNotesLabel, numHintLabel, numOverText;
        RectTransform numBoardRect, numPad;
        Image[] numCells;
        Text[] numDigits, numNoteTexts;

        string numGame;
        Difficulty numLevel;
        NumberSave numState;
        bool numPlaying, numNoting;
        int numSelected = -1, numShownSecond = -1;

        static string NumKey(string game, Difficulty d) => game + "_save_" + (int)d;
        bool Kakuro => numGame == "kakuro";
        bool NumOpen(int i) => !Kakuro || numState.white[i];

        // ---------- Construcción ----------
        void BuildNumbers()
        {
            numPlaying = false;
            numState = null;

            var screen = NewScreen("Numbers");
            numScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));
            numTitle = NewText(screen, "", 44, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(numTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(520, 90));
            numTimer = NewText(screen, "", 56, ColInk, TextAnchor.MiddleRight, FontStyle.Normal, UiKit.Display);
            Set(numTimer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(260, 90));

            var board = NewImage("Board", screen, C("#1B1F3B"));
            numBoardRect = board.rectTransform;
            Set(numBoardRect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(NumBoard + 12, NumBoard + 12));

            numPad = NewRect("Pad", screen);
            Set(numPad, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1180), new Vector2(1040, 130));
            numRules = NewText(screen, "", 32, ColMuted);
            Set(numRules.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1335), new Vector2(1040, 100));

            var notes = GameBtn(screen, "", UiKit.SemiBold, 34, ColAccentDark, ToggleNumNotes, out bf, out numNotesLabel);
            NumBottom(notes, 0);
            var erase = GameBtn(screen, "Borrar", UiKit.SemiBold, 34, ColAccentDark, EraseNumber, out bf, out bl);
            NumBottom(erase, 1);
            var hint = GameBtn(screen, "", UiKit.SemiBold, 34, ColAccentDark, UseNumberHint, out bf, out numHintLabel);
            NumBottom(hint, 2);
            var fresh = GameBtn(screen, "Nuevo", UiKit.SemiBold, 34, ColAccentDark,
                () => StartCoroutine(OpenNumbers(numGame, numLevel, true)), out bf, out bl);
            NumBottom(fresh, 3);

            var overlay = NewImage("NumberOver", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.45f));
            Stretch(overlay.rectTransform);
            numOver = overlay.gameObject;
            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 760));
            var title = NewText(card.transform, "¡Completado!", 72, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(820, 110));
            numOverText = NewText(card.transform, "", 44, ColInk);
            Set(numOverText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(820, 280));
            var again = NewButton(card.transform, "Otro tablero", ColAccent, Color.white, 46,
                () => StartCoroutine(OpenNumbers(numGame, numLevel, true)));
            Set((RectTransform)again.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(760, 120));
            var menu = GameBtn(card.transform, "Menú principal", UiKit.SemiBold, 44, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)menu.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(760, 110));

            HideNumbers();
        }

        static void NumBottom(Button b, int slot)
            => Set((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-515 + slot * 260, 50), new Vector2(250, 130));

        // ---------- Navegación y guardado ----------
        void HideNumbers()
        {
            if (numPlaying) SaveNumbers();
            numPlaying = false;
            numScreen.SetActive(false);
            numOver.SetActive(false);
        }

        bool NumbersBack()
        {
            if (!numScreen.activeSelf && !numOver.activeSelf) return false;
            ShowMenu();
            return true;
        }

        void SaveNumbers()
        {
            if (!numPlaying || numState == null) return;
            PlayerPrefs.SetString(NumKey(numGame, numLevel), JsonUtility.ToJson(numState));
            PlayerPrefs.Save();
        }

        static NumberSave LoadNumbers(string game, Difficulty d)
        {
            string json = PlayerPrefs.GetString(NumKey(game, d), "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var s = JsonUtility.FromJson<NumberSave>(json);
                int n = game == "kakuro" ? KakuroPuzzle.SizeFor(d) : KenKenPuzzle.SizeFor(d);
                bool ok = s != null && s.size == n && Fits(s.solution, n) && Fits(s.values, n) && Fits(s.notes, n)
                          && (game == "kakuro"
                              ? s.white != null && s.white.Length == n * n && Fits(s.across, n) && Fits(s.down, n)
                              : Fits(s.cage, n) && s.target != null && s.op != null);
                return ok ? s : null;
            }
            catch (Exception) { return null; }
        }

        static bool Fits(int[] a, int n) => a != null && a.Length == n * n;

        static NumberSave NewNumbers(string game, Difficulty d)
        {
            var s = new NumberSave();
            if (game == "kakuro")
            {
                var p = KakuroPuzzle.Generate(d);
                s.size = p.Size; s.solution = p.Solution; s.white = p.White; s.across = p.Across; s.down = p.Down;
            }
            else
            {
                var p = KenKenPuzzle.Generate(d);
                s.size = p.Size; s.solution = p.Solution; s.cage = p.Cage; s.target = p.Target; s.op = p.Op;
            }
            s.values = new int[s.size * s.size];
            s.notes = new int[s.size * s.size];
            return s;
        }

        // Continúa la partida guardada del juego y nivel; 'fresh' genera otra.
        IEnumerator OpenNumbers(string game, Difficulty d, bool fresh)
        {
            playing = false;
            HideAll();
            var saved = fresh ? null : LoadNumbers(game, d);
            if (saved == null)
            {
                loadingText.text = "Generando " + (game == "kakuro" ? "Kakuro…" : "KenKen…");
                loadingOverlay.SetActive(true);
                yield return null;
                yield return null;
                yield return Ads.ShowFirstGameAd();
                saved = NewNumbers(game, d);
                HideAll();
            }

            numGame = game;
            numLevel = d;
            numState = saved;
            numSelected = numShownSecond = -1;
            numNoting = false;
            numTitle.text = (Kakuro ? "Kakuro · " : "KenKen · ") + DifficultyInfo.Name(d);
            numRules.text = Kakuro
                ? "Cada tramo suma su pista, con cifras del 1 al 9\nsin repetir dentro del tramo."
                : "Del 1 al " + saved.size + " sin repetir en fila ni columna.\nCada jaula da su resultado con su operación.";
            BuildNumberBoard();
            BuildNumberPad();
            numTimer.text = TimeStore.Format(saved.elapsed);
            numScreen.SetActive(true);
            numPlaying = true;
            SaveNumbers();
            RefreshNumbers();
        }

        Image NumBox(string name, Transform parent, Color color, float x, float y, float w, float h)
        {
            var img = NewImage(name, parent, color);
            img.raycastTarget = false;
            Set(img.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            return img;
        }

        Text NumLabel(Transform parent, int value, float size, TextAnchor anchor)
        {
            var t = NewText(parent, value.ToString(), Mathf.RoundToInt(size * 0.28f), Color.white, anchor, FontStyle.Bold);
            t.rectTransform.offsetMin = new Vector2(size * 0.08f, size * 0.05f);
            t.rectTransform.offsetMax = new Vector2(-size * 0.08f, -size * 0.05f);
            return t;
        }

        void BuildNumberBoard()
        {
            int n = numState.size;
            MkClearChildren(numBoardRect);
            numCells = new Image[n * n];
            numDigits = new Text[n * n];
            numNoteTexts = new Text[n * n];
            float size = NumBoard / n;
            for (int i = 0; i < n * n; i++)
            {
                int idx = i, r = i / n, c = i % n;
                var cell = NewImage("Cell" + i, numBoardRect, NumOpen(i) ? Color.white : C("#3A3F5C"));
                Set(cell.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(6 + c * size + 2.5f, -(6 + r * size + 2.5f)), new Vector2(size - 5, size - 5));
                numCells[i] = cell;

                if (!NumOpen(i))
                {
                    int across = numState.across[i], down = numState.down[i];
                    if (across == 0 && down == 0) continue;
                    var line = NewImage("Diagonal", cell.transform, C("#9BA0BD"));
                    line.raycastTarget = false;
                    Set(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                        new Vector2((size - 5) * 1.4f, 3));
                    line.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
                    if (across > 0) NumLabel(cell.transform, across, size, TextAnchor.UpperRight);
                    if (down > 0) NumLabel(cell.transform, down, size, TextAnchor.LowerLeft);
                    continue;
                }

                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = cell;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { numSelected = idx; RefreshNumbers(); });
                numDigits[i] = NewText(cell.transform, "", Mathf.RoundToInt(size * 0.52f), ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                numNoteTexts[i] = NewText(cell.transform, "", Mathf.RoundToInt(size * 0.18f), ColMuted, TextAnchor.LowerCenter);
                numNoteTexts[i].rectTransform.offsetMin = new Vector2(2, size * 0.04f);
            }

            if (Kakuro) return;
            var labelled = new bool[numState.target.Length];
            var puzzle = new KenKenPuzzle { Target = numState.target, Op = numState.op };
            for (int i = 0; i < n * n; i++)
            {
                int r = i / n, c = i % n, k = numState.cage[i];
                // líneas gruesas entre jaulas
                if (c > 0 && numState.cage[i - 1] != k) NumBox("Line", numBoardRect, C("#1B1F3B"), c * size, r * size, 12, size + 12);
                if (r > 0 && numState.cage[i - n] != k) NumBox("Line", numBoardRect, C("#1B1F3B"), c * size, r * size, size + 12, 12);
                if (labelled[k]) continue;
                labelled[k] = true;
                var t = NewText(numCells[i].transform, puzzle.Label(k), Mathf.RoundToInt(size * 0.2f), ColInk, TextAnchor.UpperLeft, FontStyle.Bold);
                t.rectTransform.offsetMin = new Vector2(size * 0.06f, 0);
                t.rectTransform.offsetMax = new Vector2(0, -size * 0.03f);
            }
        }

        void BuildNumberPad()
        {
            int digits = Kakuro ? 9 : numState.size;
            MkClearChildren(numPad);
            float width = 1040f / digits;
            for (int v = 1; v <= digits; v++)
            {
                int value = v;
                Image fill; Text label;
                var b = GameBtn(numPad, v.ToString(), UiKit.SemiBold, 54, ColAccentDark, () => PressDigit(value), out fill, out label);
                Set((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2((v - 1) * width + 4, 0), new Vector2(width - 8, 130));
            }
        }

        // ---------- Partida ----------
        void UpdateNumbers()
        {
            if (!numPlaying) return;
            numState.elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f);
            int s = Mathf.FloorToInt(numState.elapsed);
            if (s == numShownSecond) return;
            numShownSecond = s;
            numTimer.text = TimeStore.Format(numState.elapsed);
        }

        void PressDigit(int value)
        {
            if (!numPlaying) return;
            if (numSelected < 0) { ShowNotice("Primero toca una casilla"); return; }
            if (numNoting)
            {
                if (numState.values[numSelected] == 0) numState.notes[numSelected] ^= 1 << value;
                RefreshNumbers();
                return;
            }
            numState.values[numSelected] = numState.values[numSelected] == value ? 0 : value;
            numState.notes[numSelected] = 0;
            RefreshNumbers();
            CheckNumbersSolved();
        }

        void EraseNumber()
        {
            if (!numPlaying || numSelected < 0) return;
            numState.values[numSelected] = numState.notes[numSelected] = 0;
            RefreshNumbers();
        }

        void ToggleNumNotes()
        {
            numNoting = !numNoting;
            if (numPlaying) RefreshNumbers();
        }

        // Rellena la casilla elegida (o la primera que esté mal) con su número.
        void UseNumberHint()
        {
            if (!numPlaying) return;
            if (numState.hints <= 0) { ShowNotice("No quedan pistas en este tablero"); return; }
            int cell = numSelected;
            if (cell < 0 || numState.values[cell] == numState.solution[cell])
                for (cell = 0; cell < numState.values.Length; cell++)
                    if (NumOpen(cell) && numState.values[cell] != numState.solution[cell]) break;
            if (cell >= numState.values.Length) return;
            numState.hints--;
            numSelected = cell;
            numState.values[cell] = numState.solution[cell];
            numState.notes[cell] = 0;
            RefreshNumbers();
            CheckNumbersSolved();
        }

        void CheckNumbersSolved()
        {
            for (int i = 0; i < numState.values.Length; i++)
                if (NumOpen(i) && numState.values[i] != numState.solution[i]) return;

            numPlaying = false;
            PlayerPrefs.DeleteKey(NumKey(numGame, numLevel));
            string bestKey = numGame + "_best_" + (int)numLevel;
            float best = PlayerPrefs.GetFloat(bestKey, 0f);
            bool record = best <= 0f || numState.elapsed < best;
            if (record) PlayerPrefs.SetFloat(bestKey, best = numState.elapsed);
            TimeStore.Add(numGame, numLevel, numState.elapsed);
            PlayerPrefs.Save();
            int reward = Gems.RewardFor(numLevel);
            Gems.Add(reward);
            int xp = GainXp(numLevel);
            PlaySound(fanfareClip);
            numOverText.text = "Tiempo: " + TimeStore.Format(numState.elapsed)
                + (record ? "\n¡Nuevo récord!" : "\nMejor: " + TimeStore.Format(best))
                + "\n+" + reward + (reward == 1 ? " gema" : " gemas") + "   ·   +" + xp + " XP";
            numOver.transform.SetAsLastSibling();
            numOver.SetActive(true);
            ShowLevelUpIfPending();
        }

        void RefreshNumbers()
        {
            for (int i = 0; i < numState.values.Length; i++)
            {
                if (!NumOpen(i)) continue;
                int v = numState.values[i];
                numCells[i].color = i == numSelected ? C("#C9D2FF") : Color.white;
                numDigits[i].text = v == 0 ? "" : v.ToString();
                numDigits[i].color = v == numState.solution[i] ? ColInk : C("#DC2626"); // en rojo si no va ahí
                string notes = "";
                for (int d = 1; d <= 9; d++)
                    if ((numState.notes[i] & 1 << d) != 0) notes += d;
                numNoteTexts[i].text = v == 0 ? notes : "";
            }
            numNotesLabel.text = numNoting ? "Notas: SÍ" : "Notas: NO";
            numHintLabel.text = "Pista (" + numState.hints + ")";
        }
    }
}
