using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace VSDoku
{
    /// <summary>
    /// Los datos del jugador que viajan a la nube: qué claves de PlayerPrefs son, cómo se leen y escriben,
    /// y cómo se combinan dos versiones. Una foto es un diccionario clave → valor con su tipo
    /// («i:5», «f:12.5», «s:texto»); una clave ausente es un dato que no existe.
    /// Todo lo que se guarde sobre el jugador debe estar en <see cref="Keys"/>.
    /// </summary>
    public static class CloudData
    {
        public enum Kind { Int, Float, Text }

        const string Gold = "gems_balance", LevelKey = "level_number", XpKey = "level_xp";

        static Dictionary<string, Kind> keys;

        public static IReadOnlyDictionary<string, Kind> Keys => keys ?? (keys = Build());

        static Dictionary<string, Kind> Build()
        {
            var k = new Dictionary<string, Kind>
            {
                { Gold, Kind.Int }, { LevelKey, Kind.Int }, { XpKey, Kind.Int },
                { "no_ads", Kind.Int }, { "iap_granted", Kind.Text }, { "vsdoku_first_ad_seen", Kind.Int },
                { "theme_id", Kind.Text }, { "punish_mask", Kind.Int }, { "meow_auto", Kind.Int },
                { "profile_data", Kind.Text }, { "profile_avatar", Kind.Text }, { "saved_game", Kind.Text },
            };
            foreach (var v in GameVariants.All) k["game_unlocked_" + v.Id] = Kind.Int;
            for (int d = 0; d < DifficultyInfo.Count; d++)
            {
                foreach (var game in TimeStore.Games) k[TimeStore.Key(game, (Difficulty)d)] = Kind.Text;
                k["meow_save_" + d] = Kind.Text;
                k["meow_best_" + d] = Kind.Float;
                foreach (var game in new[] { "kakuro", "kenken" })
                {
                    k[game + "_save_" + d] = Kind.Text;
                    k[game + "_best_" + d] = Kind.Float;
                }
                for (int v = 0; v < MurdokuPuzzle.Variations; v++) k["murdoku2_" + d + "_" + v] = Kind.Text;
            }
            return k;
        }

        // ---------------- dispositivo ----------------

        public static Dictionary<string, string> Read()
        {
            var snapshot = new Dictionary<string, string>();
            foreach (var pair in Keys)
            {
                if (!PlayerPrefs.HasKey(pair.Key)) continue;
                snapshot[pair.Key] = pair.Value == Kind.Int ? Int(PlayerPrefs.GetInt(pair.Key))
                    : pair.Value == Kind.Float ? "f:" + PlayerPrefs.GetFloat(pair.Key).ToString("R", CultureInfo.InvariantCulture)
                    : "s:" + PlayerPrefs.GetString(pair.Key);
            }
            return snapshot;
        }

        /// <summary>Deja el dispositivo igual que la foto. Devuelve true si algo cambió.</summary>
        public static bool Write(Dictionary<string, string> snapshot)
        {
            var current = Read();
            bool changed = false;
            foreach (var pair in Keys)
            {
                string now = Get(current, pair.Key), wanted = Get(snapshot, pair.Key);
                if (now == wanted) continue;
                changed = true;
                if (wanted == null) PlayerPrefs.DeleteKey(pair.Key);
                else if (pair.Value == Kind.Int) PlayerPrefs.SetInt(pair.Key, (int)Number(wanted));
                else if (pair.Value == Kind.Float) PlayerPrefs.SetFloat(pair.Key, (float)Number(wanted));
                else PlayerPrefs.SetString(pair.Key, wanted.Substring(2));
            }
            if (changed) PlayerPrefs.Save();
            return changed;
        }

        // ---------------- texto ----------------

        [Serializable] class Entry { public string k, v; }
        [Serializable] class File { public int version; public List<Entry> items; }
        const int Version = 1;

        public static string ToJson(Dictionary<string, string> snapshot)
            => JsonUtility.ToJson(new File
            {
                version = Version,
                items = snapshot.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new Entry { k = p.Key, v = p.Value }).ToList()
            });

        /// <summary>Null si el texto no es una foto que esta versión entienda.</summary>
        public static Dictionary<string, string> FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            File file;
            try { file = JsonUtility.FromJson<File>(json); }
            catch (ArgumentException) { return null; }
            if (file == null || file.version != Version || file.items == null) return null;
            var snapshot = new Dictionary<string, string>();
            foreach (var e in file.items)
                if (e != null && !string.IsNullOrEmpty(e.k) && e.v != null && e.v.Length >= 2) snapshot[e.k] = e.v;
            return snapshot;
        }

        public static bool Same(Dictionary<string, string> a, Dictionary<string, string> b)
            => a.Count == b.Count && a.All(p => Get(b, p.Key) == p.Value);

        // ---------------- combinar ----------------

        /// <summary>
        /// Combina el dispositivo y la nube partiendo de lo último que ambos tenían (<paramref name="old"/>):
        /// gana el lado que cambió. Si cambiaron los dos, no se pierde progreso.
        /// </summary>
        public static Dictionary<string, string> Merge(Dictionary<string, string> old,
            Dictionary<string, string> local, Dictionary<string, string> cloud)
        {
            var result = new Dictionary<string, string>();
            foreach (var key in local.Keys.Union(cloud.Keys).ToList())
            {
                string l = Get(local, key), c = Get(cloud, key), o = Get(old, key);
                string value = l == c ? l : l == o ? c : c == o ? l : Conflict(key, o, l, c);
                if (value != null) result[key] = value;
            }
            MergeLevel(result, old, local, cloud);
            return result;
        }

        static string Conflict(string key, string old, string local, string cloud)
        {
            if (local == null) return cloud;
            if (cloud == null) return local;
            if (key == Gold)
            {
                // Con punto de partida se suman las ganancias y gastos de cada lado; sin él, el saldo mayor.
                if (old == null) return Number(local) >= Number(cloud) ? local : cloud;
                return Int((int)Math.Max(0, Number(cloud) + Number(local) - Number(old)));
            }
            if (key.Contains("_best_")) return Number(local) <= Number(cloud) ? local : cloud;
            if (key.StartsWith("game_unlocked_") || key == "no_ads" || key == "vsdoku_first_ad_seen")
                return Number(local) >= Number(cloud) ? local : cloud;
            if (key.StartsWith("times_")) return MergeTimes(local, cloud);
            if (key.StartsWith("murdoku2_")) return MergeCase(local, cloud);
            if (key == "iap_granted")
                return "s:" + string.Join("|", local.Substring(2).Split('|').Union(cloud.Substring(2).Split('|')).Where(t => t.Length > 0));
            return local; // ajustes, personaje y partidas a medias: lo de este dispositivo
        }

        // Nivel y experiencia van juntos: se toma la pareja más avanzada.
        static void MergeLevel(Dictionary<string, string> result, Dictionary<string, string> old,
            Dictionary<string, string> local, Dictionary<string, string> cloud)
        {
            (string, string) Pair(Dictionary<string, string> s) => (Get(s, LevelKey), Get(s, XpKey));
            var l = Pair(local);
            var c = Pair(cloud);
            var o = Pair(old);
            if (l == c || l == o || c == o) return;
            double level = Number(l.Item1, 1), other = Number(c.Item1, 1);
            var best = level > other || (level == other && Number(l.Item2) >= Number(c.Item2)) ? l : c;
            Put(result, LevelKey, best.Item1);
            Put(result, XpKey, best.Item2);
        }

        [Serializable] class Times { public List<TimeRecord> items = new List<TimeRecord>(); }

        static string MergeTimes(string local, string cloud)
        {
            var all = Parse<Times>(local).items.Concat(Parse<Times>(cloud).items)
                .GroupBy(t => (t.dateTicks, t.seconds)).Select(g => g.First())
                .OrderBy(t => t.seconds).Take(100).ToList();
            return "s:" + JsonUtility.ToJson(new Times { items = all });
        }

        [Serializable] class Case { public bool solved; public float best; }

        // Un caso resuelto en cualquiera de los dos lados sigue resuelto, con su mejor tiempo.
        static string MergeCase(string local, string cloud)
        {
            Case l = Parse<Case>(local), c = Parse<Case>(cloud);
            if (l.solved != c.solved) return l.solved ? local : cloud;
            if (l.solved && c.best > 0 && c.best < l.best) return cloud;
            return local;
        }

        static T Parse<T>(string value) where T : class, new()
        {
            try { return JsonUtility.FromJson<T>(value.Substring(2)) ?? new T(); }
            catch (ArgumentException) { return new T(); }
        }

        static string Get(Dictionary<string, string> s, string key) => s.TryGetValue(key, out var v) ? v : null;

        static void Put(Dictionary<string, string> s, string key, string value)
        {
            if (value == null) s.Remove(key);
            else s[key] = value;
        }

        static string Int(int n) => "i:" + n.ToString(CultureInfo.InvariantCulture);

        static double Number(string value, double missing = 0)
            => value != null && double.TryParse(value.Substring(2), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : missing;
    }
}
