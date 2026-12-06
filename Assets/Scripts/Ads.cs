using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Publicidad con Unity LevelPlay (anuncio intersticial) en dos momentos: al empezar la primera partida
    /// del jugador (una sola vez en el dispositivo) y al reclamar cada subida de nivel.
    /// Si no hay anuncio (sin conexión, sin inventario) nunca se bloquea el juego.
    /// Con la compra «quitar anuncios» (Store.NoAds) no se muestra ninguno.
    /// </summary>
    public static class Ads
    {
        // Pega aquí el App Key del dashboard de LevelPlay (https://platform.ironsrc.com/ > Apps).
        const string AppKey = "29ff80e4d";
        const string InterstitialAdUnitId = "j8a0tf97obqm6r8q";
        const string SeenKey = "vsdoku_first_ad_seen";

        static LevelPlayInterstitialAd interstitial;
        static bool initStarted, showing;

        static bool AlreadySeen => PlayerPrefs.GetInt(SeenKey, 0) == 1;

        // Play en el editor sin recargar el dominio: empezar de cero.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            interstitial = null;
            initStarted = showing = false;
            LevelPlay.OnInitSuccess -= OnInitSuccess;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (initStarted || Store.NoAds || string.IsNullOrEmpty(AppKey)) return;
            initStarted = true;
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += e => Debug.LogWarning("LevelPlay no se pudo iniciar: " + e.ErrorMessage);
            LevelPlay.Init(AppKey);
        }

        static void OnInitSuccess(LevelPlayConfiguration config)
        {
            interstitial = new LevelPlayInterstitialAd(InterstitialAdUnitId);
            interstitial.OnAdLoadFailed += e => Debug.LogWarning("Anuncio no cargado: " + e.ErrorMessage);
            interstitial.OnAdDisplayed += _ => PlayerPrefs.SetInt(SeenKey, 1);
            interstitial.OnAdDisplayFailed += (_, e) => { Debug.LogWarning("Anuncio no mostrado: " + e.ErrorMessage); showing = false; interstitial.LoadAd(); };
            interstitial.OnAdClosed += _ => { PlayerPrefs.SetInt(SeenKey, 1); PlayerPrefs.Save(); showing = false; interstitial.LoadAd(); }; // deja listo el siguiente
            interstitial.LoadAd();
        }

        /// <summary>
        /// Rutina para usar con <c>yield return</c>: muestra el anuncio si es la primera vez y hay uno listo,
        /// y espera a que se cierre. Si no hay anuncio, vuelve de inmediato.
        /// </summary>
        public static IEnumerator ShowFirstGameAd()
        {
            if (AlreadySeen) yield break;
            yield return Show();
        }

        /// <summary>
        /// Anuncio previo a una subida de nivel. Si todavía no cargó, espera unos segundos;
        /// si no llega, vuelve y el nivel se aplica igual.
        /// </summary>
        public static IEnumerator ShowLevelUpAd()
        {
            if (Store.NoAds || interstitial == null) yield break;
            if (!interstitial.IsAdReady())
            {
                interstitial.LoadAd();
                float wait = 4f;
                while (wait > 0f && !interstitial.IsAdReady())
                {
                    wait -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            yield return Show();
        }

        static IEnumerator Show()
        {
            if (Store.NoAds || interstitial == null || !interstitial.IsAdReady()) yield break;
            showing = true;
            interstitial.ShowAd();
            float timeout = 120f; // por si el anuncio nunca avisa del cierre
            while (showing && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            showing = false;
        }
    }
}
