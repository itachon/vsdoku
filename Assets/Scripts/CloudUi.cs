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

        // Una compra no espera a la comprobación periódica. Sin conexión, esa comprobación lo reintenta.
        async void PushPurchase()
        {
            try { await CloudSync.PushAsync(); }
            catch (Exception e) { Debug.LogWarning("No se pudo guardar la compra en la nube: " + e.Message); }
        }

        bool preparingPurchase;

        // Solo se compra con sesión y con los datos ya unidos a la cuenta: así la compra no se pierde
        // al desinstalar ni al juntarse con un saldo que ya estaba en la nube.
        async void BuyFromShop(StoreItem item)
        {
            if (preparingPurchase) return;
            preparingPurchase = true;
            try
            {
                await Account.TryRestoreAsync();
                if (this == null) return;
                if (!Account.IsSignedIn)
                {
                    if (Application.internetReachability == NetworkReachability.NotReachable) ShowNotice("Sin conexión a internet");
                    else ShowSignInToBuy();
                    return;
                }
                bool synced = await TrySyncCloud();
                if (this == null || !shopScreen.activeSelf) return; // salió de la tienda mientras tanto
                if (synced && CloudSync.Linked) Store.Buy(item);
                else ShowNotice("No se pudo conectar con tu cuenta. Inténtalo de nuevo.");
            }
            finally { preparingPurchase = false; }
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
