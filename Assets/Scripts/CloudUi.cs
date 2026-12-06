using System;
using System.Threading.Tasks;
using UnityEngine;

namespace VSDoku
{
    // Cuándo se sincroniza con la nube y cómo se refleja en pantalla lo que llega.
    public partial class SudokuGame
    {
        const float CloudInterval = 20f;
        float nextCloudCheck;
        bool signingOut;

        void UpdateCloud()
        {
            if (Time.unscaledTime < nextCloudCheck) return;
            nextCloudCheck = Time.unscaledTime + CloudInterval;
            if (CloudSync.NeedsPush) SyncCloud();
        }

        async void SyncCloud() => await TrySyncCloud();

        async Task<bool> TrySyncCloud()
        {
            try { await CloudSync.SyncAsync(); return true; }
            catch (Exception e) { Debug.LogWarning("No se pudo guardar en la nube: " + e.Message); return false; }
        }

        void OnCloudData()
        {
            if (this == null) return;
            Themes.Reload();
            enabledMask = PlayerPrefs.GetInt(MaskKey, Punishments.AllMask) & Punishments.AllMask;
            // Solo se reconstruye donde no se interrumpe nada; el resto de pantallas lee los datos al abrirse.
            bool onMenu = menuScreen.activeSelf, onProfile = profileScreen.activeSelf;
            if ((onMenu || onProfile) && !claimingLevel)
            {
                themesUnlockedShown = Themes.Unlocked;
                RebuildUI();
                if (onProfile) ShowProfile();
            }
            else
            {
                RefreshGems();
                RefreshLevel();
            }
        }

        // Antes de cerrar sesión se sube lo pendiente.
        async void SignOut()
        {
            if (signingOut) return;
            signingOut = true;
            await TrySyncCloud();
            signingOut = false;
            Account.SignOut();
            if (this == null) return;
            RefreshAccount();
            SyncThemes();
        }
    }
}
