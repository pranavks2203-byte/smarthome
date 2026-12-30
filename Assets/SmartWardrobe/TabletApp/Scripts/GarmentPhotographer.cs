using System.Collections.Generic;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// Takes the garment pictures for the app from the real 3D garments.
    /// Every garment gets one automatically, including new ones, so no picture files have to be made.
    /// The pictures have a see-through background; show them with the "Stage Image" material.
    /// </summary>
    public class GarmentPhotographer : MonoBehaviour
    {
        [Header("Parts (filled in by the Smart Wardrobe menu)")]
        public Camera photoCamera;
        public GameObject tshirt;
        public GameObject longSleeve;
        public GameObject shorts;

        [Header("Picture")]
        public int pixels = 384;
        [Tooltip("Empty space around the garment (1.08 = 8 %)")]
        public float margin = 1.08f;

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        MaterialPropertyBlock block;

        public Texture GetPicture(GarmentItem item)
        {
            if (item == null || item.albedo == null) return null;
            if (!pictures.TryGetValue(item.id, out var picture) || picture == null)
            {
                picture = Shoot(item);
                pictures[item.id] = picture;
            }
            return picture;
        }

        /// <summary>Call this when a garment's texture has changed.</summary>
        public void Forget(string id)
        {
            if (!pictures.TryGetValue(id, out var picture)) return;
            if (picture != null) Destroy(picture);
            pictures.Remove(id);
        }

        GameObject ModelFor(GarmentKind kind)
        {
            if (kind == GarmentKind.Shorts) return shorts;
            return kind == GarmentKind.LongSleeve ? longSleeve : tshirt;
        }

        Texture2D Shoot(GarmentItem item)
        {
            var model = ModelFor(item.kind);
            tshirt.SetActive(model == tshirt);
            longSleeve.SetActive(model == longSleeve);
            shorts.SetActive(model == shorts);

            if (block == null) block = new MaterialPropertyBlock();
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetTexture(BaseMap, item.albedo);
                r.SetPropertyBlock(block);
                bounds.Encapsulate(r.bounds);
            }

            photoCamera.orthographic = true;
            photoCamera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * margin;
            photoCamera.transform.position = bounds.center + new Vector3(0f, 0f, 3f);
            photoCamera.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var film = RenderTexture.GetTemporary(pixels, pixels, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            photoCamera.targetTexture = film;
            photoCamera.Render();
            photoCamera.targetTexture = null;

            var picture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, true) { name = item.id + " picture", wrapMode = TextureWrapMode.Clamp };
            var before = RenderTexture.active;
            RenderTexture.active = film;
            picture.ReadPixels(new Rect(0, 0, pixels, pixels), 0, 0);
            picture.Apply(true, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(film);
            model.SetActive(false);
            return picture;
        }

        void OnDestroy()
        {
            foreach (var p in pictures.Values) if (p != null) Destroy(p);
            pictures.Clear();
        }
    }
}
