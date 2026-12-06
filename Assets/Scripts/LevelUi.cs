using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VSDoku
{
    // Niveles en pantalla: la felicitación al subir, la barra del perfil y la insignia del menú.
    public partial class SudokuGame
    {
        GameObject levelOverlay;
        Text levelInfo, levelButtonLabel, levelNote;
        Button levelButton;
        Text menuLevel, profileLevel, profileXp;
        RectTransform profileXpFill;
        bool claimingLevel;

        void BuildLevelUp()
        {
            claimingLevel = false; // al reconstruir la interfaz se detienen las corrutinas
            var overlay = NewImage("LevelUpOverlay", safeRoot, new Color(ColInk.r, ColInk.g, ColInk.b, 0.7f));
            Stretch(overlay.rectTransform);
            levelOverlay = overlay.gameObject;

            var card = NewImage("Card", overlay.transform, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 620));

            var title = NewText(card.transform, "¡Felicitaciones!", 76, ColAccent, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            Set(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(840, 110));
            levelInfo = NewText(card.transform, "", 42, ColMuted);
            Set(levelInfo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(800, 120));

            levelButton = NewButton(card.transform, "", ColAccent, Color.white, 64, () => { if (!claimingLevel) StartCoroutine(ClaimLevel()); });
            Set((RectTransform)levelButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(760, 160));
            levelButtonLabel = levelButton.GetComponentInChildren<Text>();

            levelNote = NewText(card.transform, "", 30, ColMuted);
            Set(levelNote.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(800, 50));
            levelOverlay.SetActive(false);
        }

        /// <summary>Da la experiencia de una victoria y devuelve cuánta fue.</summary>
        int GainXp(Difficulty d)
        {
            int xp = Levels.XpFor(d);
            Levels.Add(xp);
            return xp;
        }

        // Encima de lo que haya en pantalla; si no se reclama, vuelve a salir en el menú.
        void ShowLevelUpIfPending()
        {
            if (!Levels.Pending) { levelOverlay.SetActive(false); return; }
            int next = Levels.Level + 1;
            levelInfo.text = "Has completado el nivel " + Levels.Level + ".\nToca el botón para subir.";
            levelButtonLabel.text = "Nivel " + next;
            levelNote.text = Store.NoAds ? "" : "Verás un anuncio antes de subir";
            levelButton.interactable = true;
            levelOverlay.transform.SetAsLastSibling();
            levelOverlay.SetActive(true);
        }

        // Anuncio (si no compró quitarlos) y, al cerrarlo, la subida.
        IEnumerator ClaimLevel()
        {
            claimingLevel = true;
            levelButton.interactable = false;
            if (!Store.NoAds)
            {
                levelButtonLabel.text = "Cargando…";
                yield return Ads.ShowLevelUpAd();
            }
            claimingLevel = false;
            if (!Levels.Claim()) yield break;

            levelOverlay.SetActive(false);
            RefreshLevel();
            PlaySound(fanfareClip);
            ShowNotice("¡Ya eres nivel " + Levels.Level + "!");
            ShowLevelUpIfPending(); // puede quedar otra subida pendiente
        }

        void RefreshLevel()
        {
            if (menuLevel != null) menuLevel.text = Levels.Level.ToString();
            if (profileLevel == null) return;
            profileLevel.text = "Nivel " + Levels.Level;
            profileXp.text = Mathf.Min(Levels.Xp, Levels.Needed(Levels.Level)) + " / " + Levels.Needed(Levels.Level) + " XP";
            profileXpFill.anchorMax = new Vector2(Levels.Progress, 1);
            profileXpFill.gameObject.SetActive(Levels.Progress > 0f);
        }

        // Insignia con el número de nivel sobre el botón del perfil en el menú.
        void BuildLevelBadge(Transform button)
        {
            var badge = NewImage("Level", button, ColAccent);
            badge.raycastTarget = false;
            UiKit.Round(badge, 22);
            Set(badge.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-12, 8), new Vector2(60, 46));
            menuLevel = NewText(badge.transform, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.SemiBold);
            FitText(menuLevel, 18);
        }

        // Tarjeta del perfil: nivel, barra de experiencia y cuánto falta.
        void BuildLevelCard(Transform content)
        {
            var card = NewImage("LevelCard", content, ColCard);
            UiKit.Round(card, 20 * U);
            Fixed(card.gameObject, 150);
            profileLevel = NewText(card.transform, "", 48, ColInk, TextAnchor.UpperLeft, FontStyle.Normal, UiKit.Display);
            profileLevel.rectTransform.offsetMin = new Vector2(36, 0);
            profileLevel.rectTransform.offsetMax = new Vector2(-36, -22);
            profileXp = NewText(card.transform, "", 34, ColMuted, TextAnchor.UpperRight);
            profileXp.rectTransform.offsetMin = new Vector2(36, 0);
            profileXp.rectTransform.offsetMax = new Vector2(-36, -32);

            var track = NewImage("Track", card.transform, UiKit.Border);
            UiKit.Round(track, 14);
            track.rectTransform.anchorMin = Vector2.zero;
            track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.offsetMin = new Vector2(36, 28);
            track.rectTransform.offsetMax = new Vector2(-36, 58);
            var fill = NewImage("Fill", track.transform, ColAccent);
            UiKit.Round(fill, 14);
            profileXpFill = fill.rectTransform;
            Stretch(profileXpFill);
        }
    }
}
