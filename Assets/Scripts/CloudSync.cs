using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Mantiene los datos del jugador (<see cref="CloudData"/>) en Unity Cloud Save, en su espacio privado.
    /// Sin sesión no hace nada: todo queda en el dispositivo y se sube al iniciar sesión.
    /// </summary>
    public static class CloudSync
    {
        const string CloudKey = "progress";
        const string OwnerKey = "cloud_owner";  // cuenta a la que pertenecen los datos del dispositivo
        const string BaseKey = "cloud_base";    // lo último que dispositivo y nube tenían en común
        const string StashKey = "cloud_stash_"; // datos apartados de otra cuenta usada en este dispositivo
        const string StashBaseKey = "cloud_stash_base_";

        /// <summary>Llegaron datos de la nube y cambiaron los del dispositivo.</summary>
        public static event Action Changed;

        static Task running = Task.CompletedTask;

        /// <summary>Detiene la sincronización mientras se elimina la cuenta.</summary>
        public static bool Paused;
        public static Task Running => running;

        /// <summary>Olvida lo sincronizado de una cuenta eliminada.</summary>
        public static void Forget(string player)
        {
            PlayerPrefs.DeleteKey(OwnerKey);
            PlayerPrefs.DeleteKey(BaseKey);
            PlayerPrefs.DeleteKey(StashKey + player);
            PlayerPrefs.DeleteKey(StashBaseKey + player);
            PlayerPrefs.Save();
        }

        // Play en el editor sin recargar el dominio: empezar de cero.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            running = Task.CompletedTask;
            Paused = false;
        }

        public static string Owner => PlayerPrefs.GetString(OwnerKey, "");

        /// <summary>
        /// Los datos del dispositivo ya están unidos a la cuenta con sesión iniciada: desde aquí, lo que se
        /// gane en el dispositivo se suma al saldo de la nube en vez de competir con él.
        /// </summary>
        public static bool Linked => Account.IsSignedIn && Owner == AuthenticationService.Instance.PlayerId;

        /// <summary>Hay algo en el dispositivo que la nube todavía no tiene.</summary>
        public static bool NeedsPush
            => !Paused && Account.IsSignedIn && (Owner != AuthenticationService.Instance.PlayerId
                                      || !CloudData.Same(CloudData.Read(), Stored(BaseKey)));

        /// <summary>Sincroniza en los dos sentidos. Si ya hay una en curso, devuelve esa.</summary>
        public static Task SyncAsync()
        {
            if (Paused) return Task.CompletedTask;
            if (!running.IsCompleted) return running;
            return running = Run();
        }

        /// <summary>Sube lo que hay ahora, aunque haya una sincronización empezada antes del último cambio.</summary>
        public static async Task PushAsync()
        {
            try { await running; }
            catch (Exception) { } // ese error ya lo recibió quien la pidió
            await SyncAsync();
        }

        static async Task Run()
        {
            if (!Account.IsSignedIn) return;
            string player = AuthenticationService.Instance.PlayerId;
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });
            var cloud = new Dictionary<string, string>();
            if (items.TryGetValue(CloudKey, out var item))
            {
                // Si no se entiende (p. ej. la guardó una versión más nueva) no se pisa.
                cloud = CloudData.FromJson(item.Value.GetAs<string>())
                        ?? throw new InvalidOperationException("Los datos de la nube no se pueden leer");
            }
            if (!Account.IsSignedIn || AuthenticationService.Instance.PlayerId != player) return;

            // De aquí a la subida no hay esperas: la partida no puede cambiar nada a medias.
            var local = CloudData.Read();
            var old = Stored(BaseKey);
            string owner = Owner;
            if (owner != "" && owner != player)
            {
                // Los datos del dispositivo son de otra cuenta: se apartan y no se mezclan con esta.
                PlayerPrefs.SetString(StashKey + owner, CloudData.ToJson(local));
                PlayerPrefs.SetString(StashBaseKey + owner, CloudData.ToJson(old));
                local = Stored(StashKey + player);
                old = Stored(StashBaseKey + player);
            }

            var merged = CloudData.Merge(old, local, cloud);
            bool changed = CloudData.Write(merged);
            PlayerPrefs.SetString(OwnerKey, player);
            // Hasta que la subida termine, lo común es lo que la nube ya tenía.
            PlayerPrefs.SetString(BaseKey, CloudData.ToJson(cloud));
            PlayerPrefs.Save();
            if (changed) Changed?.Invoke();

            if (CloudData.Same(merged, cloud)) return;
            await CloudSaveService.Instance.Data.Player.SaveAsync(
                new Dictionary<string, object> { { CloudKey, CloudData.ToJson(merged) } });
            if (Owner != player) return;
            PlayerPrefs.SetString(BaseKey, CloudData.ToJson(merged));
            PlayerPrefs.Save();
        }

        static Dictionary<string, string> Stored(string key)
            => CloudData.FromJson(PlayerPrefs.GetString(key, "")) ?? new Dictionary<string, string>();
    }
}
