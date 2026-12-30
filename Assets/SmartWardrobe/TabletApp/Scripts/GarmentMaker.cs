using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// Talks to the garment maker (Tools/GarmentPipeline/app_server.py), the program on the laptop
    /// that turns two photos into a 3D garment.
    /// </summary>
    public class GarmentMaker : IDisposable
    {
        [Serializable] class MakeRequest { public string type; public string front; public string back; }
        [Serializable] class MakeReply { public string draft; }
        [Serializable] class PingReply { public string app; }
        [Serializable] class ErrorReply { public string message; }
        [Serializable] class Nothing { }

        [Serializable]
        public class Draft
        {
            public string state;              // working, done, failed
            public string step;
            public float progress;
            public string message;
            public string[] warnings;
            public string name;
            public string color;
        }

        [Serializable]
        public class Details
        {
            public string id;
            public string name;
            public string color;
            public string material;
            public int washTemp;
            public string size;
        }

        /// <summary>A problem worth showing to the person, in plain words.</summary>
        public class Problem : Exception { public Problem(string text) : base(text) { } }

        const string AddressKey = "SmartWardrobe.GarmentMakerAddress";
        public const string ThisComputer = "127.0.0.1:8765";

        public static string Address
        {
            get => PlayerPrefs.GetString(AddressKey, ThisComputer);
            set
            {
                string v = (value ?? "").Trim().Replace("http://", "").TrimEnd('/');
                if (v.Length == 0) v = ThisComputer;
                if (!v.Contains(":")) v += ":8765";
                PlayerPrefs.SetString(AddressKey, v);
                PlayerPrefs.Save();
            }
        }

        public static bool IsThisComputer => Address.StartsWith("127.0.0.1") || Address.StartsWith("localhost");

        readonly HttpClient http;

        public GarmentMaker()
        {
            http = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(60) };
            http.DefaultRequestHeaders.Add("X-Smart-Wardrobe", "1");
            http.DefaultRequestHeaders.ExpectContinue = false;
        }

        public void Dispose() => http.Dispose();

        public static string TypeName(GarmentKind kind) =>
            kind == GarmentKind.Shorts ? "shorts" : kind == GarmentKind.LongSleeve ? "longsleeve" : "tshirt";

        public async Task<bool> IsRunning(CancellationToken stop)
        {
            try
            {
                using (var quick = CancellationTokenSource.CreateLinkedTokenSource(stop))
                {
                    quick.CancelAfter(1500);
                    return (await Ask<PingReply>(HttpMethod.Get, "ping", null, quick.Token)).app == "smart-wardrobe";
                }
            }
            catch (Exception) { return false; }
        }

        public async Task<string> Make(GarmentKind kind, byte[] front, byte[] back, CancellationToken stop)
        {
            var body = new MakeRequest { type = TypeName(kind), front = Convert.ToBase64String(front), back = Convert.ToBase64String(back) };
            return (await Ask<MakeReply>(HttpMethod.Post, "make", body, stop)).draft;
        }

        public Task<Draft> Look(string draft, CancellationToken stop) => Ask<Draft>(HttpMethod.Get, "draft/" + draft, null, stop);

        public Task<byte[]> Texture(string draft, CancellationToken stop) => Send(HttpMethod.Get, "draft/" + draft + "/texture", null, stop);

        public Task<Details> Save(string draft, Details details, CancellationToken stop) => Ask<Details>(HttpMethod.Post, "draft/" + draft + "/save", details, stop);

        public async Task Discard(string draft)
        {
            try { await Send(HttpMethod.Post, "draft/" + draft + "/discard", new Nothing(), CancellationToken.None); }
            catch (Exception) { /* it cleans up by itself at the next start */ }
        }

        async Task<T> Ask<T>(HttpMethod method, string path, object body, CancellationToken stop) =>
            JsonUtility.FromJson<T>(Encoding.UTF8.GetString(await Send(method, path, body, stop)));

        async Task<byte[]> Send(HttpMethod method, string path, object body, CancellationToken stop)
        {
            using (var request = new HttpRequestMessage(method, "http://" + Address + "/" + path))
            {
                if (body != null) request.Content = new StringContent(JsonUtility.ToJson(body), Encoding.UTF8, "application/json");
                using (var reply = await http.SendAsync(request, stop))
                {
                    var data = await reply.Content.ReadAsByteArrayAsync();
                    if (reply.IsSuccessStatusCode) return data;
                    string text = null;
                    try { text = JsonUtility.FromJson<ErrorReply>(Encoding.UTF8.GetString(data)).message; } catch (Exception) { }
                    throw new Problem(string.IsNullOrEmpty(text) ? "The garment maker answered with an error." : text);
                }
            }
        }

        static float lastStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => lastStart = 0f;

        /// <summary>On the laptop itself the app can start the garment maker. Returns false when that isn't possible.</summary>
        public static bool TryStart()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if (!IsThisComputer) return false;
            if (lastStart > 0f && Time.realtimeSinceStartup - lastStart < 60f) return true;      // still starting up
            lastStart = Time.realtimeSinceStartup;
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "GarmentPipeline"));
            string file = Path.Combine(folder, "start_app_server.bat");
            if (!File.Exists(file)) return false;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = file, WorkingDirectory = folder, UseShellExecute = true,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized
                });
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[Smart Wardrobe] Could not start the garment maker: " + e.Message); }
#endif
            return false;
        }
    }
}
