#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheHunt.EditorTools
{
    /// <summary>
    /// Imports locally supplied Meshy ZIP archives without committing the large source ZIPs.
    /// Extracted files remain under Assets so Unity can import their FBX and textures.
    /// </summary>
    public static class MeshyBatchImporter
    {
        private const string Incoming = "Assets/_Project/Art/Incoming";
        private const string Imported = "Assets/_Project/Art/Imported";
        private const string ScenePath = "Assets/_Project/Scenes/BlackthornVillage.unity";
        private const long MaxExpandedBytesPerArchive = 8L * 1024 * 1024 * 1024;

        [MenuItem("THE HUNT/3 - Import Meshy ZIPs")]
        public static void ImportArchives()
        {
            Directory.CreateDirectory(Incoming);
            Directory.CreateDirectory(Imported);
            var zips = Directory.GetFiles(Incoming, "*.zip", SearchOption.TopDirectoryOnly);
            if (zips.Length == 0)
            {
                EditorUtility.DisplayDialog("Meshy Import", "No ZIP archives found. Put your Meshy ZIP files in Assets/_Project/Art/Incoming and run this command again.", "OK");
                return;
            }

            int extracted = 0, skipped = 0, failed = 0;
            var errors = new List<string>();
            try
            {
                for (int i = 0; i < zips.Length; i++)
                {
                    string zip = zips[i];
                    string folderName = SafeName(Path.GetFileNameWithoutExtension(zip));
                    string target = Path.Combine(Imported, folderName);
                    EditorUtility.DisplayProgressBar("THE HUNT - Importing Meshy", Path.GetFileName(zip), (float)i / zips.Length);
                    if (Directory.Exists(target) && Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length > 0)
                    {
                        skipped++;
                        continue;
                    }
                    try
                    {
                        ExtractSafely(zip, target);
                        extracted++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add(Path.GetFileName(zip) + ": " + ex.Message);
                    }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var modelGuids = AssetDatabase.FindAssets("t:Model", new[] { Imported });
            var modelPaths = modelGuids.Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Imported }).Select(AssetDatabase.GUIDToAssetPath).ToArray();

            string report = "ZIP archives found: " + zips.Length +
                "\nExtracted: " + extracted + "\nAlready extracted: " + skipped +
                "\nFailed: " + failed + "\nDetected model files: " + modelPaths.Length +
                "\nDetected prefabs: " + prefabs.Length;
            if (errors.Count > 0) report += "\n\nErrors:\n" + string.Join("\n", errors.Take(8));
            report += "\n\nNext: choose THE HUNT > 4 - Populate Village With Meshy Models.";
            EditorUtility.DisplayDialog("Meshy Import Complete", report, "OK");
            Debug.Log("[THE HUNT] " + report);
        }

        [MenuItem("THE HUNT/4 - Populate Village With Meshy Models")]
        public static void PopulateVillage()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Meshy Population", "Build Blackthorn Village first.", "OK");
                return;
            }
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var models = AssetDatabase.FindAssets("t:Model", new[] { Imported })
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Imported })
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();

            if (models.Count == 0 && prefabs.Count == 0)
            {
                EditorUtility.DisplayDialog("Meshy Population", "No FBX/model assets or prefabs were detected. Run Import Meshy ZIPs and check the Console for unsupported formats.", "OK");
                return;
            }

            var root = GameObject.Find("BLACKTHORN_VILLAGE");
            if (root == null) root = new GameObject("BLACKTHORN_VILLAGE");
            var artRoot = FindOrCreate(root.transform, "06 - Meshy Models");
            int placed = 0;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Categorise by archive folder/file path; keep each source archive's contents intact.
            foreach (var path in models.Concat(prefabs).Distinct())
            {
                string key = path.ToLowerInvariant();
                bool character = Has(key, "herbalist", "peasant", "villager", "tavern_keeper", "tavern keeper", "wanderer", "nightfang", "wretch");
                bool well = Has(key, "stone_well", "stone well", "well");
                bool house = Has(key, "house", "village_house", "village house", "cityscape", "diorama");
                if (!character && !well && !house) continue;
                if (used.Contains(key)) continue;
                if (character)
                {
                    // One representative of each character archive is placed at a separate NPC start.
                    Vector3[] starts = { new Vector3(5,0.15f,5), new Vector3(-5,0.15f,5), new Vector3(-8,0.15f,-5), new Vector3(8,0.15f,-5), new Vector3(12,0.15f,3), new Vector3(-12,0.15f,3) };
                    var existing = GameObject.Find("Meshy NPC - " + SafeName(Path.GetFileNameWithoutExtension(path)));
                    if (existing != null) continue;
                    var go = InstantiateAsset(path, artRoot);
                    if (go == null) continue;
                    go.name = "Meshy NPC - " + SafeName(Path.GetFileNameWithoutExtension(path));
                    string[] npcNames = { "NPC Farmer - Placeholder", "NPC Herbalist - Placeholder", "NPC Resident - Placeholder", "NPC Merchant - Placeholder" };
                    GameObject host = placed < npcNames.Length ? GameObject.Find(npcNames[placed]) : null;
                    if (host != null)
                    {
                        go.transform.SetParent(host.transform, false);
                        go.transform.localPosition = Vector3.zero;
                        go.transform.localRotation = Quaternion.identity;
                        go.transform.localScale = Vector3.one;
                        var placeholderRenderer = host.GetComponent<MeshRenderer>();
                        if (placeholderRenderer != null) placeholderRenderer.enabled = false;
                        var placeholderCollider = host.GetComponent<CapsuleCollider>();
                        if (placeholderCollider != null) placeholderCollider.enabled = false;
                    }
                    else
                    {
                        go.transform.position = starts[placed % starts.Length];
                        go.transform.rotation = Quaternion.identity;
                        go.transform.localScale = Vector3.one;
                    }
                    used.Add(key); placed++;
                }
                else if (well)
                {
                    if (GameObject.Find("Meshy - Stone Well") != null) continue;
                    var go = InstantiateAsset(path, artRoot);
                    if (go == null) continue;
                    go.name = "Meshy - Stone Well";
                    go.transform.position = new Vector3(0,0,0);
                    go.transform.localScale = Vector3.one;
                    used.Add(key); placed++;
                }
                else if (house)
                {
                    var go = InstantiateAsset(path, artRoot);
                    if (go == null) continue;
                    go.name = "Meshy - " + SafeName(Path.GetFileNameWithoutExtension(path));
                    // Stage house assets around the outer edge, not over the central square.
                    int n = placed++;
                    Vector3[] positions = {
                        new Vector3(-34,0,12), new Vector3(34,0,-12), new Vector3(-34,0,-34),
                        new Vector3(34,0,34), new Vector3(0,0,45), new Vector3(-45,0,0),
                        new Vector3(45,0,0), new Vector3(0,0,-43)
                    };
                    go.transform.position = positions[n % positions.Length];
                    go.transform.localScale = Vector3.one;
                    used.Add(key);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorUtility.DisplayDialog("Blackthorn Models Placed",
                "Placed " + placed + " Meshy model assets in the scene.\n\nPlease inspect scale, orientation and materials: Meshy exports can use different unit scales and forward axes. We will tune those per asset before final NPC animation and NavMesh setup.",
                "OK");
        }

        [MenuItem("THE HUNT/5 - Fit Selected Meshy Character to Ground")]
        public static void FitSelectedCharacterToGround()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Fit Meshy Character", "Select a Meshy character instance in the Hierarchy first.", "OK");
                return;
            }

            var renderers = selected.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0.000001f).ToArray();
            if (renderers.Length == 0)
            {
                EditorUtility.DisplayDialog("Fit Meshy Character", "No visible renderers were found under the selected object.", "OK");
                return;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < 0.0001f)
            {
                EditorUtility.DisplayDialog("Fit Meshy Character", "The model has no usable height. Check its imported mesh.", "OK");
                return;
            }

            Undo.RecordObject(selected.transform, "Fit Meshy Character");
            float factor = 1.75f / bounds.size.y;
            selected.transform.localScale *= factor;

            renderers = selected.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0.000001f).ToArray();
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            Vector3 position = selected.transform.position;
            position.y += 0.03f - bounds.min.y;
            selected.transform.position = position;

            EditorSceneManager.MarkSceneDirty(selected.scene);
            EditorSceneManager.SaveScene(selected.scene);
            EditorUtility.DisplayDialog("Fit Meshy Character",
                "Adjusted " + selected.name + " to approximately 1.75 metres tall and placed its lowest visible point just above ground. Inspect the result; if this asset is not a character, undo with Ctrl+Z.",
                "OK");
        }

        private static GameObject InstantiateAsset(string path, Transform parent)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            GameObject instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (instance == null) instance = UnityEngine.Object.Instantiate(asset);
            instance.transform.SetParent(parent, true);
            return instance;
        }

        private static void ExtractSafely(string zipPath, string destination)
        {
            Directory.CreateDirectory(destination);
            string fullRoot = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
            long expanded = 0;
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string output = Path.GetFullPath(Path.Combine(destination, entry.FullName));
                    if (!output.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Archive contains an unsafe path.");
                    expanded += entry.Length;
                    if (expanded > MaxExpandedBytesPerArchive)
                        throw new InvalidDataException("Archive expands beyond the 8 GB safety limit.");
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    entry.ExtractToFile(output, true);
                }
            }
        }

        private static bool Has(string value, params string[] tokens)
        {
            return tokens.Any(t => value.Contains(t));
        }
        private static string SafeName(string value)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
            return value.Replace(' ', '_');
        }
        private static Transform FindOrCreate(Transform parent, string name)
        {
            var found = parent.Find(name);
            if (found != null) return found;
            var go = new GameObject(name); go.transform.SetParent(parent); return go.transform;
        }
    }
}
#endif
