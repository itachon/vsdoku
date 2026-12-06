using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Options;
using UnityEngine;
using SaveOptions = Unity.Services.CloudSave.Models.Data.Player.SaveOptions;

namespace VSDoku
{
    /// <summary>Lo que ven los demás: el apodo y el personaje con su ropa. Nunca el nombre completo.</summary>
    [Serializable]
    public class PublicProfile
    {
        public string nickname = "";
        public AvatarConfig avatar = new AvatarConfig();

        public static PublicProfile Mine()
            => new PublicProfile { nickname = ProfileStore.LoadData().nickname, avatar = ProfileStore.LoadAvatar() };

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Los datos vienen de otro jugador: se recortan y se dejan dentro de rango.</summary>
        public static PublicProfile FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            PublicProfile p;
            try { p = JsonUtility.FromJson<PublicProfile>(json); }
            catch (ArgumentException) { return null; }
            if (p == null) return null;
            p.nickname = (p.nickname ?? "").Trim();
            if (p.nickname.Length > ProfileStore.MaxLength) p.nickname = p.nickname.Substring(0, ProfileStore.MaxLength);
            p.avatar = (p.avatar ?? new AvatarConfig()).Clamp();
            return p;
        }
    }

    /// <summary>
    /// Perfiles públicos (Cloud Save, acceso «Public») y amigos (Unity Friends).
    /// Todo necesita sesión iniciada. El código de un jugador es su PlayerId.
    /// </summary>
    public static class PlayerNetwork
    {
        const string Key = "profile";
        static string published; // último perfil subido (jugador + contenido), para no repetir
        static Task publishing = Task.CompletedTask;

        // Play en el editor sin recargar el dominio: empezar de cero.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            published = null;
            publishing = Task.CompletedTask;
        }

        /// <summary>La subida de perfil en curso, si la hay.</summary>
        public static Task Publishing => publishing;

        public static string MyCode => Account.IsSignedIn ? AuthenticationService.Instance.PlayerId : "";

        /// <summary>Un código pegado por el usuario: se quitan espacios y se descarta lo que no puede serlo.</summary>
        public static string CleanCode(string text)
        {
            var code = (text ?? "").Trim();
            return code.Length >= 10 && code.Length <= 64 && code.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') ? code : null;
        }

        /// <summary>
        /// Deja de acuerdo el perfil local y el publicado: si este dispositivo no tiene uno propio
        /// (recién instalado) recupera el publicado; si lo tiene, lo sube.
        /// </summary>
        public static async Task SyncAsync()
        {
            if (!Account.IsSignedIn) return;
            if (ProfileStore.HasLocal) { await PublishAsync(); return; }
            var cloud = await LoadAsync(MyCode);
            if (cloud == null || ProfileStore.HasLocal) return;
            ProfileStore.SaveAvatar(cloud.avatar);
            var data = ProfileStore.LoadData();
            data.nickname = cloud.nickname;
            ProfileStore.SaveData(data);
        }

        /// <summary>Sube el perfil local. Las subidas van en orden: la última gana.</summary>
        public static Task PublishAsync()
        {
            // Sin nada propio no se sube, para no pisar lo publicado desde otro dispositivo.
            if (!Account.IsSignedIn || !ProfileStore.HasLocal) return Task.CompletedTask;
            // Hasta sincronizar, lo guardado aquí podría ser de otra cuenta.
            if (CloudSync.Paused || CloudSync.Owner != MyCode) return Task.CompletedTask;
            return publishing = Upload(publishing, MyCode, PublicProfile.Mine().ToJson());
        }

        static async Task Upload(Task previous, string player, string json)
        {
            try { await previous; } catch (Exception) { /* ya informado a quien la pidió */ }
            if (published == player + json || MyCode != player) return;
            await CloudSaveService.Instance.Data.Player.SaveAsync(
                new Dictionary<string, object> { { Key, json } }, new SaveOptions(new PublicWriteAccessClassOptions()));
            published = player + json;
        }

        /// <summary>Perfil público de un jugador, o null si no ha publicado ninguno.</summary>
        public static async Task<PublicProfile> LoadAsync(string playerId)
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { Key }, new LoadOptions(new PublicReadAccessClassOptions(playerId)));
            return items.TryGetValue(Key, out var item) ? PublicProfile.FromJson(item.Value.GetAs<string>()) : null;
        }

        // ---- amigos
        public static async Task RefreshFriendsAsync()
        {
            // Sin eventos en vivo: la lista se pide al abrir la pantalla.
            await FriendsService.Instance.InitializeAsync(new InitializeOptions().WithEvents(false).WithMemberPresence(false));
            await FriendsService.Instance.ForceRelationshipsRefreshAsync();
        }

        public static IReadOnlyList<Relationship> Friends => FriendsService.Instance.Friends;
        public static IReadOnlyList<Relationship> Incoming => FriendsService.Instance.IncomingFriendRequests;
        public static IReadOnlyList<Relationship> Outgoing => FriendsService.Instance.OutgoingFriendRequests;

        /// <summary>Pide amistad; si el otro ya la había pedido, queda aceptada.</summary>
        public static Task AddFriendAsync(string playerId) => FriendsService.Instance.AddFriendAsync(playerId);

        public static Task RemoveFriendAsync(string playerId) => FriendsService.Instance.DeleteFriendAsync(playerId);
    }
}
