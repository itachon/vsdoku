using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VSDoku
{
    // Amigos y perfiles de otros jugadores (con su personaje vestido).
    public partial class SudokuGame
    {
        GameObject friendsScreen, publicScreen;
        RectTransform friendsContent;
        Text publicName, publicStatus, friendActionLabel;
        Button friendAction;
        RawImage publicFigure;
        string viewedPlayer;
        bool confirmRemove;
        int socialRequest; // descarta respuestas que llegan cuando ya se cambió de pantalla

        void BuildSocialScreens()
        {
            var friends = NewScreen("Friends");
            friendsScreen = friends.gameObject;
            ScreenHeader(friends, "‹ Perfil", ShowProfile, "Amigos");
            friendsContent = NewScroll(friends, 160, 20);
            friendsScreen.SetActive(false);

            var screen = NewScreen("PublicProfile");
            publicScreen = screen.gameObject;
            ScreenHeader(screen, "‹ Amigos", ShowFriends, "Perfil");

            var card = NewImage("Card", screen, ColCard);
            UiKit.Round(card, 28 * U);
            Set(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(ProfileWidth, 1180));
            publicName = NewText(card.transform, "", 64, ColInk, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.Display);
            publicName.supportRichText = false; // lo escribe otra persona
            Set(publicName.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(880, 90));
            FitText(publicName, 30);
            Pedestal(card.transform, new Vector2(0.5f, 0), new Vector2(0, 110));
            publicFigure = NewLiveView(card.transform, liveStage.Full, new Vector2(0.5f, 0), new Vector2(0, 540), new Vector2(620, 930));
            publicFigure.raycastTarget = true;
            publicFigure.gameObject.AddComponent<AvatarSpin>().Stage = liveStage;
            publicStatus = NewText(card.transform, "", 36, ColMuted);
            publicStatus.raycastTarget = false;

            Image fill;
            friendAction = GameBtn(screen, "", UiKit.SemiBold, 40, ColAccentDark, ToggleFriend, out fill, out friendActionLabel);
            Set((RectTransform)friendAction.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1360), new Vector2(560, 120));
            publicScreen.SetActive(false);
        }

        void HideSocial()
        {
            socialRequest++;
            friendsScreen.SetActive(false);
            publicScreen.SetActive(false);
        }

        // Sube el perfil si hay sesión; sin conexión se volverá a intentar al abrirlo.
        async void PublishProfile()
        {
            try { await PlayerNetwork.PublishAsync(); }
            catch (Exception e) { Debug.LogWarning("No se pudo publicar el perfil: " + e.Message); }
        }

        // Tras iniciar o recuperar la sesión.
        async void SyncProfile()
        {
            try
            {
                await CloudSync.SyncAsync(); // primero los datos propios: dicen de quién es el dispositivo
                await PlayerNetwork.SyncAsync();
            }
            catch (Exception e) { Debug.LogWarning("No se pudo sincronizar el perfil: " + e.Message); return; }
            if (this == null) return;
            if (menuScreen.activeSelf) RefreshMenuAvatar();
            else if (profileScreen.activeSelf) ShowProfile();
        }

        // =====================================================================
        //  Lista de amigos
        // =====================================================================
        async void ShowFriends()
        {
            playing = false;
            HideAll();
            friendsScreen.SetActive(true);
            Clear(friendsContent);
            int request = socialRequest;

            if (!Account.IsSignedIn)
            {
                Message("Inicia sesión para tener amigos y para que puedan ver tu personaje.", 130);
                var row = NewRow(friendsContent, "Login", 130);
                Image f; Text l;
                GameBtn(row, "Iniciar sesión", UiKit.SemiBold, 40, ColAccentDark, StartSignIn, out f, out l);
                return;
            }

            SectionLabel(friendsContent, "MI CÓDIGO (COMPÁRTELO)");
            ListRow(PlayerNetwork.MyCode, "Copiar", () =>
            {
                GUIUtility.systemCopyBuffer = PlayerNetwork.MyCode;
                ShowNotice("Código copiado");
            });

            SectionLabel(friendsContent, "VER UN PERFIL");
            var field = NewField(friendsContent, "Pega el código de un jugador");
            field.onEndEdit.RemoveAllListeners(); // no son datos del perfil
            field.characterLimit = 64;
            var open = NewRow(friendsContent, "Open", 110);
            Image of; Text ol;
            GameBtn(open, "Ver perfil", UiKit.SemiBold, 40, ColAccentDark, () =>
            {
                var code = PlayerNetwork.CleanCode(field.text);
                if (code == null) ShowNotice("Ese código no es válido");
                else ShowPublicProfile(code);
            }, out of, out ol);

            var loading = Message("Cargando amigos…", 80);
            PublishProfile();
            try { await PlayerNetwork.RefreshFriendsAsync(); }
            catch (Exception e)
            {
                Debug.LogWarning("Amigos: " + e);
                if (this != null && request == socialRequest) loading.text = "No se pudo cargar la lista. Revisa tu conexión.";
                return;
            }
            if (this == null || request != socialRequest) return;
            loading.gameObject.SetActive(false);

            var incoming = PlayerNetwork.Incoming.ToList();
            if (incoming.Count > 0)
            {
                SectionLabel(friendsContent, "SOLICITUDES RECIBIDAS");
                foreach (var r in incoming) FriendRow(r.Member.Id, request);
            }
            SectionLabel(friendsContent, "MIS AMIGOS");
            var list = PlayerNetwork.Friends.ToList();
            if (list.Count == 0) Message("Todavía no tienes amigos. Pide a alguien su código.", 80);
            foreach (var r in list) FriendRow(r.Member.Id, request);
        }

        // La fila aparece enseguida y toma el apodo cuando llega el perfil.
        async void FriendRow(string playerId, int request)
        {
            var label = ListRow("Jugador…", "Ver", () => ShowPublicProfile(playerId));
            try
            {
                var profile = await PlayerNetwork.LoadAsync(playerId);
                if (this == null || request != socialRequest || label == null) return;
                label.text = DisplayName(profile);
            }
            catch (Exception e) { Debug.LogWarning("Perfil de amigo: " + e.Message); }
        }

        static string DisplayName(PublicProfile p) => p != null && p.nickname.Length > 0 ? p.nickname : "Jugador sin apodo";

        Text Message(string text, float height)
        {
            var t = NewText(friendsContent, text, 32, ColMuted);
            Fixed(t.gameObject, height);
            return t;
        }

        // Fila de lista: texto a la izquierda y un botón a la derecha.
        Text ListRow(string text, string action, UnityAction onClick)
        {
            var card = NewImage("Row", friendsContent, ColCard);
            UiKit.Round(card, 16 * U);
            Fixed(card.gameObject, 125);
            var label = NewText(card.transform, text, 36, ColInk, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.SemiBold);
            label.supportRichText = false;
            label.rectTransform.offsetMin = new Vector2(36, 0);
            label.rectTransform.offsetMax = new Vector2(-260, 0);
            FitText(label, 18);
            Image f; Text l;
            var b = GameBtn(card.transform, action, UiKit.SemiBold, 34, ColAccentDark, onClick, out f, out l);
            Set((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(220, 90));
            return label;
        }

        static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false); // Destroy es diferido: que no cuente en el layout de este frame
                Destroy(child);
            }
        }

        // =====================================================================
        //  Perfil de otro jugador
        // =====================================================================
        async void ShowPublicProfile(string playerId)
        {
            playing = false;
            HideAll();
            publicScreen.SetActive(true);
            viewedPlayer = playerId;
            confirmRemove = false;
            publicName.text = "";
            publicStatus.text = "Cargando…";
            publicFigure.enabled = false;
            friendAction.gameObject.SetActive(false);
            int request = socialRequest;

            PublicProfile profile;
            try { profile = await PlayerNetwork.LoadAsync(playerId); }
            catch (Exception e)
            {
                Debug.LogWarning("Perfil público: " + e.Message);
                if (this != null && request == socialRequest) publicStatus.text = "No se pudo cargar el perfil.";
                return;
            }
            if (this == null || request != socialRequest) return;
            if (profile == null) { publicStatus.text = "Ese código no tiene un perfil publicado."; return; }
            ShowViewedProfile(profile);

            try { await PlayerNetwork.RefreshFriendsAsync(); }
            catch (Exception e) { Debug.LogWarning("Amigos: " + e.Message); return; }
            if (this == null || request != socialRequest) return;
            RefreshFriendAction();
        }

        void ShowViewedProfile(PublicProfile profile)
        {
            publicName.text = DisplayName(profile);
            publicStatus.text = "";
            publicFigure.enabled = true;
            ShowLive(profile.avatar);
        }

        bool IsFriend => PlayerNetwork.Friends.Any(r => r.Member.Id == viewedPlayer);

        void RefreshFriendAction()
        {
            friendAction.gameObject.SetActive(viewedPlayer != PlayerNetwork.MyCode);
            bool friend = IsFriend;
            bool sent = !friend && PlayerNetwork.Outgoing.Any(r => r.Member.Id == viewedPlayer);
            friendActionLabel.text = friend ? (confirmRemove ? "Toca otra vez para quitar" : "Quitar amigo")
                                   : sent ? "Solicitud enviada"
                                   : PlayerNetwork.Incoming.Any(r => r.Member.Id == viewedPlayer) ? "Aceptar solicitud" : "Añadir amigo";
            friendAction.interactable = !sent;
        }

        async void ToggleFriend()
        {
            string player = viewedPlayer;
            bool remove = IsFriend;
            if (remove && !confirmRemove) { confirmRemove = true; RefreshFriendAction(); return; }
            confirmRemove = false;
            friendAction.interactable = false;
            int request = socialRequest;
            try
            {
                if (remove) await PlayerNetwork.RemoveFriendAsync(player);
                else await PlayerNetwork.AddFriendAsync(player);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Amigos: " + e.Message);
                if (this != null) ShowNotice("No se pudo completar. Inténtalo de nuevo.");
            }
            if (this == null || request != socialRequest) return;
            RefreshFriendAction();
        }
    }
}
