using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Inicio de sesión opcional con Unity Player Accounts (correo, Google o Apple en la página de Unity).
    /// La sesión queda guardada en el dispositivo: al reabrir la app se recupera sin volver a pedir login.
    /// </summary>
    public static class Account
    {
        /// <summary>Dirección pública de la política de privacidad (texto en docs/privacidad.html).</summary>
        public static readonly string PrivacyPolicyUrl = "";
        public const string DeleteAccountUrl = "https://player-account.unity.com/delete-account";
        public const string PrivacyEmail = "unity-player-login-privacy@unity3d.com";

        /// <summary>Resultado del login iniciado con <see cref="StartSignInAsync"/>: (éxito, mensaje de error).</summary>
        public static event Action<bool, string> SignInFinished;

        static Task initTask;

        // El editor entra en Play sin recargar el dominio: lo estático sobrevive, pero los servicios no.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => initTask = null;

        public static bool IsSignedIn =>
            UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

        static Task InitAsync() => initTask ??= Init();

        static async Task Init()
        {
            await UnityServices.InitializeAsync();
            PlayerAccountService.Instance.SignedIn += OnPlayerAccountSignedIn;
            PlayerAccountService.Instance.SignInFailed += e => SignInFinished?.Invoke(false, Describe(e));
        }

        /// <summary>Recupera la sesión guardada. Devuelve false si hay que pedir login.</summary>
        public static async Task<bool> TryRestoreAsync()
        {
            try
            {
                await InitAsync();
                var auth = AuthenticationService.Instance;
                if (auth.IsSignedIn) return true;
                if (!auth.SessionTokenExists) return false;
                // Con un token de sesión guardado, este método recupera al mismo jugador (no crea uno anónimo nuevo).
                await auth.SignInAnonymouslyAsync();
                return auth.IsSignedIn;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo recuperar la sesión: " + e.Message);
                if (initTask != null && initTask.IsFaulted) initTask = null; // sin red al arrancar: reintentar luego
                return false;
            }
        }

        /// <summary>Abre la página de login de Unity en el navegador. El resultado llega por <see cref="SignInFinished"/>.</summary>
        public static async Task StartSignInAsync()
        {
            try
            {
                await InitAsync();
                if (PlayerAccountService.Instance.IsSignedIn) { OnPlayerAccountSignedIn(); return; }
                await PlayerAccountService.Instance.StartSignInAsync();
            }
            catch (Exception e)
            {
                if (initTask != null && initTask.IsFaulted) initTask = null;
                Debug.LogException(e);
                SignInFinished?.Invoke(false, Describe(e));
            }
        }

        static async void OnPlayerAccountSignedIn()
        {
            try
            {
                await AuthenticationService.Instance.SignInWithUnityAsync(PlayerAccountService.Instance.AccessToken);
                SignInFinished?.Invoke(true, null);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SignInFinished?.Invoke(false, Describe(e));
            }
        }

        public static void SignOut()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) return;
            AuthenticationService.Instance.SignOut(true); // borra la sesión guardada
            PlayerAccountService.Instance.SignOut();
        }

        static string Describe(Exception e)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return "Sin conexión a internet";
            return "No se pudo iniciar sesión. Inténtalo de nuevo.";
        }
    }
}
