using System;
using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Gemas: se ganan al terminar partidas (1 por nivel: Muy fácil 1 … Imposible 6), se compran en bolsas
    /// y se gastan en desbloquear juegos. Se guardan en PlayerPrefs.
    /// </summary>
    public static class Gems
    {
        const string BalanceKey = "gems_balance";
        const string UnlockPrefix = "game_unlocked_";

        /// <summary>Gemas por cada posición del juego: el 2.º del selector cuesta 10, el 3.º 20, el 4.º 30…</summary>
        public const int PricePerPosition = 10;

        /// <summary>Se dispara cuando cambia el saldo o se desbloquea un juego.</summary>
        public static event Action Changed;

        public static int Balance => PlayerPrefs.GetInt(BalanceKey, 0);

        /// <summary>Gemas por ganar una partida: Muy fácil 1, Fácil 2, … Imposible 6.</summary>
        public static int RewardFor(Difficulty d) => (int)d + 1;

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(BalanceKey, Balance + amount);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Resta gemas si alcanzan; false (sin cambios) si no.</summary>
        public static bool TrySpend(int amount)
        {
            if (amount < 0 || Balance < amount) return false;
            PlayerPrefs.SetInt(BalanceKey, Balance - amount);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        // ---------- Juegos ----------

        /// <summary>Precio en gemas del juego en la posición 'index' del selector; Clásico, Murdoku, Kakuro, Meowdoku y KenKen son gratis.</summary>
        public static int PriceOf(int index) => index <= 0 || IsFree(index) ? 0 : index * PricePerPosition;

        static bool IsFree(int index) => index < GameVariants.All.Length
            && Array.IndexOf(new[] { "murdoku", "kakuro", "meowdoku", "kenken" }, GameVariants.All[index].Id) >= 0;

        public static bool IsUnlocked(int index)
            => index == 0 || (index > 0 && index < GameVariants.All.Length
                              && (IsFree(index) || PlayerPrefs.GetInt(UnlockPrefix + GameVariants.All[index].Id, 0) == 1));

        public enum UnlockResult { Unlocked, AlreadyUnlocked, NotEnoughGems, NotAvailable }

        /// <summary>Paga el precio y desbloquea el juego. Solo se pueden comprar juegos ya disponibles (no «PRONTO»).</summary>
        public static UnlockResult TryUnlock(int index)
        {
            if (index < 0 || index >= GameVariants.All.Length || !GameVariants.All[index].Enabled) return UnlockResult.NotAvailable;
            if (IsUnlocked(index)) return UnlockResult.AlreadyUnlocked;
            if (!TrySpend(PriceOf(index))) return UnlockResult.NotEnoughGems;
            PlayerPrefs.SetInt(UnlockPrefix + GameVariants.All[index].Id, 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return UnlockResult.Unlocked;
        }

        /// <summary>Solo para tests: borra saldo y desbloqueos.</summary>
        internal static void ResetAll()
        {
            PlayerPrefs.DeleteKey(BalanceKey);
            foreach (var v in GameVariants.All) PlayerPrefs.DeleteKey(UnlockPrefix + v.Id);
            Changed?.Invoke();
        }
    }
}
