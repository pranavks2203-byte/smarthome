using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>All colours of the app in one place (approved white design).</summary>
    public static class AppColours
    {
        static Color C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        public static readonly Color Ink = C(21, 26, 32);              // main text, active buttons
        public static readonly Color InkSoft = C(38, 48, 59);          // secondary text
        public static readonly Color Paper = C(238, 242, 246);         // text on dark
        public static readonly Color PaperSoft = C(188, 199, 211);     // secondary text on dark
        public static readonly Color Light = C(231, 235, 240);         // light buttons on dark
        public static readonly Color BannerLeft = C(21, 26, 32);
        public static readonly Color BannerRight = C(43, 53, 65);
        public static readonly Color ChipOn = C(21, 26, 32);
        public static readonly Color White = C(255, 255, 255);
        public static readonly Color Card = C(236, 240, 244);          // light grey shapes on the white background

        public static readonly Color TileTop = C(251, 252, 253);
        public static readonly Color TileBottom = C(251, 252, 253);
        public static readonly Color WearingTop = C(238, 219, 176);
        public static readonly Color WearingBottom = C(238, 219, 176);

        public static readonly Color DotWearing = C(138, 90, 12);
        public static readonly Color DotCloset = C(27, 103, 70);
        public static readonly Color DotBasket = C(60, 72, 86);

        // calendar on the Info page
        public static readonly Color DayEmpty = C(220, 226, 233);
        public static readonly Color DayWorn = C(214, 160, 66);
        public static readonly Color DayWashed = C(52, 78, 106);

        /// <summary>Laid over the mannequin side, which is a little darker than the white side.</summary>
        public static readonly Color LeftSide = new Color(0.588f, 0.655f, 0.722f, 0.43f);

        // see-through darks; Unity mixes these in linear light, so the numbers are higher than in the mockup
        public static readonly Color VeilBasket = new Color(0.055f, 0.075f, 0.098f, 0.72f);
        public static readonly Color VeilWasher = new Color(0.055f, 0.075f, 0.098f, 0.90f);
        public static readonly Color Groove = new Color(0.12f, 0.16f, 0.21f, 0.20f);   // behind tabs and chips
        public static readonly Color Edge = new Color(1f, 1f, 1f, 0.85f);     // light rim of a panel
        public static readonly Color Line = new Color(0.17f, 0.21f, 0.26f, 0.45f);     // thin outlines
        public static readonly Color Shade = new Color(0.10f, 0.14f, 0.19f, 0.16f);    // shadows
    }
}
