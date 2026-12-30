using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>The 3D figure. Puts garments on him, turns him, and can show one garment without him.</summary>
    public class MannequinStage : MonoBehaviour
    {
        [Header("Parts (filled in by the Smart Wardrobe menu)")]
        public Transform turntable;
        public Camera stageCamera;
        public GameObject body;
        public Transform platform;
        public GameObject tshirt;
        public GameObject longSleeve;
        public GameObject shorts;

        [Header("Turning")]
        [Tooltip("Higher = he follows your finger more tightly")]
        public float follow = 14f;

        [Header("One garment by itself (Info page)")]
        [Tooltip("Seconds until the mannequin has faded away")]
        public float fadeTime = 0.45f;
        [Tooltip("Empty space around the garment (1.15 = 15 %)")]
        public float margin = 1.15f;

        public GarmentItem Top { get; private set; }
        public GarmentItem Bottom { get; private set; }

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int CoreAlpha = Shader.PropertyToID("_CoreAlpha");
        static readonly int EdgeAlpha = Shader.PropertyToID("_EdgeAlpha");
        MaterialPropertyBlock block;
        float targetYaw, yaw;

        int alone;                                      // 0 = the whole figure, otherwise the layer shown by itself
        float fade, shownFade = -1f;                    // 0 = with him, 1 = without him
        Renderer[] bodyParts;
        float coreAlpha, edgeAlpha;
        Vector3 cameraHome, platformHome;
        Quaternion cameraHomeTurn;
        float homeView;
        Vector3 closeCentre;
        float closeView;

        void Awake()
        {
            bodyParts = body.GetComponentsInChildren<Renderer>(true);
            coreAlpha = bodyParts[0].sharedMaterial.GetFloat(CoreAlpha);
            edgeAlpha = bodyParts[0].sharedMaterial.GetFloat(EdgeAlpha);
            var cam = stageCamera.transform;
            cameraHome = cam.localPosition;
            cameraHomeTurn = cam.localRotation;
            homeView = stageCamera.fieldOfView;
            platformHome = platform.localScale;
        }

        public void Wear(GarmentItem item)
        {
            if (item == null) return;
            if (item.Layer == 1)
            {
                Bottom = item;
                Paint(shorts, item);
            }
            else
            {
                Top = item;
                Paint(ModelOf(item), item);
            }
            ShowModels();
        }

        public bool IsWearing(GarmentItem item) => item == Top || item == Bottom;

        GameObject ModelOf(GarmentItem item) =>
            item.kind == GarmentKind.Shorts ? shorts : item.kind == GarmentKind.LongSleeve ? longSleeve : tshirt;

        void Paint(GameObject model, GarmentItem item)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(block);
                if (item.albedo != null) block.SetTexture(BaseMap, item.albedo);
                r.SetPropertyBlock(block);
            }
        }

        void ShowModels()
        {
            shorts.SetActive(Bottom != null && alone != 2);
            tshirt.SetActive(Top != null && alone != 1 && Top.kind == GarmentKind.TShirt);
            longSleeve.SetActive(Top != null && alone != 1 && Top.kind == GarmentKind.LongSleeve);
        }

        /// <summary>Show only the garment of this layer, without the mannequin (1 = bottom, 2 = top). 0 brings him back.</summary>
        public void ShowAlone(int layer)
        {
            var item = layer == 1 ? Bottom : layer == 2 ? Top : null;
            alone = item != null ? layer : 0;
            ShowModels();
            if (item == null) return;

            // how close the camera can come so the garment always fits, also while it turns
            var mesh = ModelOf(item).GetComponentInChildren<MeshFilter>(true);
            var b = mesh.sharedMesh.bounds;
            float scale = mesh.transform.lossyScale.y;
            float reach = Mathf.Max(Mathf.Abs(b.center.x) + b.extents.x, Mathf.Abs(b.center.z) + b.extents.z) * scale;
            float half = Mathf.Max(b.extents.y * scale, reach / Mathf.Max(0.3f, stageCamera.aspect)) * margin;
            closeCentre = new Vector3(0f, b.center.y * scale, 0f);
            closeView = 2f * Mathf.Atan(half / (cameraHome.z - reach)) * Mathf.Rad2Deg;
            shownFade = -1f;
        }

        /// <summary>Where he is turning to, in degrees (0 = facing you).</summary>
        public float Yaw => targetYaw;

        public void TurnBy(float degrees) => targetYaw += degrees;

        public void TurnTo(float degrees) => targetYaw += Mathf.DeltaAngle(targetYaw, degrees);   // shortest way round

        void Update()
        {
            yaw = Mathf.Lerp(yaw, targetYaw, 1f - Mathf.Exp(-follow * Time.unscaledDeltaTime));
            if (turntable != null) turntable.localRotation = Quaternion.Euler(0f, yaw, 0f);

            fade = Mathf.MoveTowards(fade, alone > 0 ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime));
            if (fade != shownFade) ShowFade();
        }

        void ShowFade()
        {
            shownFade = fade;
            float t = Mathf.SmoothStep(0f, 1f, fade);
            if (block == null) block = new MaterialPropertyBlock();
            body.SetActive(t < 0.995f);
            foreach (var r in bodyParts)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(CoreAlpha, coreAlpha * (1f - t));
                block.SetFloat(EdgeAlpha, edgeAlpha * (1f - t));
                r.SetPropertyBlock(block);
            }
            platform.gameObject.SetActive(t < 0.995f);
            platform.localScale = new Vector3(platformHome.x * (1f - t), platformHome.y, platformHome.z * (1f - t));

            // the camera glides to the garment, slightly from above
            var cam = stageCamera.transform;
            var closePlace = new Vector3(cameraHome.x, closeCentre.y + 0.25f, cameraHome.z);
            var closeTurn = Quaternion.LookRotation(closeCentre - closePlace, Vector3.up);
            cam.localPosition = Vector3.Lerp(cameraHome, closePlace, t);
            // the stage itself is never tilted, so its own directions are the camera's
            cam.localRotation = Quaternion.Slerp(cameraHomeTurn, closeTurn, t);
            stageCamera.fieldOfView = Mathf.Lerp(homeView, closeView, t);
        }
    }
}
