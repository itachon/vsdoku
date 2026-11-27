using System;
using System.Collections.Generic;
using UnityEngine;

namespace VSDoku
{
    [Serializable]
    public class TimeRecord
    {
        public float seconds;
        public long dateTicks; // fecha local (DateTime.Ticks)
    }

    [Serializable]
    class TimeList
    {
        public List<TimeRecord> items = new List<TimeRecord>();
    }

    /// <summary>Guarda los tiempos de partida por nivel de dificultad (PlayerPrefs, JSON).</summary>
    public static class TimeStore
    {
        const int MaxPerLevel = 100;

        static string Key(Difficulty d) { return "times_" + (int)d; }

        // Devuelve la lista ordenada de menor a mayor tiempo.
        public static List<TimeRecord> Load(Difficulty d)
        {
            string json = PlayerPrefs.GetString(Key(d), "");
            if (string.IsNullOrEmpty(json)) return new List<TimeRecord>();
            try
            {
                var list = JsonUtility.FromJson<TimeList>(json);
                if (list == null || list.items == null) return new List<TimeRecord>();
                list.items.Sort((a, b) => a.seconds.CompareTo(b.seconds));
                return list.items;
            }
            catch (Exception)
            {
                return new List<TimeRecord>();
            }
        }

        // Guarda un tiempo y devuelve true si es el mejor del nivel.
        public static bool Add(Difficulty d, float seconds)
        {
            var items = Load(d);
            bool isBest = items.Count == 0 || seconds < items[0].seconds;
            items.Add(new TimeRecord { seconds = seconds, dateTicks = DateTime.Now.Ticks });
            items.Sort((a, b) => a.seconds.CompareTo(b.seconds));
            if (items.Count > MaxPerLevel) items.RemoveRange(MaxPerLevel, items.Count - MaxPerLevel);
            PlayerPrefs.SetString(Key(d), JsonUtility.ToJson(new TimeList { items = items }));
            PlayerPrefs.Save();
            return isBest;
        }

        public static void Clear(Difficulty d)
        {
            PlayerPrefs.DeleteKey(Key(d));
            PlayerPrefs.Save();
        }

        public static string Format(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            int h = total / 3600, m = total % 3600 / 60, s = total % 60;
            return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s)
                         : string.Format("{0:00}:{1:00}", m, s);
        }
    }
}
