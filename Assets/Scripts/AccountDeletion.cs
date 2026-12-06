using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.CloudSave;
using Unity.Services.Friends;
using UnityEngine;
using PlayerData = Unity.Services.CloudSave.Models.Data.Player;

namespace VSDoku
{
    /// <summary>
    /// Elimina la cuenta del jugador en este juego: amistades, datos en la nube (privados y públicos),
    /// la cuenta de Unity Authentication y lo guardado en el dispositivo. Requisito de Google Play.
    /// El orden importa: los datos se borran mientras la sesión todavía existe.
    /// </summary>
    public static class AccountDeletion
    {
        /// <summary>Si falla, lanza la excepción y la cuenta sigue existiendo: se puede reintentar.</summary>
        public static async Task RunAsync()
        {
            if (!Account.IsSignedIn) throw new InvalidOperationException("No hay sesión iniciada");
            string player = AuthenticationService.Instance.PlayerId;
            CloudSync.Paused = true; // que nada vuelva a subir lo que se está borrando
            try
            {
                await Quietly(CloudSync.Running);
                await Quietly(PlayerNetwork.Publishing);

                await PlayerNetwork.RefreshFriendsAsync();
                var friends = FriendsService.Instance;
                var relations = friends.Friends.Concat(friends.IncomingFriendRequests)
                    .Concat(friends.OutgoingFriendRequests).Select(r => r.Id).Distinct().ToList();
                foreach (var id in relations) await friends.DeleteRelationshipAsync(id);

                var data = CloudSaveService.Instance.Data.Player;
                await data.DeleteAllAsync(new PlayerData.DeleteAllOptions());
                await data.DeleteAllAsync(new PlayerData.DeleteAllOptions(new PlayerData.PublicWriteAccessClassOptions()));

                await AuthenticationService.Instance.DeleteAccountAsync();
                AuthenticationService.Instance.ClearSessionToken();
                PlayerAccountService.Instance.SignOut();
                EraseLocal(player);
            }
            finally { CloudSync.Paused = false; }
        }

        /// <summary>
        /// Borra del dispositivo los datos del jugador. Las compras («quitar anuncios» y las ya entregadas)
        /// pertenecen a la cuenta de Google Play, no a esta, y se conservan.
        /// </summary>
        static void EraseLocal(string player)
        {
            var keep = new Dictionary<string, string>();
            foreach (var pair in CloudData.Read())
                if (pair.Key == "no_ads" || pair.Key == "iap_granted" || pair.Key == "vsdoku_first_ad_seen")
                    keep[pair.Key] = pair.Value;
            CloudData.Write(keep);
            CloudSync.Forget(player);
        }

        static async Task Quietly(Task task)
        {
            try { await task; }
            catch (Exception e) { Debug.LogWarning(e.Message); }
        }
    }
}
