using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>A row of buttons of which one is chosen.</summary>
    public class ChoiceRow : MonoBehaviour
    {
        public string[] values;
        public Button[] buttons;
        public Image[] boxes;
        public Text[] labels;

        public string Value { get; private set; }

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                string v = values[i];
                buttons[i].onClick.AddListener(() => Choose(v));
            }
        }

        public void Choose(string value)
        {
            Value = value;
            for (int i = 0; i < values.Length; i++)
            {
                bool on = values[i] == value;
                boxes[i].color = on ? AppColours.ChipOn : AppColours.Card;
                labels[i].color = on ? AppColours.Paper : AppColours.InkSoft;
            }
        }
    }
}
