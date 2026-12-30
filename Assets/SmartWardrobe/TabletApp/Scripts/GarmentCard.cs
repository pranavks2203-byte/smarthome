using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>One garment in the list: picture, name and where it is.</summary>
    public class GarmentCard : MonoBehaviour
    {
        public Button button;
        public ColourBlend tile;
        public RawImage picture;
        public Image veil;
        public Image veilIcon;
        public Image ring;
        public Text title;
        public Image dot;
        public Text status;
        public Sprite basketIcon;
        public Sprite washerIcon;

        /// <summary>Long names get slightly smaller letters; what still doesn't fit is cut: "Black long-sleeve gra..."</summary>
        static string Shorten(Text field, string name)
        {
            float room = field.rectTransform.rect.width;
            field.text = name;
            field.fontSize = 14;
            while (field.fontSize > 12 && field.preferredWidth > room) field.fontSize--;
            for (int n = name.Length - 1; n > 3 && field.preferredWidth > room; n--) field.text = name.Substring(0, n).TrimEnd() + "...";
            return field.text;
        }

        public void Show(GarmentItem item, string where, bool onMannequin)
        {
            title.text = Shorten(title, item.displayName);
            bool wearing = where == WardrobeState.Wearing, basket = where == WardrobeState.Basket, washer = where == WardrobeState.Washer;

            // soft ochre behind what you are wearing
            if (wearing) tile.Set(AppColours.WearingTop, AppColours.WearingBottom);
            else tile.Set(AppColours.TileTop, AppColours.TileBottom);

            // dark layer over what you can't wear now; the washer's is darker than the basket's
            veil.gameObject.SetActive(basket || washer);
            veil.color = washer ? AppColours.VeilWasher : AppColours.VeilBasket;
            veilIcon.sprite = washer ? washerIcon : basketIcon;

            ring.color = onMannequin ? AppColours.Ink : Color.clear;

            dot.color = wearing ? AppColours.DotWearing : washer ? AppColours.Ink : basket ? AppColours.DotBasket : AppColours.DotCloset;
            status.text = wearing ? "Wearing" : washer ? "In washer" : basket ? "In basket" : "In closet";
        }
    }
}
