using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>Two-colour blend on any interface picture, left to right or top to bottom.</summary>
    [RequireComponent(typeof(Graphic))]
    public class ColourBlend : BaseMeshEffect
    {
        [SerializeField] Color from = Color.white;
        [SerializeField] Color to = Color.white;
        [SerializeField] bool vertical = true;

        public void Set(Color a, Color b, bool topToBottom = true)
        {
            from = a; to = b; vertical = topToBottom;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var r = graphic.rectTransform.rect;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = vertical ? 1f - Mathf.InverseLerp(r.yMin, r.yMax, v.position.y)
                                   : Mathf.InverseLerp(r.xMin, r.xMax, v.position.x);
                v.color = (Color)v.color * Color.Lerp(from, to, t);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
