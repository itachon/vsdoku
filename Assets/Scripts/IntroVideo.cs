using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace VSDoku
{
    /// <summary>
    /// Video de presentación (araucadev → versudoku) al abrir la app, encima del menú. Se salta tocando
    /// la pantalla y nunca bloquea el juego: si falla o tarda, desaparece.
    /// El video se genera con tools/intro_video.
    /// </summary>
    public class IntroVideo : MonoBehaviour, IPointerClickHandler
    {
        const string ClipPath = "Intro/intro";
        const float PrepareTimeout = 4f, PlayMargin = 2f, FadeTime = 0.35f;
        static readonly Color32 Background = new Color32(16, 35, 28, 255); // el fondo del primer fotograma

        RenderTexture texture;
        CanvasGroup group;
        bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var clip = Resources.Load<VideoClip>(ClipPath);
            if (clip == null) return;
            new GameObject("IntroVideo").AddComponent<IntroVideo>().StartCoroutine("Run", clip);
        }

        IEnumerator Run(VideoClip clip)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();

            var back = NewChild<Image>("Background");
            back.color = Background; // además recibe los toques: nada del menú se pulsa por debajo

            texture = new RenderTexture((int)clip.width, (int)clip.height, 0);
            var picture = NewChild<RawImage>("Picture");
            picture.texture = texture;
            picture.raycastTarget = false;
            picture.enabled = false;
            // Llena la pantalla recortando los bordes (el contenido va centrado).
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)clip.width / clip.height;

            var player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            // El menú se construye en el mismo arranque: con el reloj de audio el video saltaría esa pausa.
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.errorReceived+= (_, message) => { Debug.LogWarning("Intro: " + message); finished = true; };
            player.loopPointReached += _ => finished = true;
            player.Prepare();

            for (float t = 0; !player.isPrepared && !finished && t < PrepareTimeout; t += Time.unscaledDeltaTime)
                yield return null;
            // Dejar pasar los fotogramas lentos del arranque antes de reproducir.
            for (int i = 0; i < 10 && !finished && (i < 2 || Time.unscaledDeltaTime > 0.1f); i++)
                yield return null;
            if (player.isPrepared && !finished)
            {
                player.Play();
                while (!finished && player.frame < 1) yield return null;
                picture.enabled = true;
                for (float t = 0; !finished && t < clip.length + PlayMargin; t += Time.unscaledDeltaTime)
                    yield return null;
            }

            for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / FadeTime;
                yield return null;
            }
            Destroy(gameObject);
        }

        public void OnPointerClick(PointerEventData eventData) => finished = true;

        T NewChild<T>(string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.AddComponent<T>();
        }

        void OnDestroy()
        {
            if (texture == null) return;
            texture.Release();
            Destroy(texture);
        }
    }
}
