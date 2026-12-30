using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>Which 3D template a garment uses.</summary>
    public enum GarmentKind { TShirt, LongSleeve, Shorts }

    [Serializable]
    public class GarmentItem
    {
        public string id;
        public string displayName;
        public GarmentKind kind;
        public Texture2D albedo;
        public string color;
        public string material;
        public string size;
        public int washTemp = 40;

        /// <summary>0 = body, 1 = shorts, 2 = top. Later: 3 = jacket.</summary>
        public int Layer => kind == GarmentKind.Shorts ? 1 : 2;
    }

    /// <summary>The list of garments the app knows. Filled from Assets/Garments by the Smart Wardrobe menu.</summary>
    public class GarmentCatalogue : ScriptableObject
    {
        public List<GarmentItem> items = new List<GarmentItem>();

        public GarmentItem Find(string id) => items.Find(g => g.id == id);
    }
}
