using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// Where every garment is right now: Closet, Wearing, Basket or Washer.
    /// One shared list for the app and (later) the VR room: whoever changes a status calls Set,
    /// and everything that shows it listens to Changed. It is kept between runs.
    /// </summary>
    public static class WardrobeState
    {
        public const string Closet = "Closet", Wearing = "Wearing", Basket = "Basket", Washer = "Washer";

        /// <summary>Garment ID, new status.</summary>
        public static event Action<string, string> Changed;

        [Serializable] class Entry { public string id; public string status; }
        [Serializable] class Saved { public List<Entry> garments = new List<Entry>(); }

        static Dictionary<string, string> status;
        static string FilePath => Path.Combine(Application.persistentDataPath, "wardrobe_status.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void FreshStart() { Changed = null; status = null; }

        static void Load()
        {
            if (status != null) return;
            status = new Dictionary<string, string>();
            try
            {
                if (!File.Exists(FilePath)) return;
                var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(FilePath));
                if (saved != null) foreach (var e in saved.garments) status[e.id] = e.status;
            }
            catch (Exception e) { Debug.LogWarning("[Smart Wardrobe] Could not read the saved statuses: " + e.Message); }
        }

        public static string Get(string id)
        {
            Load();
            return status.TryGetValue(id, out var s) ? s : Closet;
        }

        public static bool Away(string id)
        {
            string s = Get(id);
            return s == Basket || s == Washer;
        }

        public static void Set(string id, string newStatus)
        {
            Load();
            if (Get(id) == newStatus) return;
            status[id] = newStatus;
            Save();
            WardrobeHistory.Add(id, newStatus);
            Changed?.Invoke(id, newStatus);
        }

        static void Save()
        {
            try
            {
                var saved = new Saved();
                foreach (var p in status) saved.garments.Add(new Entry { id = p.Key, status = p.Value });
                File.WriteAllText(FilePath, JsonUtility.ToJson(saved, true));
            }
            catch (Exception e) { Debug.LogWarning("[Smart Wardrobe] Could not save the statuses: " + e.Message); }
        }
    }
}
