using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VSDoku
{
    /// <summary>Destello, rayos sobre las casillas afectadas, temblor del tablero y trueno.</summary>
    public static class LightningFx
    {
        static AudioClip thunder;
        public static AudioClip Thunder => thunder ? thunder : thunder = MakeThunder();

        public static IEnumerator Play(PunishmentFx fx)
        {
            fx.Play(Thunder);
            var layer = fx.FxLayer;
            var flash = SudokuGame.NewImage("Flash", layer, Color.clear);
            SudokuGame.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            var basePos = fx.Board.anchoredPosition;

            var targets = new List<Vector2>();
            // Con el tablero oculto no se apunta a las casillas borradas, para no delatarlas.
            if (!fx.Blind) foreach (int i in fx.Cells) targets.Add(fx.CellPos(i));
            while (targets.Count < 3) targets.Add(fx.CellPos(Random.Range(0, 81)));

            var bolts = new List<GameObject>();
            const float dur = 0.7f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                while (bolts.Count < targets.Count && t >= bolts.Count * 0.07f)
                    bolts.Add(MakeBolt(layer, targets[bolts.Count]));
                float k = 1f - t / dur;
                flash.color = new Color(1f, 1f, 1f, 0.6f * k * k);
                foreach (var b in bolts) b.SetActive(Random.value > 0.3f);
                fx.Board.anchoredPosition = basePos + Random.insideUnitCircle * 16f * k;
                yield return null;
            }
            foreach (var b in bolts) Object.Destroy(b);
            Object.Destroy(flash.gameObject);
            fx.Board.anchoredPosition = basePos;
        }

        // Rayo en zigzag desde arriba de la capa hasta 'end' (coordenadas de la capa).
        public static GameObject MakeBolt(RectTransform layer, Vector2 end)
        {
            var root = SudokuGame.NewRect("Bolt", layer);
            var start = new Vector2(end.x + Random.Range(-160f, 160f), layer.rect.height / 2f + 40f);
            const int segs = 10;
            var prev = start;
            for (int s = 1; s <= segs; s++)
            {
                var p = Vector2.Lerp(start, end, s / (float)segs);
                if (s < segs) p.x += Random.Range(-45f, 45f);
                Segment(root, prev, p, 26f, new Color(0.55f, 0.75f, 1f, 0.35f)); // brillo
                Segment(root, prev, p, 7f, new Color(1f, 1f, 0.92f, 1f));       // núcleo
                prev = p;
            }
            return root.gameObject;
        }

        static void Segment(Transform parent, Vector2 a, Vector2 b, float width, Color color)
        {
            var img = SudokuGame.NewImage("Seg", parent, color);
            img.raycastTarget = false;
            var d = b - a;
            SudokuGame.Set(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), (a + b) / 2f, new Vector2(width, d.magnitude + width / 2f));
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }

        // Trueno: chasquido inicial + retumbo grave (ruido filtrado) que se apaga.
        static AudioClip MakeThunder()
        {
            const int rate = 44100;
            int n = (int)(rate * 1.6f);
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int s = 0; s < n; s++)
            {
                float t = s / (float)rate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.08f;
                float crack = w * Mathf.Exp(-t * 25f) * 0.5f;
                float rumble = lp * Mathf.Exp(-t * 2.2f) * (1f + 0.5f * Mathf.Sin(t * 9f)) * 2.5f;
                data[s] = Mathf.Clamp((crack + rumble) * Mathf.Min(1f, t * 400f), -1f, 1f);
            }
            var clip = AudioClip.Create("thunder", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
