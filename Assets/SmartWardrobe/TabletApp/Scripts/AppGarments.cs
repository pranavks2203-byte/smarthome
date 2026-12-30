using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// Garments made with the app, kept on this device. In the Unity project they also land in Assets/Garments
    /// and join the normal list; then the copy there is used.
    /// </summary>
    public static class AppGarments
    {
        static string Folder => Path.Combine(Application.persistentDataPath, "garments");

        public static GarmentKind KindOf(string id) =>
            id.StartsWith("SH") ? GarmentKind.Shorts : id.StartsWith("LS") ? GarmentKind.LongSleeve : GarmentKind.TShirt;

        public static Texture2D ReadPicture(byte[] file, string name)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name };
            if (!t.LoadImage(file, false)) { UnityEngine.Object.Destroy(t); return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            t.anisoLevel = 4;
            return t;
        }

        public static GarmentItem ToItem(GarmentMaker.Details d, Texture2D texture) => new GarmentItem
        {
            id = d.id, displayName = d.name, kind = KindOf(d.id), albedo = texture,
            color = d.color, material = d.material, size = d.size, washTemp = d.washTemp
        };

        public static void Keep(GarmentMaker.Details d, byte[] texture)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, d.id + ".png"), texture);
            File.WriteAllText(Path.Combine(Folder, d.id + ".json"), JsonUtility.ToJson(d, true));
        }

        /// <summary>All kept garments that are not in `known` yet.</summary>
        public static List<GarmentItem> Load(ICollection<string> known)
        {
            var items = new List<GarmentItem>();
            if (!Directory.Exists(Folder)) return items;
            var files = Directory.GetFiles(Folder, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files)
            {
                try
                {
                    var d = JsonUtility.FromJson<GarmentMaker.Details>(File.ReadAllText(f));
                    if (d == null || string.IsNullOrEmpty(d.id) || known.Contains(d.id)) continue;
                    var t = ReadPicture(File.ReadAllBytes(Path.ChangeExtension(f, ".png")), d.id);
                    if (t != null) items.Add(ToItem(d, t));
                }
                catch (Exception e) { Debug.LogWarning("[Smart Wardrobe] Could not load " + Path.GetFileName(f) + ": " + e.Message); }
            }
            return items;
        }
    }
}
