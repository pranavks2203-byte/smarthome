using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>Tells the frosted panels how big the screen is, so the blur behind them lines up with the background.</summary>
    [ExecuteAlways]
    public class FrostedScreen : MonoBehaviour
    {
        public Material panelMaterial;
        static readonly int ScreenSize = Shader.PropertyToID("_ScreenSize");
        Vector2 last;

        void OnEnable() => last = Vector2.zero;

        void LateUpdate()
        {
            if (panelMaterial == null) return;
            var size = ((RectTransform)transform).rect.size;
            if (size == last || size.x < 1f || size.y < 1f) return;
            last = size;
            panelMaterial.SetVector(ScreenSize, new Vector4(size.x, size.y, 0f, 0f));
        }
    }
}
