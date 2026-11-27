using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    /// <summary>Animaciones de castigo de Halloween (Parca, murciélagos, cadenas) y sus sonidos sintetizados.</summary>
    public static class HalloweenFx
    {
        const string Fx = "Themes/halloween/Fx/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static AudioClip swish, flutter, clac, rattle;
        static AudioClip Swish => swish ? swish : swish = MakeSwish();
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
                var top = Half(cut, digits, ink, fx.PrevValues[k], step, true);
                var bot = Half(cut, digits, ink, fx.PrevValues[k], step, false);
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
            var slashAlpha = new List<Graphic>();
            foreach (var s in slashes) slashAlpha.AddRange(s.rt.GetComponentsInChildren<Graphic>());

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
            for (float t = 0f; t < T; t += Time.unscaledDeltaTime)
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
                foreach (var g in slashAlpha) { var c = g.color; c.a = g is Image im && im.name == "Glow" ? 0.45f * fade : fade; g.color = c; }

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
        //  Utilidades
        // ------------------------------------------------------------------
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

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

        // Swish: ruido con un paso de banda que barre de agudo a grave, crece y se apaga.
        static AudioClip MakeSwish()
        {
            var rng = new System.Random(11);
            float lp1 = 0f, lp2 = 0f;
            return Make("swish", 0.45f, t =>
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = Mathf.Lerp(0.45f, 0.04f, t / 0.45f);
                lp1 += (w - lp1) * k;
                lp2 += (lp1 - lp2) * k;
                float band = lp1 - lp2;
                float env = Mathf.Min(1f, t / 0.12f) * Mathf.Exp(-Mathf.Max(0f, t - 0.12f) * 12f);
                return band * env * 3.2f;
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
    }
}
