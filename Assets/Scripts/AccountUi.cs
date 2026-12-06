using System;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    // Eliminar la cuenta (con confirmación) y el enlace a la política de privacidad.
    public partial class SudokuGame
    {
        GameObject deleteOverlay;
        Text deleteInfo;
        Button deleteConfirm, deleteCancel, deleteWeb;
        bool deletingAccount;

        const string DeleteWarning =
            "Se borrarán tu perfil, avatar, gemas, nivel, tiempos, partidas guardadas y amigos, " +
            "en la nube y en este teléfono.\n\nNo se puede deshacer.";

        void BuildAccountDeletion()
        {
            deletingAccount = false;
            var overlay = NewImage("DeleteOverlay", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.7f));
            Stretch(overlay.rectTransform);
            deleteOverlay = overlay.gameObject;

            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 900));

            var title = NewText(card.transform, "Eliminar cuenta", 60, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(820, 100));
            deleteInfo = NewText(card.transform, "", 38, ColMuted);
            deleteInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            Set(deleteInfo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(780, 380));

            deleteConfirm = NewButton(card.transform, "Eliminar para siempre", Pal.Danger, Pal.DangerText, 44, ConfirmDeletion);
            Set((RectTransform)deleteConfirm.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(760, 130));

            Image fill; Text label;
            deleteWeb = GameBtn(card.transform, "Borrar también mi cuenta de Unity", UiKit.SemiBold, 34, ColAccentDark,
                () => Application.OpenURL(Account.DeleteAccountUrl), out fill, out label);
            Set((RectTransform)deleteWeb.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(760, 130));

            deleteCancel = GameBtn(card.transform, "Cancelar", UiKit.SemiBold, 40, ColAccentDark,
                () => deleteOverlay.SetActive(false), out fill, out label);
            Set((RectTransform)deleteCancel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(760, 120));
            deleteOverlay.SetActive(false);
        }

        void AskDeleteAccount()
        {
            deleteInfo.text = DeleteWarning;
            deleteConfirm.gameObject.SetActive(true);
            deleteConfirm.interactable = deleteCancel.interactable = true;
            deleteWeb.gameObject.SetActive(false);
            deleteCancel.GetComponentInChildren<Text>().text = "Cancelar";
            deleteOverlay.transform.SetAsLastSibling();
            deleteOverlay.SetActive(true);
        }

        async void ConfirmDeletion()
        {
            if (deletingAccount) return;
            deletingAccount = true;
            deleteConfirm.interactable = deleteCancel.interactable = false;
            deleteInfo.text = "Eliminando…";
            try { await AccountDeletion.RunAsync(); }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo eliminar la cuenta: " + e.Message);
                deletingAccount = false;
                if (this == null) return;
                deleteInfo.text = "No se pudo eliminar la cuenta. Revisa tu conexión e inténtalo de nuevo.";
                deleteConfirm.interactable = deleteCancel.interactable = true;
                return;
            }
            deletingAccount = false;
            if (this == null) return;

            // La interfaz se rehace sin sesión ni datos, y encima queda el resultado.
            Themes.Reload();
            themesUnlockedShown = Themes.Unlocked;
            enabledMask = PlayerPrefs.GetInt(MaskKey, Punishments.AllMask) & Punishments.AllMask;
            RebuildUI();
            deleteInfo.text = "Tu cuenta del juego y sus datos se eliminaron.\n\n" +
                              "La cuenta de Unity con la que entrabas (tu correo) se borra aparte, en la web de Unity.";
            deleteConfirm.gameObject.SetActive(false);
            deleteWeb.gameObject.SetActive(true);
            deleteCancel.GetComponentInChildren<Text>().text = "Cerrar";
            deleteOverlay.transform.SetAsLastSibling();
            deleteOverlay.SetActive(true);
        }

        void OpenPrivacyPolicy()
        {
            if (string.IsNullOrEmpty(Account.PrivacyPolicyUrl))
                ShowNotice("La política de privacidad todavía no está publicada");
            else Application.OpenURL(Account.PrivacyPolicyUrl);
        }
    }
}
