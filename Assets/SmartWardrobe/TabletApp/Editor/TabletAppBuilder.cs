using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SmartWardrobe.EditorTools
{
    /// <summary>Menu: Smart Wardrobe > Create Tablet App Scene. Builds the scene, the app prefab and the garment list.</summary>
    public static class TabletAppBuilder
    {
        public const string Root = "Assets/SmartWardrobe/TabletApp";
        public const string GarmentFolder = "Assets/Garments";
        const string ScenePath = "Assets/Scenes/TabletApp.unity";
        const string PrefabPath = Root + "/TabletApp.prefab";
        const float BodyHeight = 1.789f;
        static readonly Vector3 StagePosition = new Vector3(0f, -500f, 0f);   // far below any room

        [Serializable]
        class GarmentFile
        {
            public string id = "", name = "", size = "", color = "", material = "";
            public int washTemp = 40;
        }

        [MenuItem("Smart Wardrobe/Create Tablet App Scene", priority = 0)]
        public static void Create()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Smart Wardrobe", "Stop Play mode first, then try again.", "OK");
                return;
            }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Smart Wardrobe",
                    "TabletApp.unity already exists. Build it again from scratch?\n\nChanges you made by hand in that scene or in TabletApp.prefab will be lost.",
                    "Build again", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var catalogue = BuildCatalogue();
                var app = BuildApp(catalogue);
                PrefabUtility.SaveAsPrefabAssetAndConnect(app, PrefabPath, InteractionMode.AutomatedAction);

                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                var c = cam.GetComponent<Camera>();
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color32(169, 180, 192, 255);
                c.cullingMask = 0;                                          // the screen is all interface
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                new GameObject("Hide VR Simulator", typeof(HideVrSimulator));

                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Smart Wardrobe] Tablet app scene ready with {catalogue.items.Count} garments. Press Play.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Smart Wardrobe", "The scene could not be built:\n\n" + e.Message + "\n\nSend a screenshot of the Console window.", "OK");
            }
        }

        // ---------- garments ----------

        /// <summary>Reads Assets/Garments into the app's list. Runs by itself when a garment is added or changed.</summary>
        public static GarmentCatalogue BuildCatalogue()
        {
            string path = Root + "/Garments.asset";
            var cat = AssetDatabase.LoadAssetAtPath<GarmentCatalogue>(path);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<GarmentCatalogue>();
                AssetDatabase.CreateAsset(cat, path);
            }
            cat.items.Clear();
            var files = Directory.GetFiles(GarmentFolder, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files)
            {
                var d = JsonUtility.FromJson<GarmentFile>(File.ReadAllText(f));
                if (d == null || string.IsNullOrEmpty(d.id)) continue;
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GarmentFolder}/{d.id}_albedo.png");
                if (albedo == null) { Debug.LogWarning($"[Smart Wardrobe] No texture for {d.id}, skipped."); continue; }
                cat.items.Add(new GarmentItem
                {
                    id = d.id,
                    displayName = d.name.Split('(')[0].Trim(),
                    // the ID says which template it is; the "category" of long sleeves is also "tshirt"
                    kind = d.id.StartsWith("SH") ? GarmentKind.Shorts : d.id.StartsWith("LS") ? GarmentKind.LongSleeve : GarmentKind.TShirt,
                    albedo = albedo,
                    color = d.color, material = d.material, size = d.size, washTemp = d.washTemp
                });
            }
            if (cat.items.Count == 0) throw new Exception("No garments were found in " + GarmentFolder + ".");
            EditorUtility.SetDirty(cat);
            return cat;
        }

        // ---------- 3D ----------

        public static Material Mat(string file, string shaderName)
        {
            string folder = Root + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Materials");
            string path = $"{folder}/{file}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception("Shader not found: " + shaderName);
            // the shader's own default values are the look, so a rebuild always gives the same result
            var fresh = new Material(shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }
            m.shader = shader;
            m.CopyPropertiesFromMaterial(fresh);
            EditorUtility.SetDirty(m);
            UnityEngine.Object.DestroyImmediate(fresh);
            return m;
        }

        static GameObject Model(string name, Transform parent, float scale, params Material[] mats)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{name}.obj");
            if (asset == null) throw new Exception($"Missing model: {name}.obj. Run build_app_models.py in Tools/GarmentPipeline.");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        static float ModelScale()
        {
            // the files are in metres; check it in case the importer scaled them
            var probe = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Mannequin.obj").GetComponentInChildren<MeshFilter>();
            float height = probe.sharedMesh.bounds.size.y * probe.transform.lossyScale.y;
            return Mathf.Abs(height - BodyHeight) < 0.05f ? 1f : BodyHeight / height;
        }

        static void SetUpCamera(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.allowHDR = false;                                           // keeps the background see-through
            cam.enabled = false;                                            // switched on when needed
            var extra = cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            extra.renderShadows = false;
            extra.allowXRRendering = false;
        }

        static GarmentPhotographer BuildPhotographer(Transform app)
        {
            var go = new GameObject("Garment Photographer", typeof(GarmentPhotographer));
            go.transform.SetParent(app, false);
            go.transform.position = StagePosition + new Vector3(30f, 0f, 0f);   // its own corner, out of the stage camera's view
            var p = go.GetComponent<GarmentPhotographer>();
            var cloth = Mat("Cloth", "SmartWardrobe/Cloth");
            float scale = ModelScale();
            p.shorts = Model("Shorts", go.transform, scale, cloth);
            p.tshirt = Model("TShirt", go.transform, scale, cloth);
            p.longSleeve = Model("LongSleeve", go.transform, scale, cloth);
            foreach (var g in new[] { p.shorts, p.tshirt, p.longSleeve }) g.SetActive(false);

            var camGo = new GameObject("Photo Camera", typeof(Camera));
            camGo.transform.SetParent(go.transform, false);
            p.photoCamera = camGo.GetComponent<Camera>();
            SetUpCamera(p.photoCamera);
            p.photoCamera.nearClipPlane = 0.1f;
            p.photoCamera.farClipPlane = 6f;
            return p;
        }

        /// <summary>A round disc with a smooth edge (Unity's own cylinder looks angular up close).</summary>
        static Mesh Disc()
        {
            const int sides = 128;
            var v = new Vector3[sides * 4 + 1];
            var n = new Vector3[v.Length];
            var t = new int[sides * 9];
            v[sides * 4] = new Vector3(0f, 1f, 0f); n[sides * 4] = Vector3.up;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var outwards = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                int j = (i + 1) % sides;
                v[i] = v[i + sides] = outwards * 0.5f + Vector3.up;                 // top edge, twice: flat top and side
                v[i + sides * 2] = v[i + sides * 3] = outwards * 0.5f + Vector3.up * -1f;
                n[i] = Vector3.up; n[i + sides] = n[i + sides * 2] = n[i + sides * 3] = outwards;
                int k = i * 9;
                t[k] = sides * 4; t[k + 1] = i; t[k + 2] = j;
                t[k + 3] = i + sides; t[k + 4] = i + sides * 2; t[k + 5] = j + sides;
                t[k + 6] = j + sides; t[k + 7] = i + sides * 2; t[k + 8] = j + sides * 2;
            }
            string path = Root + "/Materials/Platform Disc.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.vertices = v; mesh.normals = n; mesh.triangles = t;
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static MannequinStage BuildStage(Transform app)
        {
            var stageGo = new GameObject("Mannequin Stage", typeof(MannequinStage));
            stageGo.transform.SetParent(app, false);
            stageGo.transform.position = StagePosition;
            var stage = stageGo.GetComponent<MannequinStage>();

            var table = new GameObject("Turntable").transform;
            table.SetParent(stageGo.transform, false);
            stage.turntable = table;

            float scale = ModelScale();
            var cloth = Mat("Cloth", "SmartWardrobe/Cloth");         // (also makes the Materials folder)
            stage.body = Model("Mannequin", table, scale, Mat("Frosted Mannequin", "SmartWardrobe/Frosted Mannequin"));
            stage.shorts = Model("Shorts", table, scale, cloth);
            stage.tshirt = Model("TShirt", table, scale, cloth);
            stage.longSleeve = Model("LongSleeve", table, scale, cloth);
            stage.tshirt.SetActive(false);

            var platform = new GameObject("Platform", typeof(MeshFilter), typeof(MeshRenderer));
            platform.GetComponent<MeshFilter>().sharedMesh = Disc();
            platform.transform.SetParent(stageGo.transform, false);
            platform.transform.localScale = new Vector3(1.02f, 0.02f, 1.02f);
            platform.transform.localPosition = new Vector3(0f, -0.021f, 0f);
            stage.platform = platform.transform;
            platform.GetComponent<MeshRenderer>().sharedMaterial = Mat("Platform", "SmartWardrobe/Platform");

            var camGo = new GameObject("Stage Camera", typeof(Camera));
            camGo.transform.SetParent(stageGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.35f, 5.2f);
            camGo.transform.LookAt(stageGo.transform.position + Vector3.up * 0.87f);
            var cam = camGo.GetComponent<Camera>();
            SetUpCamera(cam);
            cam.fieldOfView = 22.5f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 20f;
            stage.stageCamera = cam;
            return stage;
        }

        static GameObject BuildApp(GarmentCatalogue catalogue)
        {
            var app = new GameObject("TabletApp", typeof(TabletApp));
            var logic = app.GetComponent<TabletApp>();
            var stage = BuildStage(app.transform);

            logic.catalogue = catalogue;
            logic.stage = stage;
            logic.photographer = BuildPhotographer(app.transform);
            HomeScreenBuilder.Build(logic, stage);
            return app;
        }
    }
}
