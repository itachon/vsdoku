using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace VSDoku
{
    /// <summary>Producto de la tienda: id (el mismo en Google Play Console), tipo, gemas que da y precio de referencia.</summary>
    public class StoreItem
    {
        public string Id;
        public ProductType Type;
        public int Gems;           // 0 = no da gemas (quitar anuncios)
        public string FallbackPrice; // se muestra si la tienda aún no devolvió el precio local
    }

    /// <summary>
    /// Compras reales con Unity IAP 5 (Google Play Billing): bolsas de gemas (consumibles) y quitar anuncios (no consumible).
    /// Flujo: PurchaseProduct → OnPurchasePending → dar contenido y guardarlo → ConfirmPurchase.
    /// </summary>
    public static class Store
    {
        public const string RemoveAdsId = "remove_ads";
        const string NoAdsKey = "no_ads";
        const string GrantedKey = "iap_granted"; // transacciones ya entregadas, para no dar gemas dos veces

        public static readonly StoreItem[] Items =
        {
            new StoreItem { Id = "gems_100",  Type = ProductType.Consumable,    Gems = 100,  FallbackPrice = "US$1,00" },
            new StoreItem { Id = "gems_200",  Type = ProductType.Consumable,    Gems = 200,  FallbackPrice = "US$1,50" },
            new StoreItem { Id = "gems_500",  Type = ProductType.Consumable,    Gems = 500,  FallbackPrice = "US$3,00" },
            new StoreItem { Id = "gems_1000", Type = ProductType.Consumable,    Gems = 1000, FallbackPrice = "US$5,00" },
            new StoreItem { Id = RemoveAdsId, Type = ProductType.NonConsumable, Gems = 0,    FallbackPrice = "US$5,00" },
        };

        /// <summary>Cambió algo que la UI muestra (precios cargados, compra hecha, sin anuncios).</summary>
        public static event Action Changed;
        /// <summary>Mensaje para el jugador (compra hecha, cancelada, error).</summary>
        public static event Action<string> Message;
        /// <summary>Se acaba de entregar una compra: hay que subirla a la nube.</summary>
        public static event Action Purchased;

        public static bool NoAds => PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
        public static bool Ready => store != null && productsLoaded;

        static StoreController store;
        static bool initStarted, productsLoaded;

        // Play en el editor sin recargar el dominio: empezar de cero.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            store = null;
            initStarted = productsLoaded = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Init()
        {
            if (initStarted) return;
            initStarted = true;
            store = UnityIAPServices.StoreController();

            // Todos los eventos antes de Connect: las compras pendientes de la sesión anterior llegan al conectar.
            store.OnStoreConnected += () => { };
            store.OnStoreDisconnected += d => Debug.LogWarning("Tienda desconectada: " + d.Message);
            store.OnProductsFetched += OnProductsFetched;
            store.OnProductsFetchFailed += f => Debug.LogWarning("No se cargaron productos: " + f.FailureReason);
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += f => Debug.LogWarning("No se cargaron compras: " + f.Message);
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += OnPurchaseFailed;
            store.OnPurchaseDeferred += _ => Message?.Invoke("Compra pendiente de aprobación");

            try
            {
                await store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo conectar con la tienda: " + e.Message);
                return;
            }

            var defs = new List<ProductDefinition>();
            foreach (var it in Items) defs.Add(new ProductDefinition(it.Id, it.Type));
            store.FetchProducts(defs);
        }

        static void OnProductsFetched(List<Product> products)
        {
            productsLoaded = true;
            Changed?.Invoke();
            store.FetchPurchases(); // recupera «quitar anuncios» (reinstalación) y compras sin confirmar
        }

        static void OnPurchasesFetched(Orders orders)
        {
            // Los no consumibles confirmados vuelven aquí en cada arranque: así se restaura «sin anuncios».
            foreach (var o in orders.ConfirmedOrders)
                foreach (var item in o.CartOrdered.Items())
                    if (item.Product.definition.id == RemoveAdsId) SetNoAds();
        }

        /// <summary>Precio local que devuelve Google; el de referencia mientras no haya cargado.</summary>
        public static string PriceOf(StoreItem it)
        {
            var p = store?.GetProductById(it.Id);
            var s = p?.metadata?.localizedPriceString;
            return string.IsNullOrEmpty(s) ? it.FallbackPrice : s;
        }

        public static void Buy(StoreItem it)
        {
            if (it.Id == RemoveAdsId && NoAds) { Message?.Invoke("Ya no tienes anuncios"); return; }
            var p = store?.GetProductById(it.Id);
            if (p == null || !p.availableToPurchase)
            {
                Message?.Invoke("La tienda no está disponible ahora");
                return;
            }
            store.PurchaseProduct(p);
        }

        static void OnPurchasePending(PendingOrder order)
        {
            string tx = order.Info.TransactionID;
            foreach (var cartItem in order.CartOrdered.Items())
            {
                var it = Find(cartItem.Product.definition.id);
                if (it == null) continue;
                if (it.Id == RemoveAdsId) SetNoAds();
                // Una misma compra puede llegar dos veces (p. ej. si la app se cerró antes de confirmar).
                else if (!AlreadyGranted(tx)) Gems.Add(it.Gems * Mathf.Max(1, cartItem.Quantity));
            }
            MarkGranted(tx);
            Purchased?.Invoke();
            store.ConfirmPurchase(order);
        }

        static void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed)
            {
                Debug.LogWarning("Confirmación fallida: " + failed.FailureReason + " " + failed.Details);
                return;
            }
            foreach (var cartItem in order.CartOrdered.Items())
            {
                var it = Find(cartItem.Product.definition.id);
                if (it != null) Message?.Invoke(it.Id == RemoveAdsId ? "¡Listo! Ya no verás anuncios" : "+" + it.Gems + " gemas");
            }
            Changed?.Invoke();
        }

        static void OnPurchaseFailed(FailedOrder order)
        {
            if (order.FailureReason == PurchaseFailureReason.UserCancelled) return;
            Message?.Invoke("No se pudo completar la compra");
            Debug.LogWarning("Compra fallida: " + order.FailureReason + " " + order.Details);
        }

        static StoreItem Find(string id)
        {
            foreach (var it in Items) if (it.Id == id) return it;
            return null;
        }

        static void SetNoAds()
        {
            if (NoAds) return;
            PlayerPrefs.SetInt(NoAdsKey, 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        static bool AlreadyGranted(string tx)
            => !string.IsNullOrEmpty(tx) && ("|" + PlayerPrefs.GetString(GrantedKey, "") + "|").Contains("|" + tx + "|");

        static void MarkGranted(string tx)
        {
            if (string.IsNullOrEmpty(tx) || AlreadyGranted(tx)) return;
            var list = PlayerPrefs.GetString(GrantedKey, "");
            list = string.IsNullOrEmpty(list) ? tx : list + "|" + tx;
            if (list.Length > 8000) list = list.Substring(list.IndexOf('|', list.Length - 8000) + 1); // solo las últimas
            PlayerPrefs.SetString(GrantedKey, list);
            PlayerPrefs.Save();
        }
    }
}
