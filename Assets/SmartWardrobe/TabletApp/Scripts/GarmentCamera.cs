using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>The live camera picture, with simple checks that help to take a photo the garment maker can use.</summary>
    public class GarmentCamera : MonoBehaviour
    {
        public enum Hint { None, TooDark, BusyBackground, MoveCloser, MoveBack, Good }

        public RectTransform frame;
        public RawImage view;

        public bool Running => cam != null && cam.isPlaying && cam.width > 100;
        public bool HasCamera => WebCamTexture.devices.Length > 0;
        public bool CanSwitch => WebCamTexture.devices.Length > 1;
        public Hint Advice { get; private set; }

        /// <summary>Size of the visible picture on the screen.</summary>
        public Vector2 Shown { get; private set; }

        WebCamTexture cam;
        Texture2D tiny;
        int device = -1;
        float nextLook, startedAt;
        bool secondTry;
        const int TinyW = 96, TinyH = 54;

        public void Open()
        {
            Close();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                var ask = new UnityEngine.Android.PermissionCallbacks();
                ask.PermissionGranted += _ => { if (this != null && isActiveAndEnabled) Open(); };
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, ask);
                return;
            }
#endif
            var all = WebCamTexture.devices;
            if (all.Length == 0) return;
            if (device < 0 || device >= all.Length)
            {
                device = 0;
                for (int i = 0; i < all.Length; i++) if (!all[i].isFrontFacing) { device = i; break; }   // the one on the back
            }
            secondTry = false;
            StartCamera(new WebCamTexture(all[device].name, 1920, 1080, 30));
        }

        void StartCamera(WebCamTexture c)
        {
            cam = c;
            cam.Play();
            view.texture = cam;
            startedAt = Time.unscaledTime;
        }

        /// <summary>The camera was asked to start but gives no picture, for example because another program uses it.</summary>
        public bool Stuck => cam != null && !Running && secondTry && Time.unscaledTime - startedAt > 4f;

        /// <summary>Some webcams refuse the large picture size; then let the camera choose its own.</summary>
        void TryAgainIfSilent()
        {
            if (cam == null || secondTry || Time.unscaledTime - startedAt < 4f) return;
            string name = WebCamTexture.devices.Length > device ? WebCamTexture.devices[device].name : null;
            cam.Stop();
            Destroy(cam);
            cam = null;
            secondTry = true;
            if (name != null) StartCamera(new WebCamTexture(name));
        }

        public void SwitchCamera()
        {
            if (!CanSwitch) return;
            device = (device + 1) % WebCamTexture.devices.Length;
            Open();
        }

        public void Close()
        {
            Advice = Hint.None;
            view.color = Color.clear;
            view.texture = null;
            if (cam == null) return;
            cam.Stop();
            Destroy(cam);
            cam = null;
        }

        void OnDisable() => Close();

        void OnDestroy() { if (tiny != null) Destroy(tiny); }

        void Update()
        {
            if (!Running) { TryAgainIfSilent(); return; }
            int turn = cam.videoRotationAngle;
            bool sideways = turn % 180 != 0;
            float aspect = sideways ? (float)cam.height / cam.width : (float)cam.width / cam.height;
            var room = frame.rect.size;
            float w = Mathf.Min(room.x, room.y * aspect);
            Shown = new Vector2(w, w / aspect);
            var r = view.rectTransform;
            r.sizeDelta = sideways ? new Vector2(Shown.y, Shown.x) : Shown;
            r.localEulerAngles = new Vector3(0f, 0f, -turn);
            r.localScale = new Vector3(1f, cam.videoVerticallyMirrored ? -1f : 1f, 1f);
            view.color = Color.white;

            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.35f;
            Advice = Judge();
        }

        /// <summary>Looks at a tiny copy of the picture: is the background plain, and is the garment fully in view?</summary>
        Hint Judge()
        {
            var small = RenderTexture.GetTemporary(TinyW, TinyH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(cam, small);
            var before = RenderTexture.active;
            RenderTexture.active = small;
            if (tiny == null) tiny = new Texture2D(TinyW, TinyH, TextureFormat.RGBA32, false);
            tiny.ReadPixels(new Rect(0, 0, TinyW, TinyH), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            return Judge(tiny.GetPixels32(), TinyW, TinyH);
        }

        public static Hint Judge(Color32[] p, int w, int h)
        {
            // the background is what we see along the rim; use the middle value of each channel so a corner object doesn't matter
            var rim = new System.Collections.Generic.List<Color32>();
            for (int x = 0; x < w; x++) for (int e = 0; e < 3; e++) { rim.Add(p[e * w + x]); rim.Add(p[(h - 1 - e) * w + x]); }
            for (int y = 3; y < h - 3; y++) for (int e = 0; e < 3; e++) { rim.Add(p[y * w + e]); rim.Add(p[y * w + w - 1 - e]); }
            int n = rim.Count;
            var channel = new byte[n];
            for (int i = 0; i < n; i++) channel[i] = rim[i].r; System.Array.Sort(channel); float br = channel[n / 2];
            for (int i = 0; i < n; i++) channel[i] = rim[i].g; System.Array.Sort(channel); float bg = channel[n / 2];
            for (int i = 0; i < n; i++) channel[i] = rim[i].b; System.Array.Sort(channel); float bb = channel[n / 2];

            float bright = 0f;
            int garment = 0;
            foreach (var c in p)
            {
                bright += (c.r + c.g + c.b) / 3f;
                if (Far(c, br, bg, bb)) garment++;
            }
            int rimGarment = 0;
            foreach (var c in rim) if (Far(c, br, bg, bb)) rimGarment++;
            float share = (float)garment / p.Length, rimShare = (float)rimGarment / n;

            if (bright / p.Length < 40f) return Hint.TooDark;
            if (rimShare > 0.30f) return Hint.BusyBackground;
            if (rimShare > 0.06f) return Hint.MoveBack;
            if (share < 0.10f) return Hint.MoveCloser;
            return Hint.Good;
        }

        static bool Far(Color32 c, float r, float g, float b)
        {
            float dr = c.r - r, dg = c.g - g, db = c.b - b;
            return dr * dr + dg * dg + db * db > 42f * 42f;
        }

        /// <summary>Takes the photo, turned the right way up.</summary>
        public Texture2D TakePhoto()
        {
            if (!Running) return null;
            var p = cam.GetPixels32();
            int w = cam.width, h = cam.height;
            if (cam.videoVerticallyMirrored)
                for (int y = 0; y < h / 2; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var t = p[y * w + x]; p[y * w + x] = p[(h - 1 - y) * w + x]; p[(h - 1 - y) * w + x] = t;
                    }
            for (int turns = (cam.videoRotationAngle % 360 + 360) % 360 / 90; turns > 0; turns--)
            {
                var q = new Color32[p.Length];                       // a quarter turn clockwise
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) q[(w - 1 - x) * h + y] = p[y * w + x];
                p = q;
                int s = w; w = h; h = s;
            }
            var photo = new Texture2D(w, h, TextureFormat.RGBA32, false);
            photo.SetPixels32(p);
            photo.Apply();
            return photo;
        }
    }
}
