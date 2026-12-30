using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>Short message at the bottom of the screen that fades away.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Toast : MonoBehaviour
    {
        public Text label;
        public float seconds = 2.4f;
        CanvasGroup group;
        float until = -1f;

        void Awake() { group = GetComponent<CanvasGroup>(); group.alpha = 0f; }

        public void Show(string message, float howLong = 0f)
        {
            label.text = message;
            var box = (RectTransform)transform;                          // long messages get a taller box
            box.sizeDelta = new Vector2(box.sizeDelta.x, Mathf.Max(50f, label.preferredHeight + 26f));
            until = Time.unscaledTime + (howLong > 0f ? howLong : seconds);
        }

        void Update() => group.alpha = Mathf.MoveTowards(group.alpha, Time.unscaledTime < until ? 1f : 0f, Time.unscaledDeltaTime * 5f);
    }
}
