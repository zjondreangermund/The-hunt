#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheHunt.EditorTools
{
    /// <summary>
    /// One-click finishing pass for local Meshy FBX assets.
    /// Repairs material texture links, fits characters to real renderer bounds,
    /// replaces placeholder visuals while preserving NPC agents/schedules,
    /// and stages the werewolf away from the daytime villagers.
    /// </summary>
    public static class BlackthornMeshyFinisher
    {
        private const string ImportedRoot = "Assets/_Project/Art/Imported";
        private const string ScenePath = "Assets/_Project/Scenes/BlackthornVillage.unity";
        private const float HumanHeight = 1.75f;
        private const float WerewolfHeight = 2.25f;

        [MenuItem("THE HUNT/6 - Finish Meshy Models (Auto)")]
        public static void FinishAll()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("THE HUNT", "BlackthornVillage scene was not found. Build the village first.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var modelPaths = AssetDatabase.FindAssets("t:Model", new[] { ImportedRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".obj", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
                .Distinct().ToList();

            if (modelPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("THE HUNT", "No imported FBX/OBJ/GLB models were detected under Art/Imported.", "OK");
                return;
            }

            int materialsFixed = 0;
            foreach (string path in modelPaths)
                materialsFixed += RepairModelMaterials(path);

            GameObject village = GameObject.Find("BLACKTHORN_VILLAGE");
            if (village == null) village = new GameObject("BLACKTHORN_VILLAGE");

            Transform npcVisualRoot = FindOrCreate(village.transform, "08 - Meshy NPC Visuals");
            Transform wolfRoot = FindOrCreate(village.transform, "09 - Nightfang Werewolf");
            int villagersPlaced = 0;
            var report = new List<string>();

            PlaceHuman(modelPaths, "wandering_herbalist", "herbalist", "NPC Herbalist - Placeholder",
                new Vector3(-5f, 1f, 5f), npcVisualRoot, ref villagersPlaced, report);
            PlaceHuman(modelPaths, "peasant_man", "peasant", "NPC Farmer - Placeholder",
                new Vector3(5f, 1f, 5f), npcVisualRoot, ref villagersPlaced, report);
            PlaceHuman(modelPaths, "bram_tavern_keeper", "tavern_keeper", "NPC Merchant - Placeholder",
                new Vector3(8f, 1f, -5f), npcVisualRoot, ref villagersPlaced, report);

            string wolfPath = FindModel(modelPaths, "nightfang_wretch", "nightfang", "wretch");
            if (!string.IsNullOrEmpty(wolfPath))
            {
                GameObject wolf = FindSceneObject("Nightfang", "Wretch");
                if (wolf == null)
                {
                    wolf = InstantiateModel(wolfPath);
                    if (wolf != null) wolf.name = "Nightfang - Werewolf";
                }
                if (wolf != null)
                {
                    Undo.RegisterFullObjectHierarchyUndo(wolf, "Stage Nightfang Werewolf");
                    wolf.transform.SetParent(wolfRoot, true);
                    wolf.transform.position = new Vector3(0f, 0f, 34f);
                    wolf.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                    FitToHeight(wolf, WerewolfHeight, true);
                    RepairSceneInstanceMaterials(wolf, wolfPath);
                    report.Add("Nightfang: staged in forest approach and fitted to 2.25 m.");
                }
            }
            else report.Add("Nightfang: matching FBX was not found.");

            // Preserve existing Navigation/AI components; only hide temporary capsule renderers.
            HidePlaceholderVisual("NPC Farmer - Placeholder");
            HidePlaceholderVisual("NPC Herbalist - Placeholder");
            HidePlaceholderVisual("NPC Merchant - Placeholder");

            // Keep a valid light level for inspecting the imported PBR materials.
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                    light.intensity = Mathf.Clamp(light.intensity, 1.1f, 1.35f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.49f, 0.52f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = wolfRoot.gameObject;

            string summary = "FBX/model assets scanned: " + modelPaths.Count +
                "\nMaterials repaired: " + materialsFixed +
                "\nVillager visuals placed: " + villagersPlaced +
                "\n\n" + string.Join("\n", report);
            Debug.Log("[THE HUNT] " + summary);
            EditorUtility.DisplayDialog("Blackthorn Meshy Finish Complete", summary, "OK");
        }

        private static void PlaceHuman(List<string> paths, string primaryToken, string secondaryToken,
            string hostName, Vector3 fallbackPosition, Transform visualRoot, ref int placed, List<string> report)
        {
            string path = FindModel(paths, primaryToken, secondaryToken);
            if (string.IsNullOrEmpty(path))
            {
                report.Add(hostName + ": matching model not found.");
                return;
            }

            GameObject host = GameObject.Find(hostName);
            if (host == null)
            {
                host = new GameObject(hostName);
                host.transform.position = fallbackPosition;
            }

            // Reuse a previously placed visual if its source model matches; otherwise replace only our generated visual.
            Transform existingVisual = host.transform.Find("Meshy Visual");
            if (existingVisual != null) Undo.DestroyObjectImmediate(existingVisual.gameObject);

            GameObject visual = InstantiateModel(path);
            if (visual == null)
            {
                report.Add(hostName + ": model asset could not be instantiated.");
                return;
            }

            visual.name = "Meshy Visual";
            visual.transform.SetParent(host.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            visual.transform.localScale = Vector3.one;
            FitToHeight(visual, HumanHeight, false);
            RepairSceneInstanceMaterials(visual, path);

            var placeholder = host.GetComponent<MeshRenderer>();
            if (placeholder != null) placeholder.enabled = false;
            // Keep the placeholder collider/agent/schedule components; only its visible capsule is replaced.
            placed++;
            report.Add(hostName + ": " + Path.GetFileNameWithoutExtension(path) + " fitted to 1.75 m.");
        }

        private static int RepairModelMaterials(string modelPath)
        {
            string directory = Path.GetDirectoryName(modelPath).Replace("\\", "/");
            string modelName = Path.GetFileNameWithoutExtension(modelPath);
            var texturePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { directory })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();

            string albedoPath = texturePaths
                .Where(p => IsAlbedoCandidate(Path.GetFileNameWithoutExtension(p)))
                .OrderByDescending(p => AlbedoScore(Path.GetFileNameWithoutExtension(p), modelName))
                .Select(p => p).FirstOrDefault();
            string normalPath = texturePaths.FirstOrDefault(p =>
                Path.GetFileNameWithoutExtension(p).IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0);

            Texture2D albedo = string.IsNullOrEmpty(albedoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D normal = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (!string.IsNullOrEmpty(normalPath))
                ConfigureNormalMap(normalPath);

            var materials = new List<Material>();
            materials.AddRange(AssetDatabase.FindAssets("t:Material", new[] { directory })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null));
            materials.AddRange(AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>());
            int changed = 0;
            foreach (Material material in materials.Distinct())
            {
                bool modified = false;
                if (albedo != null)
                {
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
                    if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                    modified = true;
                }
                if (normal != null && material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                    modified = true;
                }
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.22f);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
                if (modified)
                {
                    EditorUtility.SetDirty(material);
                    changed++;
                }
            }
            return changed;
        }

        private static void RepairSceneInstanceMaterials(GameObject instance, string modelPath)
        {
            string directory = Path.GetDirectoryName(modelPath).Replace("\\", "/");
            string modelName = Path.GetFileNameWithoutExtension(modelPath);
            var texturePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { directory })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            string albedoPath = texturePaths
                .Where(p => IsAlbedoCandidate(Path.GetFileNameWithoutExtension(p)))
                .OrderByDescending(p => AlbedoScore(Path.GetFileNameWithoutExtension(p), modelName))
                .FirstOrDefault();
            string normalPath = texturePaths.FirstOrDefault(p =>
                Path.GetFileNameWithoutExtension(p).IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0);
            var albedo = string.IsNullOrEmpty(albedoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            var normal = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    Material source = shared[i];
                    if (source == null) continue;
                    Material material = new Material(source);
                    material.name = source.name + " - Blackthorn";
                    if (albedo != null)
                    {
                        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
                        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
                        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                    }
                    if (normal != null && material.HasProperty("_BumpMap"))
                    {
                        material.SetTexture("_BumpMap", normal);
                        material.EnableKeyword("_NORMALMAP");
                    }
                    if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.22f);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
                    shared[i] = material;
                }
                renderer.sharedMaterials = shared;
            }
        }

        private static void ConfigureNormalMap(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType == TextureImporterType.NormalMap) return;
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
        }

        private static bool IsAlbedoCandidate(string name)
        {
            string n = name.ToLowerInvariant();
            return !n.Contains("normal") && !n.Contains("roughness") &&
                   !n.Contains("metallic") && !n.Contains("occlusion") &&
                   !n.Contains("_ao") && !n.Contains("height") &&
                   !n.Contains("displacement");
        }

        private static int AlbedoScore(string name, string modelName)
        {
            string n = name.ToLowerInvariant();
            string m = modelName.ToLowerInvariant();
            int score = 0;
            if (n == m) score += 100;
            if (n.Contains("texture")) score += 30;
            if (n.Contains("basecolor") || n.Contains("albedo") || n.Contains("diffuse")) score += 20;
            if (n.Contains("normal") || n.Contains("roughness") || n.Contains("metallic")) score -= 100;
            return score;
        }

        private static string FindModel(List<string> paths, params string[] tokens)
        {
            return paths.Where(p => tokens.Any(t =>
                    p.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderByDescending(p => tokens.Max(t =>
                    p.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0 ? t.Length : 0))
                .FirstOrDefault();
        }

        private static GameObject InstantiateModel(string path)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            GameObject instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (instance == null) instance = UnityEngine.Object.Instantiate(asset);
            return instance;
        }

        private static void FitToHeight(GameObject root, float targetHeight, bool moveFeetToGround)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0.000001f).ToArray();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            if (bounds.size.y < 0.00001f) return;

            float factor = targetHeight / bounds.size.y;
            root.transform.localScale *= factor;

            renderers = root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0.000001f).ToArray();
            bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            if (moveFeetToGround)
            {
                Vector3 p = root.transform.position;
                p.y -= bounds.min.y;
                root.transform.position = p;
            }
            else
            {
                Vector3 p = root.transform.localPosition;
                p.y -= bounds.min.y - root.transform.parent.position.y;
                root.transform.localPosition = p;
            }
        }

        private static void HidePlaceholderVisual(string name)
        {
            GameObject host = GameObject.Find(name);
            if (host == null) return;
            var renderer = host.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = false;
        }

        private static GameObject FindSceneObject(params string[] tokens)
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(go => go.scene.IsValid() && tokens.All(t =>
                    go.name.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(go => go.transform.parent == null ? 0 : 1)
                .FirstOrDefault();
        }

        private static Transform FindOrCreate(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            if (found != null) return found;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
#endif
