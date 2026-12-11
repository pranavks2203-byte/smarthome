using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class GarmentSetup
{
    struct Preset { public string name, color, material, category; public int temp; }

    static readonly Preset[] Presets =
    {
        new Preset{ name="White Cotton Tee",     color="white", material="Cotton", temp=40, category="T-Shirt" },
        new Preset{ name="Navy Polo",            color="blue",  material="Cotton", temp=40, category="Polo" },
        new Preset{ name="Black Wool Sweater",   color="black", material="Wool",   temp=30, category="Sweater" },
        new Preset{ name="Beige Linen Shirt",    color="beige", material="Linen",  temp=30, category="Shirt" },
        new Preset{ name="Red Flannel Shirt",    color="red",   material="Cotton", temp=40, category="Shirt" },
        new Preset{ name="White Silk Blouse",    color="white", material="Silk",   temp=30, category="Blouse" },
        new Preset{ name="Denim Shirt",          color="blue",  material="Denim",  temp=40, category="Shirt" },
        new Preset{ name="Grey Hoodie",          color="grey",  material="Cotton", temp=40, category="Hoodie" },
        new Preset{ name="Dark Formal Shirt",    color="dark",  material="Cotton", temp=40, category="Shirt" },
    };

    [MenuItem("Tools/Smart Wardrobe/Setup All Garments")]
    public static void Run()
    {
        GameObject clothes = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "Clothes") { clothes = t.gameObject; break; }
        if (clothes == null) { Debug.LogError("No object called 'Clothes' in the open scene."); return; }

        var used = new HashSet<string>();
        foreach (var g in Object.FindObjectsByType<Garment>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(g.garmentID)) used.Add(g.garmentID);

        int n = 0, idCounter = 1;
        foreach (Transform child in clothes.transform)
        {
            var go = child.gameObject;
            Preset p = Presets[n % Presets.Length];

            GameObjectUtility.SetStaticEditorFlags(go, 0);

            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false; rb.isKinematic = true;

            if (go.GetComponent<Collider>() == null) AddFittedBox(go);
            else foreach (var col in go.GetComponents<Collider>()) col.isTrigger = false;

            var g = go.GetComponent<Garment>();
            if (g == null) g = go.AddComponent<Garment>();
            if (string.IsNullOrEmpty(g.garmentID))
            {
                string id;
                do { id = "G" + idCounter.ToString("000"); idCounter++; } while (used.Contains(id));
                used.Add(id); g.garmentID = id;
            }
            if (string.IsNullOrEmpty(g.garmentName)) g.garmentName = p.name;
            if (string.IsNullOrEmpty(g.color)) g.color = p.color;
            if (string.IsNullOrEmpty(g.material)) g.material = p.material;
            if (string.IsNullOrEmpty(g.category) || g.category == "Shirt") g.category = p.category;
            if (g.washTemp <= 0 || g.washTemp == 40) g.washTemp = p.temp;
            g.currentStatus = "Closet";

            var grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;

            EditorUtility.SetDirty(go);
            n++;
        }

        // the bin
        GameObject zone = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "ZoneHamper") { zone = t.gameObject; break; }
        if (zone != null)
        {
            if (zone.GetComponent<LaundryBin>() == null) zone.AddComponent<LaundryBin>();
            foreach (var c in zone.GetComponents<Collider>()) c.isTrigger = true;
            EditorUtility.SetDirty(zone);
        }
        else Debug.LogWarning("ZoneHamper not found, LaundryBin not added.");

        EditorSceneManager.MarkSceneDirty(clothes.scene);
        Debug.Log("Garment setup done for " + n + " garments. LaundryBin " + (zone != null ? "added" : "missing") + ". Save the scene (Ctrl+S).");
    }

    static void AddFittedBox(GameObject go)
    {
        var box = go.AddComponent<BoxCollider>();
        var mf = go.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            box.center = mf.sharedMesh.bounds.center;
            box.size = mf.sharedMesh.bounds.size;
            return;
        }
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        Vector3 s = go.transform.lossyScale;
        box.center = go.transform.InverseTransformPoint(b.center);
        box.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
    }
}
