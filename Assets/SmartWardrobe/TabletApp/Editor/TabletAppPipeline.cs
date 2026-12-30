using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmartWardrobe.EditorTools
{
    /// <summary>
    /// Automatic steps, nothing to click:
    /// - a garment added to or changed in Assets/Garments updates the app's list
    /// - models written by build_app_models.py are always imported with the right settings
    /// </summary>
    public class TabletAppPipeline : AssetPostprocessor
    {
        static bool waiting;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(TabletAppBuilder.Root + "/Models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importAnimation = false;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (waiting || !imported.Concat(deleted).Concat(moved).Any(p => p.StartsWith(TabletAppBuilder.GarmentFolder + "/"))) return;
            if (AssetDatabase.LoadAssetAtPath<GarmentCatalogue>(TabletAppBuilder.Root + "/Garments.asset") == null) return;  // app not built yet
            waiting = true;
            // while the app is running it already has the new garment; the stored list is updated when Play stops
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.playModeStateChanged += AfterPlay;
            else EditorApplication.delayCall += UpdateList;
        }

        static void AfterPlay(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= AfterPlay;
            EditorApplication.delayCall += UpdateList;
        }

        [InitializeOnLoadMethod]
        static void CheckOnStart()
        {
            // garments that arrived while Unity was busy or closed
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var list = AssetDatabase.LoadAssetAtPath<GarmentCatalogue>(TabletAppBuilder.Root + "/Garments.asset");
                if (list == null || !System.IO.Directory.Exists(TabletAppBuilder.GarmentFolder)) return;
                if (System.IO.Directory.GetFiles(TabletAppBuilder.GarmentFolder, "*.json").Length != list.items.Count) UpdateList();
            };
        }

        static void UpdateList()
        {
                waiting = false;
                var list = TabletAppBuilder.BuildCatalogue();
                AssetDatabase.SaveAssetIfDirty(list);
                Debug.Log($"[Smart Wardrobe] Clothes list updated: {list.items.Count} garments.");
        }
    }
}
