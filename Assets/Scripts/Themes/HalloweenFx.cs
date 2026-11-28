using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    /// <summary>Animaciones de castigo de Halloween y sus sonidos sintetizados.</summary>
    public static class HalloweenFx
    {
        const string Fx = "Themes/halloween/Fx/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static AudioClip swish, flutter, clac, rattle, whoosh, shimmer, shuffle, tickTock;
        static AudioClip Swish => swish ? swish : swish = Sweep("swish", 0.45f, 0.45f, 0.04f, 0.12f, 12f, 3.2f, 11);
        static AudioClip Whoosh => whoosh ? whoosh : whoosh = Sweep("whoosh", 0.8f, 0.14f, 0.02f, 0.3f, 6f, 5f, 13);
        static AudioClip Shimmer => shimmer ? shimmer : shimmer = MakeShimmer();
        static AudioClip Shuffle => shuffle ? shuffle : shuffle = MakeShuffle();
        static AudioClip TickTock => tickTock ? tickTock : tickTock = MakeTickTock();
        static AudioClip Flutter => flutter ? flutter : flutter = MakeFlutter();
        static AudioClip Clac => clac ? clac : clac = MakeClac();
        static AudioClip Rattle => rattle ? rattle : rattle = MakeRattle();

        // ------------------------------------------------------------------
        //  La Parca: entra, guadaña atrás, tajo, números partidos, destello rojo, sale. 1,3 s.
        // ------------------------------------------------------------------
        public static IEnumerator Reaper(PunishmentFx fx, Font digits, Color ink)
        {
            var root = Root("Reaper", fx);
            Board(fx, out var bc, out float step, out float half);
            var layer = fx.FxLayer.rect;
            // Con el tablero oculto no se señalan casillas (no ocurre hoy: el bloqueo impide errores).
            var cells = fx.Blind ? new List<int>() : fx.Cells;

            // Números partidos: dos mitades (RectMask2D) por casilla, con el valor previo.
            var halves = new List<(RectTransform top, RectTransform bot, CanvasGroup gt, CanvasGroup gb)>();
            for (int k = 0; k < cells.Count; k++)
            {
                var cut = SudokuGame.NewRect("Cut", root);
                SudokuGame.Set(cut, Mid, Mid, fx.CellPos(cells[k]), new Vector2(step, step));
                var col = PrevColor(fx, cells[k], ink);
                var top = Half(cut, digits, col, fx.PrevValues[k], step, true);
                var bot = Half(cut, digits, col, fx.PrevValues[k], step, false);
                halves.Add((top, bot, top.gameObject.AddComponent<CanvasGroup>(), bot.gameObject.AddComponent<CanvasGroup>()));
            }

            var flash = SudokuGame.NewImage("RedFlash", root, Color.clear);
            flash.raycastTarget = false;
            UiKit.Round(flash, 22f);
            SudokuGame.Set(flash.rectTransform, Mid, Mid, bc, Vector2.one * half * 2f);
            var flashCol = ThemePalette.C("#DC2626");

            // Estela: un tajo largo por el centro de las casillas (o del tablero) y uno corto en cada casilla.
            var dir = new Vector2(-1f, -1f).normalized; // de arriba-derecha a abajo-izquierda
            var centre = bc;
            if (cells.Count > 0) { centre = Vector2.zero; foreach (int i in cells) centre += fx.CellPos(i); centre /= cells.Count; }
            var slashes = new List<(RectTransform rt, float len)>();
            // Recortado al tablero: la diagonal por 'centre' entra y sale por sus bordes.
            AddSlash(root, Clip(centre, -dir, bc, half), Clip(centre, dir, bc, half), 14f, slashes);
            foreach (int i in cells) AddSlash(root, fx.CellPos(i) - dir * step * 0.6f, fx.CellPos(i) + dir * step * 0.6f, 9f, slashes);
            var slashAlpha = new List<(Graphic g, float a)>(); // alfa pleno de cada trazo: el brillo va a 0,45
            foreach (var s in slashes)
                foreach (var g in s.rt.GetComponentsInChildren<Graphic>()) slashAlpha.Add((g, g.name == "Glow" ? 0.45f : 1f));

            // Parca: guadaña detrás, cuerpo delante; la mano sujeta la guadaña.
            float H = step * 5f, W = H * 182f / 256f;
            var reaper = SudokuGame.NewRect("Parca", root);
            var rest = new Vector2(layer.xMax - W * 0.5f + 10f, bc.y - half * 0.5f);
            SudokuGame.Set(reaper, Mid, Mid, rest, new Vector2(W, H));
            var rg = reaper.gameObject.AddComponent<CanvasGroup>();
            var hand = new Vector2(-W * 0.5f + 0.108f * W, H * 0.5f - 0.558f * H);
            var scythe = Img(reaper, "scythe", new Vector2(H * 130f / 256f, H));
            scythe.rectTransform.pivot = new Vector2(0.918f, 0.0417f);
            scythe.rectTransform.anchoredPosition = hand - new Vector2(0f, (0.958f - 0.625f) * H);
            Img(reaper, "reaper", new Vector2(W, H));

            const float T = 1.3f;
            bool swung = false;
            var away = new Vector2(W * 0.9f, 0f);
            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                // entrada 0–0,2 · salida 1,05–1,3
                float inK = Ease(Seg(t, 0f, 0.2f)), outK = Seg(t, 1.05f, 1.3f) * Seg(t, 1.05f, 1.3f);
                reaper.anchoredPosition = rest + away * (1f - inK) + away * outK;
                rg.alpha = inK * (1f - outK);

                // guadaña (grados de Unity = −CSS): atrás −28°, tajo +75°, vuelta a 0
                float ang;
                if (t < 0.48f) ang = -28f * Ease(Seg(t, 0.22f, 0.48f));
                else if (t < 0.62f) ang = Mathf.Lerp(-28f, 75f, Ease(Seg(t, 0.48f, 0.62f)));
                else ang = Mathf.Lerp(75f, 0f, Ease(Seg(t, 0.85f, 1.05f)));
                scythe.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                if (!swung && t >= 0.45f) { swung = true; fx.Play(Swish); }

                float draw = Ease(Seg(t, 0.55f, 0.66f)), fade = 1f - Seg(t, 0.7f, 0.85f);
                foreach (var s in slashes) s.rt.sizeDelta = new Vector2(s.len * draw, s.rt.sizeDelta.y);
                foreach (var (g, a) in slashAlpha) { var c = g.color; c.a = a * fade; g.color = c; }

                float f = t < 0.64f ? Seg(t, 0.6f, 0.64f) : 1f - Seg(t, 0.64f, 0.82f);
                flash.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.4f * f);

                float fly = Seg(t, 0.64f, 0.98f), fly2 = fly * fly;
                foreach (var h in halves)
                {
                    h.top.anchoredPosition = new Vector2(-0.35f, 0.5f) * step * fly2;
                    h.bot.anchoredPosition = new Vector2(0.25f, -1.1f) * step * fly2;
                    h.gt.alpha = h.gb.alpha = 1f - fly;
                }
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        // Media cifra: máscara que deja ver la mitad superior o inferior del número.
        static RectTransform Half(RectTransform cut, Font font, Color color, int value, float step, bool top)
        {
            var mask = SudokuGame.NewRect(top ? "Top" : "Bottom", cut);
            SudokuGame.Set(mask, Mid, new Vector2(0.5f, top ? 0f : 1f), Vector2.zero, new Vector2(step, step * 0.5f));
            mask.gameObject.AddComponent<RectMask2D>();
            var trt = SudokuGame.NewRect("Digit", mask);
            SudokuGame.Set(trt, new Vector2(0.5f, top ? 0f : 1f), Mid, Vector2.zero, new Vector2(step, step));
            var txt = trt.gameObject.AddComponent<Text>();
            txt.font = font; txt.fontSize = 64; txt.color = color; txt.text = value.ToString();
            txt.alignment = TextAnchor.MiddleCenter; txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
            return mask;
        }

        static void AddSlash(RectTransform root, Vector2 a, Vector2 b, float width, List<(RectTransform, float)> list)
        {
            var d = b - a;
            var rt = SudokuGame.NewRect("Slash", root);
            SudokuGame.Set(rt, Mid, new Vector2(0f, 0.5f), a, new Vector2(0f, width * 2.4f));
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var glow = SudokuGame.NewImage("Glow", rt, ThemePalette.C("#A78BFA"));
            var core = SudokuGame.NewImage("Core", rt, Color.white);
            foreach (var (img, h) in new[] { (glow, width * 2.4f), (core, width) })
            {
                img.raycastTarget = false;
                img.rectTransform.anchorMin = new Vector2(0f, 0.5f); img.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(0f, h);
                img.rectTransform.anchoredPosition = Vector2.zero;
            }
            list.Add((rt, d.magnitude));
        }

        // ------------------------------------------------------------------
        //  Murciélagos: la bandada llega y se reparte sobre la tapa mientras dura el tablero oculto.
        //  Sitios al azar en corona alrededor del contador: nunca dependen de las casillas borradas.
        // ------------------------------------------------------------------
        public static IEnumerator Bats(PunishmentFx fx)
        {
            var root = Root("Bats", fx);
            Board(fx, out var bc, out float step, out float half);
            var layer = fx.FxLayer.rect;
            int n = Random.Range(8, 13);
            var bats = new List<(RectTransform rt, Vector2 from, Vector2 to, float delay, float phase)>();
            for (int i = 0; i < n; i++)
            {
                float w = step * Random.Range(1.5f, 2.1f);
                var img = Img(root, "bat", new Vector2(w, w * 139f / 256f));
                float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / n;
                float r = half * Random.Range(0.62f, 0.82f);
                var to = bc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                var from = new Vector2(layer.xMax + w, bc.y + Random.Range(-half, half * 1.4f));
                img.rectTransform.anchoredPosition = from;
                bats.Add((img.rectTransform, from, to, Random.Range(0f, 0.3f), Random.value * 6f));
            }
            fx.Play(Flutter);

            // Llegada (≤ 0,9 s) y espera mientras el tablero siga oculto y en pantalla.
            float t = 0f;
            while (t < 0.9f || (fx.StillBlind() && fx.Board.gameObject.activeInHierarchy))
            {
                foreach (var b in bats)
                {
                    float k = Ease(Seg(t, b.delay, b.delay + 0.6f));
                    var p = Vector2.LerpUnclamped(b.from, b.to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * step * 1.2f;
                    p.y += Mathf.Sin(t * 3f + b.phase) * 6f * k;
                    b.rt.anchoredPosition = p;
                    float flap = k < 1f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 38f + b.phase))
                                        : 0.85f + 0.15f * Mathf.Sin(t * 8f + b.phase);
                    b.rt.localScale = new Vector3(1f, flap, 1f);
                }
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            // Dispersión hacia fuera (se omite si el juego salió de la pantalla de partida).
            if (fx.Board.gameObject.activeInHierarchy)
            {
                fx.Play(Flutter);
                var groups = new List<CanvasGroup>();
                var dirs = new List<Vector2>();
                foreach (var b in bats)
                {
                    groups.Add(b.rt.gameObject.AddComponent<CanvasGroup>());
                    var d = b.rt.anchoredPosition - bc + Random.insideUnitCircle * step;
                    dirs.Add((d.sqrMagnitude < 1f ? Vector2.up : d.normalized) * 1400f);
                }
                var starts = bats.ConvertAll(b => b.rt.anchoredPosition);
                for (float u = 0f; u < 0.45f; u += Time.unscaledDeltaTime)
                {
                    float k = u / 0.45f;
                    for (int i = 0; i < bats.Count; i++)
                    {
                        bats[i].rt.anchoredPosition = starts[i] + dirs[i] * k * k;
                        bats[i].rt.localScale = new Vector3(1f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * 38f + bats[i].phase)), 1f);
                        groups[i].alpha = 1f - Seg(k, 0.4f, 1f);
                    }
                    yield return null;
                }
            }
            Object.Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------
        //  Cadenas: caen en aspa sobre el teclado y un candado se cierra; al acabar el bloqueo se abre y todo cae.
        // ------------------------------------------------------------------
        public static IEnumerator Chains(PunishmentFx fx)
        {
            var root = Root("Chains", fx);
            var layer = fx.FxLayer;
            var kc = (Vector2)layer.InverseTransformPoint(fx.Keypad.TransformPoint(fx.Keypad.rect.center));
            var ks = fx.Keypad.rect.size * (fx.Keypad.lossyScale.x / layer.lossyScale.x);

            float ch = 64f, len = ks.x * 1.06f;
            float ang = Mathf.Atan2(ks.y * 0.8f, ks.x) * Mathf.Rad2Deg;
            var chains = new List<RectTransform>();
            foreach (float a in new[] { ang, -ang })
            {
                var c = SudokuGame.NewRect("Chain", root);
                SudokuGame.Set(c, Mid, Mid, kc, new Vector2(len, ch));
                c.localRotation = Quaternion.Euler(0, 0, a);
                int count = Mathf.Max(1, Mathf.RoundToInt(len / (ch * 256f / 56f)));
                float tw = len / count;
                for (int i = 0; i < count; i++)
                {
                    var tile = Img(c, "chain", new Vector2(tw, ch));
                    tile.preserveAspect = false;
                    tile.rectTransform.anchoredPosition = new Vector2(-len * 0.5f + tw * (i + 0.5f), 0f);
                }
                chains.Add(c);
            }
            var lockImg = Img(root, "padlock-open", new Vector2(150f, 150f * 256f / 205f));
            var lockRest = kc + new Vector2(0f, 20f);
            var cg = root.gameObject.AddComponent<CanvasGroup>();

            // Caída de las cadenas (0–0,38) y del candado (0,22–0,5); se cierra a 0,55.
            const float drop = 520f;
            bool landed = false, closed = false;
            for (float t = 0f; t < 0.75f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < chains.Count; i++)
                    chains[i].anchoredPosition = kc + Vector2.up * Fall(t - i * 0.1f, 0.28f, drop);
                lockImg.rectTransform.anchoredPosition = lockRest + Vector2.up * Fall(t - 0.22f, 0.28f, drop);
                if (!landed && t >= 0.28f) { landed = true; fx.Play(Rattle); }
                if (!closed && t >= 0.55f) { closed = true; lockImg.sprite = Sprite("padlock-closed"); fx.Play(Clac); }
                float punch = closed ? 1f + 0.15f * (1f - Seg(t, 0.55f, 0.67f)) : 1f;
                lockImg.rectTransform.localScale = Vector3.one * punch;
                yield return null;
            }

            // Mientras dure el bloqueo (y la partida siga en pantalla), el candado se balancea un poco.
            float w = 0f;
            while (fx.StillLocked() && fx.Keypad.gameObject.activeInHierarchy)
            {
                w += Time.unscaledDeltaTime;
                lockImg.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w * 3f) * 3f);
                yield return null;
            }

            if (fx.Keypad.gameObject.activeInHierarchy)
            {
                lockImg.sprite = Sprite("padlock-open");
                lockImg.rectTransform.localRotation = Quaternion.identity;
                fx.Play(Clac);
                for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) yield return null;
                fx.Play(Rattle);
                var starts = new List<Vector2> { chains[0].anchoredPosition, chains[1].anchoredPosition, lockImg.rectTransform.anchoredPosition };
                var items = new List<RectTransform> { chains[0], chains[1], lockImg.rectTransform };
                for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.45f;
                    for (int i = 0; i < items.Count; i++)
                        items[i].anchoredPosition = starts[i] + Vector2.down * 600f * k * k;
                    cg.alpha = 1f - Seg(k, 0.3f, 1f);
                    yield return null;
                }
            }
            Object.Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------
        //  Fantasma (notas borradas): cruza el tablero dejando una estela de humo; las notas de cada casilla
        //  (ya borradas del tablero, se pintan encima) se van con él como humo cuando pasa. ~1,3 s.
        // ------------------------------------------------------------------
        public static IEnumerator Ghost(PunishmentFx fx, Color noteColor)
        {
            var root = Root("Ghost", fx);
            Board(fx, out var bc, out float step, out _);
            var layer = fx.FxLayer.rect;
            float H = step * 2.4f, W = H * 220f / 256f;
            var smoke = SudokuGame.NewRect("Smoke", root);
            SudokuGame.Stretch(smoke);

            // Notas de antes, con la misma disposición 3×3 que el tablero.
            float ratio = fx.Board.lossyScale.x / fx.FxLayer.lossyScale.x;
            var noted = new List<(RectTransform rt, CanvasGroup cg, Vector2 at, float left)>();
            for (int i = 0; i < 81 && !fx.Blind && fx.PrevLook != null; i++)
            {
                int mask = fx.PrevLook[i].Notes;
                var cell = fx.Board.Find("Cell" + i) as RectTransform;
                if (mask == 0 || cell == null) continue;
                var g = SudokuGame.NewRect("Notes", root);
                SudokuGame.Set(g, Mid, Mid, fx.CellPos(i), cell.rect.size);
                g.localScale = Vector3.one * ratio;
                float s = cell.rect.width / 3f;
                for (int n = 1; n <= 9; n++)
                {
                    if ((mask & (1 << n)) == 0) continue;
                    var t = Txt(g, n.ToString(), UiKit.Body, 26, noteColor);
                    SudokuGame.Set(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((n - 1) % 3 * s, -((n - 1) / 3) * s), new Vector2(s, s));
                }
                noted.Add((g, g.gameObject.AddComponent<CanvasGroup>(), fx.CellPos(i), -1f));
            }
            var ghost = Img(root, "ghost", new Vector2(W, H));
            var from = new Vector2(layer.xMin - W, bc.y + step);
            var to = new Vector2(layer.xMax + W, bc.y - step);
            var smokeCol = ThemePalette.C("#B8A9CF");
            var puffs = new List<(Image img, float born, Vector2 at)>();
            fx.Play(Whoosh);

            const float cross = 1.0f, fade = 0.4f, puffLife = 0.55f;
            float T = 1.3f, next = 0f;
            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                var p = Vector2.Lerp(from, to, Ease(Seg(t, 0f, cross)));
                p.y += Mathf.Sin(t * 9f) * step * 0.25f;
                ghost.rectTransform.anchoredPosition = p;
                ghost.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9f + 1f) * 8f);
                for (; t < cross && t >= next; next += 0.035f)
                    puffs.Add(Puff(smoke, p + new Vector2(-W * 0.3f, -H * 0.2f) + Random.insideUnitCircle * step * 0.2f, step, t));
                for (int k = 0; k < noted.Count; k++)
                {
                    var nd = noted[k];
                    if (nd.left < 0f && p.x >= nd.at.x)
                    {
                        // El fantasma pasa por la casilla: sus notas se deshacen en humo.
                        nd.left = t;
                        noted[k] = nd;
                        for (int q = 0; q < 3; q++) puffs.Add(Puff(smoke, nd.at + Random.insideUnitCircle * step * 0.3f, step, t));
                        T = Mathf.Max(T, t + puffLife);
                    }
                    if (nd.left < 0f) continue;
                    float a = Seg(t, nd.left, nd.left + fade);
                    nd.rt.anchoredPosition = nd.at + Vector2.up * step * 0.6f * a;
                    nd.rt.localScale = Vector3.one * ratio * (1f + 0.4f * a);
                    nd.cg.alpha = 1f - a;
                }
                foreach (var pf in puffs)
                {
                    float a = Seg(t, pf.born, pf.born + puffLife);
                    pf.img.rectTransform.anchoredPosition = pf.at + Vector2.up * step * 0.5f * a;
                    pf.img.rectTransform.localScale = Vector3.one * (1f + 1.5f * a);
                    pf.img.color = new Color(smokeCol.r, smokeCol.g, smokeCol.b, 0.55f * (1f - a));
                }
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        // Bocanada de humo; el bucle del fantasma la hace subir, crecer y desvanecerse desde 'born'.
        static (Image img, float born, Vector2 at) Puff(RectTransform smoke, Vector2 at, float step, float born)
        {
            float size = step * Random.Range(0.5f, 0.8f);
            var img = SudokuGame.NewImage("Puff", smoke, Color.clear);
            img.raycastTarget = false;
            UiKit.Round(img, size * 0.5f);
            SudokuGame.Set(img.rectTransform, Mid, Mid, at, Vector2.one * size);
            return (img, born, at);
        }

        // ------------------------------------------------------------------
        //  Calavera hechicera (letras): chispas moradas desde la varita convierten tus números en letras.
        //  Las casillas convertidas son las que ya muestran A–I; encima se pone su número, que la chispa borra.
        // ------------------------------------------------------------------
        public static IEnumerator Witch(PunishmentFx fx)
        {
            var root = Root("Witch", fx);
            Board(fx, out var bc, out float step, out float half);
            float ratio = fx.Board.lossyScale.x / fx.FxLayer.lossyScale.x;
            var covers = SudokuGame.NewRect("Covers", root);
            SudokuGame.Stretch(covers);

            // Bajo el tablero, a la izquierda (debajo del aviso): no tapa el tablero ni la cabecera.
            float H = step * 2.6f, W = H * 224f / 256f;
            var witch = Img(root, "witch", new Vector2(W, H));
            var rest = new Vector2(bc.x - half + W * 0.55f, bc.y - half - 130f - H * 0.5f);
            var wg = witch.gameObject.AddComponent<CanvasGroup>();
            var tip = rest + new Vector2(W * 0.38f, -H * 0.16f); // estrella de la varita

            var targets = new List<(Vector2 pos, GameObject cover)>();
            for (int i = 0; i < 81; i++)
            {
                var cell = fx.Board.Find("Cell" + i) as RectTransform;
                var txt = cell != null && cell.childCount > 0 ? cell.GetChild(0).GetComponent<Text>() : null;
                if (txt == null || txt.text.Length != 1 || txt.text[0] < 'A' || txt.text[0] > 'I') continue;
                var cover = SudokuGame.NewImage("Spell", covers, cell.GetComponent<Image>().color);
                cover.raycastTarget = false;
                SudokuGame.Set(cover.rectTransform, Mid, Mid, fx.CellPos(i), cell.rect.size);
                cover.rectTransform.localScale = Vector3.one * ratio;
                var d = Txt(cover.transform, (txt.text[0] - 'A' + 1).ToString(), txt.font, txt.fontSize, txt.color);
                SudokuGame.Stretch(d.rectTransform);
                targets.Add((fx.CellPos(i), cover.gameObject));
            }
            targets.Sort((a, b) => (a.pos - tip).sqrMagnitude.CompareTo((b.pos - tip).sqrMagnitude));

            var violet = ThemePalette.C("#A78BFA");
            int n = targets.Count;
            // Peor caso 0,3 + 0,4 + 0,3 + 0,3 + 0,15 = 1,45 s (tope del spec: 1,5 s).
            float stagger = n > 1 ? Mathf.Min(0.05f, 0.4f / (n - 1)) : 0f;
            const float start = 0.3f, flight = 0.3f, pop = 0.3f;
            float T = start + Mathf.Max(0, n - 1) * stagger + flight + pop + 0.15f;
            var sparks = new Image[n];
            var bursts = new Image[n];
            var wandFlash = Img(root, "spark", Vector2.one * step);
            wandFlash.rectTransform.anchoredPosition = tip;
            wandFlash.color = Color.clear;
            bool cast = false;

            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                float inK = Ease(Seg(t, 0f, 0.25f)), outK = Seg(t, T - 0.25f, T);
                wg.alpha = inK * (1f - outK);
                witch.rectTransform.anchoredPosition = rest + Vector2.up * Mathf.Sin(t * 4f) * 8f;
                witch.rectTransform.localScale = Vector3.one * (0.6f + 0.4f * inK);
                if (!cast && t >= 0.25f) { cast = true; fx.Play(Shimmer); }
                float wf = Seg(t, 0.22f, 0.5f);
                wandFlash.rectTransform.localScale = Vector3.one * (0.3f + 1.5f * wf);
                wandFlash.color = new Color(violet.r, violet.g, violet.b, wf > 0f ? 1f - wf : 0f);

                for (int j = 0; j < n; j++)
                {
                    float at = start + j * stagger;
                    if (t < at) break;
                    float f = Seg(t, at, at + flight);
                    if (sparks[j] == null && bursts[j] == null && f < 1f)
                    {
                        sparks[j] = Img(root, "spark", Vector2.one * step * 0.45f);
                        sparks[j].color = violet;
                    }
                    if (sparks[j] != null)
                    {
                        sparks[j].rectTransform.anchoredPosition = Vector2.Lerp(tip, targets[j].pos, Ease(f)) + Vector2.up * Mathf.Sin(f * Mathf.PI) * step;
                        sparks[j].rectTransform.localRotation = Quaternion.Euler(0, 0, t * 360f);
                    }
                    if (f >= 1f && bursts[j] == null)
                    {
                        // Llega: el número se vuelve letra con un destello.
                        if (sparks[j] != null) { Object.Destroy(sparks[j].gameObject); sparks[j] = null; }
                        Object.Destroy(targets[j].cover);
                        bursts[j] = Img(root, "spark", Vector2.one * step);
                        bursts[j].rectTransform.anchoredPosition = targets[j].pos;
                    }
                    if (bursts[j] != null)
                    {
                        float b = Seg(t, at + flight, at + flight + pop);
                        bursts[j].rectTransform.localScale = Vector3.one * (0.6f + 1.2f * b);
                        bursts[j].color = new Color(violet.r, violet.g, violet.b, 1f - b);
                    }
                }
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        /// <summary>Fin del castigo «letras»: destello morado que devuelve los números (no bloquea).</summary>
        public static IEnumerator Unspell(PunishmentFx fx)
        {
            var root = Root("Unspell", fx);
            Board(fx, out _, out float step, out _);
            var violet = ThemePalette.C("#A78BFA");
            int n = fx.Cells.Count;
            float stagger = n > 1 ? Mathf.Min(0.03f, 0.4f / (n - 1)) : 0f;
            const float pop = 0.35f;
            var bursts = new List<Image>();
            foreach (int i in fx.Cells)
            {
                var b = Img(root, "spark", Vector2.one * step);
                b.rectTransform.anchoredPosition = fx.CellPos(i);
                b.color = Color.clear;
                bursts.Add(b);
            }
            fx.Play(Shimmer);
            float T = Mathf.Max(0, n - 1) * stagger + pop;
            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                for (int j = 0; j < n; j++)
                {
                    float b = Seg(t, j * stagger, j * stagger + pop);
                    bursts[j].rectTransform.localScale = Vector3.one * (0.4f + 1.4f * b);
                    bursts[j].rectTransform.localRotation = Quaternion.Euler(0, 0, 90f * b);
                    bursts[j].color = new Color(violet.r, violet.g, violet.b, b > 0f ? 1f - b : 0f);
                }
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------
        //  Remolino (sudoku nuevo): las casillas reales giran como cartas (escala X 1→0→1) en espiral desde el centro.
        //  Cada casilla muestra lo de antes hasta que su giro pasa de canto; entonces aparece lo nuevo.
        //  Son objetos vivos del tablero: en cualquier salida vuelven a escala 1 y a su contenido nuevo
        //  (si la corrutina se corta, el RefreshBoard de la partida siguiente lo repinta todo).
        // ------------------------------------------------------------------
        public static IEnumerator Whirl(PunishmentFx fx)
        {
            var order = new List<int>();
            for (int i = 0; i < 81; i++) order.Add(i);
            order.Sort((a, b) => SpiralKey(a).CompareTo(SpiralKey(b)));
            const float window = 0.75f, flip = 0.36f;
            var cells = new List<(RectTransform rt, float at, Vector3 pos, float shift, CellLook now)>();
            for (int j = 0; j < order.Count; j++)
            {
                var rt = fx.Board.Find("Cell" + order[j]) as RectTransform;
                if (rt == null) continue;
                // Gira sobre su centro aunque el pivote de la casilla esté en la esquina.
                cells.Add((rt, j * window / (order.Count - 1), rt.localPosition, (0.5f - rt.pivot.x) * rt.rect.width, Look(rt)));
                if (fx.PrevLook != null) Show(rt, fx.PrevLook[order[j]]);
            }
            var swapped = new bool[cells.Count];
            fx.Play(Shuffle);
            for (float t = 0f; t < window + flip && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                for (int k = 0; k < cells.Count; k++)
                {
                    var c = cells[k];
                    float f = Seg(t, c.at, c.at + flip);
                    if (!swapped[k] && f >= 0.5f) { swapped[k] = true; Show(c.rt, c.now); }
                    float sx = Mathf.Abs(Mathf.Cos(f * Mathf.PI));
                    c.rt.localScale = new Vector3(sx, 1f, 1f);
                    c.rt.localPosition = c.pos + Vector3.right * c.shift * (1f - sx);
                }
                yield return null;
            }
            foreach (var c in cells) { Show(c.rt, c.now); c.rt.localScale = Vector3.one; c.rt.localPosition = c.pos; }
        }

        // Color con que se veía la casilla antes del castigo (rojo si era un error); 'fallback' si no se sabe.
        static Color PrevColor(PunishmentFx fx, int cell, Color fallback)
            => fx.PrevLook != null ? fx.PrevLook[cell].Color : fallback;

        // Casilla viva: hijo 0 = número; hijos 1-9 = notas (se crean al primer uso).
        static CellLook Look(RectTransform cell)
        {
            var v = cell.GetChild(0).GetComponent<Text>();
            int notes = 0;
            for (int n = 1; n <= 9 && cell.childCount > 9; n++) if (cell.GetChild(n).gameObject.activeSelf) notes |= 1 << n;
            return new CellLook { Text = v.text, Color = v.color, Font = v.font, Bg = cell.GetComponent<Image>().color, Notes = notes };
        }

        static void Show(RectTransform cell, CellLook l)
        {
            var v = cell.GetChild(0).GetComponent<Text>();
            v.text = l.Text; v.color = l.Color; v.font = l.Font;
            cell.GetComponent<Image>().color = l.Bg;
            for (int n = 1; n <= 9 && cell.childCount > 9; n++) cell.GetChild(n).gameObject.SetActive((l.Notes & (1 << n)) != 0);
        }

        // Anillo (distancia al centro) y, dentro del anillo, ángulo: recorrido en espiral.
        static float SpiralKey(int i)
        {
            int r = i / 9 - 4, c = i % 9 - 4;
            float ang = Mathf.Atan2(-r, c);
            if (ang < 0f) ang += Mathf.PI * 2f;
            return Mathf.Max(Mathf.Abs(r), Mathf.Abs(c)) * 10f + ang;
        }

        // ------------------------------------------------------------------
        //  Tormenta (tablero reiniciado): cada número perdido estalla; hasta MaxBolts rayos con chispas,
        //  repartidos entre ellos; trueno. Escalonado para caber en ~1,25 s aunque se pierdan muchos números.
        // ------------------------------------------------------------------
        public const int MaxBolts = 12;

        public static IEnumerator Storm(PunishmentFx fx, Font digits, Color ink)
        {
            var root = Root("Storm", fx);
            Board(fx, out _, out float step, out _);
            fx.Play(LightningFx.Thunder);
            var flash = SudokuGame.NewImage("Flash", root, Color.clear);
            SudokuGame.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            var basePos = fx.Board.anchoredPosition;

            var hits = new List<(Vector2 pos, int value, Color col)>();
            if (!fx.Blind) for (int k = 0; k < fx.Cells.Count; k++) hits.Add((fx.CellPos(fx.Cells[k]), fx.PrevValues[k], PrevColor(fx, fx.Cells[k], ink)));
            while (hits.Count < 3) hits.Add((fx.CellPos(Random.Range(0, 81)), 0, ink));
            for (int k = hits.Count - 1; k > 0; k--) { int j = Random.Range(0, k + 1); var tmp = hits[k]; hits[k] = hits[j]; hits[j] = tmp; }

            int n = hits.Count;
            int every = Mathf.CeilToInt(n / (float)MaxBolts); // ya barajados: uno de cada 'every' lleva rayo y chispas
            float stagger = Mathf.Min(0.07f, 0.6f / n);
            const float life = 0.25f, burst = 0.4f;
            float T = (n - 1) * stagger + life + burst;
            var bolts = new GameObject[n];
            var nums = new Text[n];
            var sparks = new List<(Image img, int hit, Vector2 dir)>();
            int started = 0;

            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                for (; started < n && t >= started * stagger; started++)
                {
                    var h = hits[started];
                    bool bolt = started % every == 0;
                    if (bolt) bolts[started] = LightningFx.MakeBolt(root, h.pos);
                    if (h.value > 0)
                    {
                        nums[started] = Txt(root, h.value.ToString(), digits, 64, h.col);
                        SudokuGame.Set(nums[started].rectTransform, Mid, Mid, h.pos, Vector2.one * step);
                    }
                    for (int s = 0; bolt && s < 5; s++)
                    {
                        float a = (s + Random.value * 0.6f) * Mathf.PI * 2f / 5f;
                        var sp = Img(root, "spark", Vector2.one * step * 0.4f);
                        sp.rectTransform.anchoredPosition = h.pos;
                        sparks.Add((sp, started, new Vector2(Mathf.Cos(a), Mathf.Sin(a))));
                    }
                }
                for (int j = 0; j < started; j++)
                {
                    float age = t - j * stagger;
                    if (bolts[j] != null)
                    {
                        if (age >= life) { Object.Destroy(bolts[j]); bolts[j] = null; }
                        else bolts[j].SetActive(Random.value > 0.3f);
                    }
                    if (nums[j] != null)
                    {
                        float a = Seg(age, 0.05f, 0.35f);
                        nums[j].rectTransform.localScale = Vector3.one * (1f + 0.8f * a);
                        nums[j].color = new Color(ink.r, ink.g, ink.b, 1f - a);
                    }
                }
                foreach (var sp in sparks)
                {
                    float a = Seg(t - sp.hit * stagger, 0f, burst);
                    sp.img.rectTransform.anchoredPosition = hits[sp.hit].pos + sp.dir * step * 0.9f * Ease(a);
                    sp.img.rectTransform.localRotation = Quaternion.Euler(0, 0, 200f * a);
                    sp.img.color = new Color(1f, 1f, 1f, 1f - a);
                }
                float fk = 1f - Seg(t, 0f, 0.7f);
                flash.color = new Color(1f, 1f, 1f, 0.6f * fk * fk);
                fx.Board.anchoredPosition = basePos + Random.insideUnitCircle * 16f * (1f - t / T);
                yield return null;
            }
            fx.Board.anchoredPosition = basePos;
            Object.Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------
        //  Reloj de arena (tiempo extra y compensaciones): gira junto al cronómetro, «+N s» vuela hasta él,
        //  que tiembla en rojo. El cronómetro recupera su color y posición exactos en cualquier salida.
        // ------------------------------------------------------------------
        public static IEnumerator Hourglass(PunishmentFx fx)
        {
            var root = Root("Hourglass", fx);
            var timer = fx.Timer;
            var text = timer.GetComponent<Text>();
            Color col = text.color;
            Vector2 pos = timer.anchoredPosition;
            float ratio = timer.lossyScale.x / fx.FxLayer.lossyScale.x;
            var tc = (Vector2)fx.FxLayer.InverseTransformPoint(timer.TransformPoint(timer.rect.center));
            // Los dígitos van alineados a la derecha del rectángulo del cronómetro.
            float tw = Mathf.Min(text.preferredWidth, timer.rect.width) * ratio;
            float right = tc.x + timer.rect.width * ratio * 0.5f;
            var digitsAt = new Vector2(right - tw * 0.5f, tc.y);

            const float H = 120f, W = H * 154f / 256f;
            var hg = Img(root, "hourglass", new Vector2(W, H));
            var hgAt = new Vector2(right - tw - W * 0.5f - 30f, tc.y);
            hg.rectTransform.anchoredPosition = hgAt;
            var hgg = hg.gameObject.AddComponent<CanvasGroup>();
            var red = ThemePalette.C("#DC2626");
            var plus = Txt(root, "+" + Mathf.RoundToInt(fx.AddedSeconds) + " s", UiKit.Display, 52, red);
            var from = hgAt + new Vector2(0f, -H * 0.7f);
            SudokuGame.Set(plus.rectTransform, Mid, Mid, from, new Vector2(220f, 80f));
            var pg = plus.gameObject.AddComponent<CanvasGroup>();
            pg.alpha = 0f;
            fx.Play(TickTock);

            const float T = 1.4f;
            for (float t = 0f; t < T && !Gone(fx); t += Time.unscaledDeltaTime)
            {
                float inK = Ease(Seg(t, 0f, 0.2f));
                hgg.alpha = inK * (1f - Seg(t, 1.15f, 1.4f));
                hg.rectTransform.localScale = Vector3.one * (0.5f + 0.5f * inK);
                hg.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f * Ease(Seg(t, 0.2f, 0.6f)));

                float fly = Ease(Seg(t, 0.45f, 0.9f));
                plus.rectTransform.anchoredPosition = Vector2.Lerp(from, digitsAt, fly) + Vector2.up * Mathf.Sin(fly * Mathf.PI) * 60f;
                plus.rectTransform.localScale = Vector3.one * (1.15f - 0.4f * fly);
                pg.alpha = Seg(t, 0.4f, 0.5f) * (1f - Seg(t, 0.85f, 0.95f));

                if (t >= 0.9f)
                {
                    text.color = Color.Lerp(red, col, Seg(t, 1.05f, 1.25f));
                    timer.anchoredPosition = pos + Random.insideUnitCircle * 10f * (1f - Seg(t, 0.9f, 1.2f));
                }
                yield return null;
            }
            text.color = col;
            timer.anchoredPosition = pos;
            Object.Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------
        //  Utilidades
        // ------------------------------------------------------------------
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        // La partida dejó de estar en pantalla (p. ej. «‹ Menú»): la animación termina ya.
        static bool Gone(PunishmentFx fx) => !fx.Board.gameObject.activeInHierarchy;

        static Text Txt(Transform parent, string s, Font font, int size, Color color)
        {
            var rt = SudokuGame.NewRect("Text", parent);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font; txt.fontSize = size; txt.color = color; txt.text = s;
            txt.alignment = TextAnchor.MiddleCenter; txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        static RectTransform Root(string name, PunishmentFx fx)
        {
            var rt = SudokuGame.NewRect(name, fx.FxLayer);
            SudokuGame.Stretch(rt);
            return rt;
        }

        // Centro del tablero, paso entre casillas y medio lado, en coordenadas de la capa.
        static void Board(PunishmentFx fx, out Vector2 centre, out float step, out float half)
        {
            Vector2 a = fx.CellPos(0), b = fx.CellPos(80);
            centre = (a + b) * 0.5f;
            step = (b.x - a.x) / 8f;
            half = step * 4.5f + 8f;
        }

        static Sprite Sprite(string id)
        {
            if (!sprites.TryGetValue(id, out var s) || !s) sprites[id] = s = Resources.Load<Sprite>(Fx + id);
            return s;
        }

        static Image Img(Transform parent, string id, Vector2 size)
        {
            var img = SudokuGame.NewImage(id, parent, Color.white);
            img.sprite = Sprite(id);
            img.preserveAspect = true;
            img.raycastTarget = false;
            SudokuGame.Set(img.rectTransform, Mid, Mid, Vector2.zero, size);
            return img;
        }

        // Punto donde el rayo desde 'p' en dirección 'd' sale del cuadrado de centro 'c' y medio lado 'h'.
        static Vector2 Clip(Vector2 p, Vector2 d, Vector2 c, float h)
        {
            float sx = d.x != 0f ? ((d.x > 0f ? c.x + h : c.x - h) - p.x) / d.x : float.MaxValue;
            float sy = d.y != 0f ? ((d.y > 0f ? c.y + h : c.y - h) - p.y) / d.y : float.MaxValue;
            return p + d * Mathf.Max(0f, Mathf.Min(sx, sy));
        }

        static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Ease(float k) => k * k * (3f - 2f * k);

        // Altura sobre el reposo: cae con aceleración durante 'dur' y rebota un poco al tocar.
        static float Fall(float t, float dur, float height)
        {
            if (t <= 0f) return height;
            if (t < dur) { float k = t / dur; return height * (1f - k * k); }
            float u = t - dur;
            return Mathf.Abs(Mathf.Sin(u * 18f)) * 22f * Mathf.Exp(-u * 12f);
        }

        // ------------------------------------------------------------------
        //  Sonidos (ruido filtrado y senos amortiguados), generados una vez
        // ------------------------------------------------------------------
        const int Rate = 44100;

        static AudioClip Make(string name, float seconds, System.Func<float, float> sample)
        {
            int n = (int)(Rate * seconds);
            var data = new float[n];
            for (int s = 0; s < n; s++) data[s] = Mathf.Clamp(sample(s / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Barrido de ruido (swish, whoosh): paso de banda que baja de k0 a k1, crece en 'attack' y se apaga.
        static AudioClip Sweep(string name, float dur, float k0, float k1, float attack, float decay, float gain, int seed)
        {
            var rng = new System.Random(seed);
            float lp1 = 0f, lp2 = 0f;
            return Make(name, dur, t =>
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = Mathf.Lerp(k0, k1, t / dur);
                lp1 += (w - lp1) * k;
                lp2 += (lp1 - lp2) * k;
                float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-Mathf.Max(0f, t - attack) * decay);
                return (lp1 - lp2) * env * gain;
            });
        }

        // Aleteo: ráfagas de ruido grave moduladas a ~16 Hz que se alejan.
        static AudioClip MakeFlutter()
        {
            var rng = new System.Random(23);
            float lp = 0f;
            return Make("flutter", 0.8f, t =>
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.12f;
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 16f)), 6f);
                return lp * beat * Mathf.Exp(-t * 2.5f) * Mathf.Min(1f, t * 80f) * 2.4f;
            });
        }

        // Clac: chasquido corto + dos parciales metálicos.
        static AudioClip MakeClac()
        {
            var rng = new System.Random(5);
            return Make("clac", 0.2f, t =>
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                float click = w * Mathf.Exp(-t * 300f) * 0.8f;
                float metal = (Mathf.Sin(2f * Mathf.PI * 2350f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 3620f * t)) * Mathf.Exp(-t * 45f) * 0.35f;
                return click + metal;
            });
        }

        // Cadena: una docena de tintineos metálicos al azar que se apagan.
        static AudioClip MakeRattle()
        {
            var rng = new System.Random(31);
            var hits = new List<(float at, float f, float amp)>();
            for (int i = 0; i < 12; i++)
                hits.Add(((float)rng.NextDouble() * 0.55f, 2400f + (float)rng.NextDouble() * 2600f, 0.28f * (1f - i / 14f)));
            return Make("rattle", 0.7f, t =>
            {
                float v = 0f;
                foreach (var h in hits)
                {
                    float u = t - h.at;
                    if (u < 0f || u > 0.08f) continue;
                    v += Mathf.Sin(2f * Mathf.PI * h.f * u) * Mathf.Exp(-u * 70f) * h.amp;
                }
                return v;
            });
        }

        // Brillo mágico: arpegio agudo de senos que se apagan, con trémolo.
        static AudioClip MakeShimmer()
        {
            float[] notes = { 1568f, 1976f, 2349f, 2794f, 3136f, 3951f };
            return Make("shimmer", 1.0f, t =>
            {
                float v = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float u = t - i * 0.07f;
                    if (u < 0f) continue;
                    v += Mathf.Sin(2f * Mathf.PI * notes[i] * u) * Mathf.Exp(-u * 6f) * 0.16f;
                }
                return v * (0.8f + 0.2f * Mathf.Sin(t * 2f * Mathf.PI * 11f));
            });
        }

        // Barajar: ~22 golpecitos de ruido agudo seguidos, como cartas que pasan.
        static AudioClip MakeShuffle()
        {
            var rng = new System.Random(41);
            var at = new float[22];
            for (int i = 0; i < at.Length; i++) at[i] = i * 0.036f + (float)rng.NextDouble() * 0.012f;
            float lp = 0f;
            return Make("shuffle", 0.95f, t =>
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.3f;
                float env = 0f;
                foreach (float a in at) { float u = t - a; if (u >= 0f && u < 0.03f) env += Mathf.Exp(-u * 180f); }
                return (w - lp) * env * 0.7f;
            });
        }

        // Tic-tac: cuatro chasquidos alternando agudo y grave.
        static AudioClip MakeTickTock()
        {
            var rng = new System.Random(3);
            return Make("ticktock", 1.0f, t =>
            {
                int i = Mathf.Min(3, (int)(t / 0.25f));
                float u = t - i * 0.25f;
                float f = i % 2 == 0 ? 3200f : 2000f;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                return Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u * 90f) * 0.45f + w * Mathf.Exp(-u * 600f) * 0.4f;
            });
        }
    }
}
