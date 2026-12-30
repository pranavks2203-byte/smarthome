using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>
    /// The window on the screen that shows the mannequin live. Drag on it to turn him.
    /// Works with a mouse, a finger or a VR pointer.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class StageView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public MannequinStage stage;
        [Tooltip("Degrees he turns when you drag across the whole window")]
        public float degreesPerWidth = 220f;
        [Tooltip("Picture height in pixels")]
        public int pictureHeight = 1400;

        RawImage image;
        RenderTexture picture;
        float lastX, spin;
        bool dragging;

        RectTransform Rect => (RectTransform)transform;

        void OnEnable()
        {
            image = GetComponent<RawImage>();
            MakePicture();
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && image != null) MakePicture();
        }

        void MakePicture()
        {
            if (stage == null || stage.stageCamera == null) return;
            var size = Rect.rect.size;
            if (size.x < 2f || size.y < 2f) return;
            int h = Mathf.Clamp(pictureHeight, 256, 2048);
            int w = Mathf.Clamp(Mathf.RoundToInt(h * size.x / size.y), 64, 2048);
            if (picture != null && picture.width == w && picture.height == h) return;

            Release();
            picture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Mannequin picture",
                antiAliasing = 4
            };
            picture.Create();
            stage.stageCamera.targetTexture = picture;
            stage.stageCamera.enabled = true;
            image.texture = picture;
            image.color = Color.white;
        }

        void OnDisable() => Release();

        void Release()
        {
            if (picture == null) return;
            if (stage != null && stage.stageCamera != null)
            {
                stage.stageCamera.enabled = false;
                stage.stageCamera.targetTexture = null;
            }
            if (image != null) image.texture = null;
            picture.Release();
            Destroy(picture);
            picture = null;
        }

        bool LocalX(PointerEventData e, out float x)
        {
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.pressEventCamera, out var p);
            x = p.x;
            return ok;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            dragging = LocalX(e, out lastX);
            spin = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || stage == null || !LocalX(e, out float x)) return;
            float degrees = -(x - lastX) / Mathf.Max(1f, Rect.rect.width) * degreesPerWidth;
            lastX = x;
            stage.TurnBy(degrees);
            spin = Mathf.Lerp(spin, degrees / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
        }

        public void OnEndDrag(PointerEventData e) => dragging = false;

        void Update()
        {
            if (dragging)
            {
                spin = Mathf.MoveTowards(spin, 0f, 900f * Time.unscaledDeltaTime); // holding still stops the spin
                return;
            }
            if (stage == null || Mathf.Abs(spin) < 1f) return;
            stage.TurnBy(spin * Time.unscaledDeltaTime);
            spin *= Mathf.Exp(-4f * Time.unscaledDeltaTime);   // glides to a stop
        }
    }
}
