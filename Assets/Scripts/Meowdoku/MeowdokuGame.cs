using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    [Serializable]
    class MeowSave
    {
        public int size;
        public int[] region, solution;
        public int[] state; // 0 vacía, 1 ×, 2 gato, 3 × de un gato mal puesto
        public float elapsed;
        public int lives = SudokuGame.MeowLives;
        public int hints = SudokuGame.MeowHints;
    }

    /// <summary>Partida de Meowdoku. Tocar pone o quita una ×; dos toques seguidos ponen un gato.</summary>
    public partial class SudokuGame
    {
        internal const int MeowLives = 3, MeowHints = 3;
        const float MeowBoard = 1000f, MeowDoubleTap = 0.4f;
        // Separación entre casillas: con menos de 4 desaparecen líneas al reducirse la pantalla.
        const float MeowGap = 6f;
        const string MeowAutoKey = "meow_auto";

        static readonly string[] MeowColors =
            { "#F6A6A6", "#FBCB82", "#F7EA85", "#ABDF9C", "#8FDBD1", "#9EC5F4", "#BCAEF3", "#EBA9DD", "#D3B894", "#C3C8D4" };

        GameObject meowScreen, meowOver;
        Image meowOverCat;
        Text meowTitle, meowTimer, meowHintLabel, meowAutoLabel, meowOverTitle, meowOverText, meowOverAction;
        readonly Image[] meowHearts = new Image[MeowLives];
        RectTransform meowBoardRect;
        Image[] meowCats;
        Image[] meowCrosses;
        int[] meowShown; // lo que ya se ve en cada casilla: solo lo nuevo se anima

        Difficulty meowLevel;
        MeowdokuPuzzle meow;
        MeowSave meowState;
        bool meowPlaying;
        int meowShownSecond = -1, meowLastCell = -1;
        float meowLastTap;

        static string MeowKey(Difficulty d) => "meow_save_" + (int)d;
        static string MeowBestKey(Difficulty d) => "meow_best_" + (int)d;
        static bool MeowAuto => PlayerPrefs.GetInt(MeowAutoKey, 1) == 1;
        static Sprite MeowSprite(string name) => Resources.Load<Sprite>("Meowdoku/" + name);

        // ---------- Construcción ----------
        void BuildMeowdoku()
        {
            meowPlaying = false;
            meow = null;

            var screen = NewScreen("Meowdoku");
            meowScreen = screen.gameObject;

            Image bf; Text bl;
            var back = GameBtn(screen, "‹ Menú", UiKit.SemiBold, 38, ColAccentDark, ShowMenu, out bf, out bl);
            Set((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(230, 90));
            meowTitle = NewText(screen, "", 44, ColInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            Set(meowTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(520, 90));
            meowTimer = NewText(screen, "", 56, ColInk, TextAnchor.MiddleRight, FontStyle.Normal, UiKit.Display);
            Set(meowTimer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(260, 90));

            // Vidas
            for (int i = 0; i < MeowLives; i++)
            {
                var heart = NewImage("Heart", screen, Color.white);
                heart.sprite = MeowSprite("corazon");
                heart.preserveAspect = true;
                heart.raycastTarget = false;
                Set(heart.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i - 1) * 90, -140), new Vector2(76, 76));
                meowHearts[i] = heart;
            }

            var board = NewImage("Board", screen, C("#1B1F3B"));
            UiKit.Round(board, 12f);
            meowBoardRect = board.rectTransform;
            Set(meowBoardRect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(MeowBoard + 12, MeowBoard + 12));

            var rules = NewText(screen, "Un gato en cada fila, columna y color.\nLos gatos no se tocan, ni en diagonal.\n"
                + "Un toque: ×   ·   Dos toques: gato", 36, ColMuted);
            Set(rules.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1285), new Vector2(1040, 150));

            var auto = GameBtn(screen, "", UiKit.SemiBold, 36, ColAccentDark, ToggleMeowAuto, out bf, out meowAutoLabel);
            Set((RectTransform)auto.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-510, 50), new Vector2(330, 130));
            var hint = GameBtn(screen, "", UiKit.SemiBold, 36, ColAccentDark, UseMeowHint, out bf, out meowHintLabel);
            Set((RectTransform)hint.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-165, 50), new Vector2(330, 130));
            var fresh = GameBtn(screen, "Nuevo", UiKit.SemiBold, 36, ColAccentDark, () => StartCoroutine(OpenMeow(meowLevel, true)), out bf, out bl);
            Set((RectTransform)fresh.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(180, 50), new Vector2(330, 130));

            // Fin de partida (ganada o sin vidas)
            var overlay = NewImage("MeowOver", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.45f));
            Stretch(overlay.rectTransform);
            meowOver = overlay.gameObject;
            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 980));
            meowOverCat = NewImage("Cat", card.transform, Color.white);
            meowOverCat.preserveAspect = true;
            meowOverCat.raycastTarget = false;
            Set(meowOverCat.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(260, 220));
            meowOverTitle = NewText(card.transform, "", 72, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(meowOverTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(820, 110));
            meowOverText = NewText(card.transform, "", 44, ColInk);
            Set(meowOverText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(820, 280));
            var again = NewButton(card.transform, "", ColAccent, Color.white, 46, MeowOverAction);
            Set((RectTransform)again.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(760, 120));
            meowOverAction = again.GetComponentInChildren<Text>();
            Image mf; Text ml;
            var menu = GameBtn(card.transform, "Menú principal", UiKit.SemiBold, 44, ColAccentDark, ShowMenu, out mf, out ml);
            Set((RectTransform)menu.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(760, 110));

            HideMeowdoku();
        }

        // ---------- Navegación y guardado ----------
        void HideMeowdoku()
        {
            if (meowPlaying) SaveMeow();
            meowPlaying = false;
            meowScreen.SetActive(false);
            meowOver.SetActive(false);
        }

        bool MeowdokuBack()
        {
            if (!meowScreen.activeSelf && !meowOver.activeSelf) return false;
            ShowMenu();
            return true;
        }

        void SaveMeow()
        {
            if (!meowPlaying || meowState == null) return;
            PlayerPrefs.SetString(MeowKey(meowLevel), JsonUtility.ToJson(meowState));
            PlayerPrefs.Save();
        }

        static MeowSave LoadMeow(Difficulty d)
        {
            string json = PlayerPrefs.GetString(MeowKey(d), "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var s = JsonUtility.FromJson<MeowSave>(json);
                int n = MeowdokuPuzzle.SizeFor(d);
                bool ok = s != null && s.size == n && s.region != null && s.region.Length == n * n
                          && s.solution != null && s.solution.Length == n && s.state != null && s.state.Length == n * n;
                return ok ? s : null;
            }
            catch (Exception) { return null; }
        }

        // Continúa la partida guardada del nivel; 'fresh' descarta la guardada y genera otra.
        IEnumerator OpenMeow(Difficulty d, bool fresh)
        {
            playing = false;
            HideAll();
            var saved = fresh ? null : LoadMeow(d);
            if (saved == null)
            {
                loadingText.text = "Buscando gatos…";
                loadingOverlay.SetActive(true);
                yield return null;
                yield return null;
                yield return Ads.ShowFirstGameAd();
                var p = MeowdokuPuzzle.Generate(d);
                saved = new MeowSave
                {
                    size = p.Size, region = p.Region, solution = p.Solution, state = new int[p.Size * p.Size]
                };
                HideAll();
            }

            meowLevel = d;
            meowState = saved;
            meow = new MeowdokuPuzzle { Size = saved.size, Region = saved.region, Solution = saved.solution };
            meowShownSecond = meowLastCell = -1;
            meowTitle.text = "Meowdoku · " + DifficultyInfo.Name(d);
            BuildMeowBoard();
            meowTimer.text = TimeStore.Format(saved.elapsed);
            meowScreen.SetActive(true);
            meowPlaying = true;
            SaveMeow();
            RefreshMeow();
        }

        void BuildMeowBoard()
        {
            int n = meow.Size;
            MkClearChildren(meowBoardRect);
            meowCats = new Image[n * n];
            meowCrosses = new Image[n * n];
            meowShown = (int[])meowState.state.Clone();
            float size = MeowBoard / n;
            // Fondo de cada casilla en su color oscurecido: dentro de una zona las juntas no se ven negras
            // y la línea oscura queda solo entre zonas.
            for (int i = 0; i < n * n; i++)
            {
                var ground = NewImage("Ground", meowBoardRect, Color.Lerp(C(MeowColors[meow.Region[i]]), C("#1B1F3B"), 0.16f));
                ground.raycastTarget = false;
                Set(ground.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(6 + i % n * size, -(6 + i / n * size)), new Vector2(size, size));
            }
            for (int i = 0; i < n * n; i++)
            {
                int idx = i, r = i / n, c = i % n;
                // todas las casillas miden igual; las zonas se separan con líneas dibujadas encima
                var cell = NewImage("Cell" + i, meowBoardRect, C(MeowColors[meow.Region[i]]));
                cell.sprite = UiKit.TileSprite;
                Set(cell.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(6 + c * size + MeowGap / 2, -(6 + r * size + MeowGap / 2)), new Vector2(size - MeowGap, size - MeowGap));
                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = cell;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => TapMeow(idx));

                meowCrosses[i] = CrossImage(cell.transform, size * 0.5f);
                var cat = NewImage("Cat", cell.transform, Color.white);
                cat.sprite = MeowSprite("gato");
                cat.preserveAspect = true;
                cat.raycastTarget = false;
                Set(cat.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.84f, size * 0.84f));
                meowCats[i] = cat;
            }

            // Línea gruesa entre colores distintos (las zonas se ven aunque cueste distinguir el color).
            // Va centrada en la unión y sobresale media línea por cada punta para cerrar las esquinas.
            for (int i = 0; i < n * n; i++)
            {
                int r = i / n, c = i % n;
                if (c > 0 && meow.Region[i - 1] != meow.Region[i])
                    MeowLine(c * size, r * size, 0, size);
                if (r > 0 && meow.Region[i - n] != meow.Region[i])
                    MeowLine(c * size, r * size, size, 0);
            }
        }

        // Tramo horizontal o vertical que empieza en (x, y), medido desde la esquina del tablero.
        void MeowLine(float x, float y, float width, float height)
        {
            const float Thick = 12f;
            var line = NewImage("Line", meowBoardRect, C("#1B1F3B"));
            line.raycastTarget = false;
            Set(line.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(6 + x - Thick / 2, -(6 + y - Thick / 2)), new Vector2(width + Thick, height + Thick));
        }

        // ---------- Partida ----------
        void UpdateMeowdoku()
        {
            if (!meowPlaying) return;
            meowState.elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f);
            int s = Mathf.FloorToInt(meowState.elapsed);
            if (s == meowShownSecond) return;
            meowShownSecond = s;
            meowTimer.text = TimeStore.Format(meowState.elapsed);
        }

        void TapMeow(int cell)
        {
            if (!meowPlaying || meowState.state[cell] >= 2) return; // el gato y el error se quedan
            bool second = cell == meowLastCell && Time.unscaledTime - meowLastTap <= MeowDoubleTap;
            meowLastCell = second ? -1 : cell;
            meowLastTap = Time.unscaledTime;

            if (second) TryCat(cell);
            else
            {
                meowState.state[cell] = meowState.state[cell] == 1 ? 0 : 1;
                RefreshMeow();
            }
        }

        // Un gato mal puesto cuesta una vida y deja una × en la casilla.
        void TryCat(int cell)
        {
            if (meow.IsCat(cell))
            {
                PlaceCat(cell);
                return;
            }
            meowState.state[cell] = 3;
            meowState.lives--;
            RefreshMeow();
            if (meowState.lives > 0)
            {
                ShowNotice("Ahí no va un gato · te quedan " + meowState.lives);
                return;
            }
            meowPlaying = false;
            SaveMeowAfterLoss();
            ShowMeowOver(false, "Sin vidas", "Los gatos se han escapado.\nPuedes intentar el mismo tablero otra vez.", "Reintentar");
        }

        // Guarda el tablero limpio: «Reintentar» (o volver a entrar) empieza de cero.
        void SaveMeowAfterLoss()
        {
            Array.Clear(meowState.state, 0, meowState.state.Length);
            meowState.lives = MeowLives;
            meowState.hints = MeowHints;
            meowState.elapsed = 0;
            PlayerPrefs.SetString(MeowKey(meowLevel), JsonUtility.ToJson(meowState));
            PlayerPrefs.Save();
        }

        void PlaceCat(int cell)
        {
            meowState.state[cell] = 2;
            if (MeowAuto) MarkAround(cell);
            RefreshMeow();

            int cats = 0;
            foreach (int s in meowState.state) if (s == 2) cats++;
            if (cats < meow.Size) { PlaySound(chimeClip); return; }

            meowPlaying = false;
            PlayerPrefs.DeleteKey(MeowKey(meowLevel));
            float best = PlayerPrefs.GetFloat(MeowBestKey(meowLevel), 0f);
            bool record = best <= 0f || meowState.elapsed < best;
            if (record) PlayerPrefs.SetFloat(MeowBestKey(meowLevel), best = meowState.elapsed);
            TimeStore.Add("meowdoku", meowLevel, meowState.elapsed);
            PlayerPrefs.Save();
            int reward = Gems.RewardFor(meowLevel);
            Gems.Add(reward);
            int xp = GainXp(meowLevel);
            PlaySound(fanfareClip);
            ShowMeowOver(true, "¡Miau! Completado", "Tiempo: " + TimeStore.Format(meowState.elapsed)
                + (record ? "\n¡Nuevo récord!" : "\nMejor: " + TimeStore.Format(best))
                + "\n+" + reward + (reward == 1 ? " gema" : " gemas") + "   ·   +" + xp + " XP", "Otro tablero");
            ShowLevelUpIfPending();
        }

        void MarkAround(int cat)
        {
            for (int i = 0; i < meowState.state.Length; i++)
                if (i != cat && meowState.state[i] == 0 && meow.Clash(cat, i)) meowState.state[i] = 1;
        }

        void ShowMeowOver(bool won, string title, string text, string action)
        {
            meowOverCat.sprite = MeowSprite(won ? "gato_feliz" : "gato_triste");
            meowOverTitle.text = title;
            meowOverText.text = text;
            meowOverAction.text = action;
            meowOver.transform.SetAsLastSibling();
            meowOver.SetActive(true);
            Pop(meowOverCat.rectTransform);
        }

        void MeowOverAction()
        {
            // tras perder hay partida guardada (el mismo tablero); tras ganar no, y se genera otro
            StartCoroutine(OpenMeow(meowLevel, false));
        }

        void RefreshMeow()
        {
            for (int i = 0; i < meowState.state.Length; i++)
            {
                int now = meowState.state[i];
                meowCrosses[i].gameObject.SetActive(now == 1 || now == 3);
                meowCrosses[i].sprite = MeowSprite(now == 3 ? "equis_error" : "equis");
                meowCats[i].gameObject.SetActive(now == 2);
                if (now == meowShown[i]) continue;
                meowShown[i] = now;
                if (now != 0) Pop((now == 2 ? meowCats[i] : meowCrosses[i]).rectTransform);
            }
            for (int i = 0; i < MeowLives; i++)
                meowHearts[i].color = i < meowState.lives ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.25f);
            meowAutoLabel.text = MeowAuto ? "Auto ×: SÍ" : "Auto ×: NO";
            meowHintLabel.text = "Pista (" + meowState.hints + ")";
        }

        // La × dibujada, compartida con Murdoku.
        Image CrossImage(Transform parent, float size)
        {
            var cross = NewImage("Cross", parent, Color.white);
            cross.sprite = MeowSprite("equis");
            cross.preserveAspect = true;
            cross.raycastTarget = false;
            Set(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return cross;
        }

        // Aparición con rebote de lo que se acaba de poner.
        void Pop(RectTransform target)
        {
            if (target.gameObject.activeInHierarchy) StartCoroutine(PopRoutine(target));
        }

        static IEnumerator PopRoutine(RectTransform target)
        {
            const float Length = 0.22f;
            for (float t = 0; t < Length; t += Time.unscaledDeltaTime)
            {
                if (target == null) yield break; // se reconstruyó el tablero
                float k = t / Length - 1f;
                float scale = 0.3f + 0.7f * (1f + 2.7f * k * k * k + 1.7f * k * k); // se pasa un poco y vuelve
                target.localScale = new Vector3(scale, scale, 1);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        void ToggleMeowAuto()
        {
            PlayerPrefs.SetInt(MeowAutoKey, MeowAuto ? 0 : 1);
            if (!meowPlaying) return;
            if (MeowAuto)
                for (int i = 0; i < meowState.state.Length; i++)
                    if (meowState.state[i] == 2) MarkAround(i);
            RefreshMeow();
        }

        void UseMeowHint()
        {
            if (!meowPlaying) return;
            if (meowState.hints <= 0) { ShowNotice("No quedan pistas en este tablero"); return; }
            var pending = new List<int>();
            for (int r = 0; r < meow.Size; r++)
            {
                int cell = r * meow.Size + meow.Solution[r];
                if (meowState.state[cell] != 2) pending.Add(cell);
            }
            if (pending.Count == 0) return;
            meowState.hints--;
            PlaceCat(pending[UnityEngine.Random.Range(0, pending.Count)]);
        }
    }
}
