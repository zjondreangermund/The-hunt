#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;

namespace TheHunt.EditorTools
{
    /// <summary>
    /// Replaces the flat test pads and clustered house collection with a continuous,
    /// walkable Blackthorn landscape, a connected road network and distributed buildings.
    /// </summary>
    public static class BlackthornWorldBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/BlackthornVillage.unity";
        private const string ImportedRoot = "Assets/_Project/Art/Imported";
        private const string WorldRootName = "07 - Continuous World";
        private const string RoadRootName = "10 - Connected Road Network";
        private const float WorldSize = 220f;
        private const float TerrainBase = 0f;

        [MenuItem("THE HUNT/7 - Build Continuous Blackthorn World")]
        public static void BuildWorld()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Blackthorn World", "Build Blackthorn Village first.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject village = GameObject.Find("BLACKTHORN_VILLAGE");
            if (village == null) village = new GameObject("BLACKTHORN_VILLAGE");

            Transform worldRoot = GetOrCreate(village.transform, WorldRootName);
            Transform roadRoot = GetOrCreate(village.transform, RoadRootName);
            ClearChildren(worldRoot);
            ClearChildren(roadRoot);

            // Disable the original flat floor and all greybox district blocks, preserving their hierarchy
            // and NPC destination transforms. The new Terrain and road mesh become the walkable world.
            DisableNamedGeometry("Playable Ground");
            DisableNamedGeometry("Central Square");
            DisableNamedGeometry("North Road");
            DisableNamedGeometry("South Road");
            DisableNamedGeometry("East Road");
            DisableNamedGeometry("West Road");
            DisableNamedGeometry("Forest Track");
            DisableNamedGeometry("Mill Track");
            DisableNamedGeometry("River");
            DisableBlockoutDistricts();

            Terrain terrain = CreateLandscape(worldRoot);
            Material roadMaterial = MakeMaterial("Blackthorn - Packed Earth Roads", new Color(0.24f, 0.19f, 0.13f));
            Material squareMaterial = MakeMaterial("Blackthorn - Village Square Stone", new Color(0.34f, 0.33f, 0.29f));
            Material riverMaterial = MakeMaterial("Blackthorn - River", new Color(0.10f, 0.25f, 0.29f));

            // A broad central square and connected, gently curving roads create a coherent town plan.
            CreateSquare(roadRoot, squareMaterial);
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(0,0.16f,9), new Vector3(0,0.16f,20), new Vector3(4,0.16f,36),
                new Vector3(15,0.16f,52), new Vector3(30,0.16f,67), new Vector3(50,0.16f,78)
            }, 6f, "North Road");
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(0,0.16f,-9), new Vector3(-2,0.16f,-24), new Vector3(-12,0.16f,-39),
                new Vector3(-25,0.16f,-54), new Vector3(-42,0.16f,-68)
            }, 6f, "South Road");
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(9,0.16f,0), new Vector3(24,0.16f,-2), new Vector3(40,0.16f,-10),
                new Vector3(55,0.16f,-22), new Vector3(70,0.16f,-40)
            }, 6f, "East Road");
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(-9,0.16f,0), new Vector3(-24,0.16f,3), new Vector3(-40,0.16f,12),
                new Vector3(-55,0.16f,26), new Vector3(-68,0.16f,44)
            }, 6f, "West Road");
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(-2,0.16f,-40), new Vector3(5,0.16f,-55), new Vector3(18,0.16f,-68),
                new Vector3(34,0.16f,-78)
            }, 5f, "Mill Lane");
            CreateRoad(roadRoot, roadMaterial, new Vector3[] {
                new Vector3(4,0.16f,35), new Vector3(-12,0.16f,48), new Vector3(-29,0.16f,57),
                new Vector3(-47,0.16f,60)
            }, 5f, "Forest Lane");

            CreateRiver(roadRoot, riverMaterial);

            // The Houses Collection export is a combined diorama-like cluster, not a single house.
            // Remove its generated instance instead of placing that whole cluster on one plot.
            RemoveGeneratedHouseCollection();
            string townPath = FindModel("medieval_houses_collection", "medievalhousescollection");
            if (!string.IsNullOrEmpty(townPath))
                PlaceTownCollection(worldRoot, townPath);
            else
                Debug.LogWarning("[THE HUNT] Medieval Houses Collection town asset was not found; continuing with individual houses.");

            string housePath = FindModel("eldorvillagehouse3d", "eldor_village_house");
            if (!string.IsNullOrEmpty(housePath))
                PlaceDistributedHouses(worldRoot, housePath);
            else
                Debug.LogWarning("[THE HUNT] Eldor Village House FBX was not found. Landscape and roads were still built.");

            // Reposition the main landmarks and NPC destinations to the new connected world.
            MoveObject("Meshy - Stone Well", new Vector3(0f, 0.2f, 0f), 0f);
            // The supplied Meshy stone well FBX is lying on its side; correct its import axis.
            CorrectModelAxis("Meshy - Stone Well", -90f);
            MoveObject("NPC Destination - Square", new Vector3(4f, 0.2f, 4f), 0f);
            MoveObject("NPC Destination - Tavern", new Vector3(-16f, 0.2f, 12f), 0f);
            MoveObject("NPC Destination - Market", new Vector3(16f, 0.2f, 12f), 0f);
            MoveObject("NPC Destination - Church Path", new Vector3(-18f, 0.2f, -13f), 0f);
            MoveObject("NPC Destination - Forest Path", new Vector3(-42f, 0.2f, 48f), 0f);
            MoveObject("NPC Destination - Blacksmith", new Vector3(42f, 0.2f, -12f), 0f);
            MoveObject("NPC Destination - Watermill", new Vector3(12f, 0.2f, -68f), 0f);

            // Place the hostile creature away from the village centre, at the forest edge.
            GameObject wolf = FindSceneObject("Nightfang", "Wretch");
            if (wolf != null) wolf.transform.position = new Vector3(-50f, 0f, 72f);

            // Extend the existing NavMesh surface over the new Terrain and connected roads.
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface != null)
            {
                surface.collectObjects = CollectObjects.All;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();
            }

            // Ensure a camera framing the expanded world does not remain clipped by the old greybox.
            var camera = Camera.main;
            if (camera != null) camera.farClipPlane = 450f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = worldRoot.gameObject;
            EditorUtility.DisplayDialog("Blackthorn World Built",
                "Blackthorn is now a continuous 220 x 220 landscape with connected winding roads, a central square, a river corridor and distributed house plots. The clustered Medieval Houses Collection instance has been removed from the scene; its source FBX remains untouched.\n\nInspect the house spacing, terrain and NavMesh before adding final details.",
                "OK");
        }

        private static Terrain CreateLandscape(Transform parent)
        {
            const int resolution = 513;
            var data = new TerrainData();
            data.heightmapResolution = resolution;
            data.size = new Vector3(WorldSize, 18f, WorldSize);
            float[,] heights = new float[resolution, resolution];

            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                float nx = (float)x / (resolution - 1);
                float nz = (float)z / (resolution - 1);
                float wx = (nx - 0.5f) * WorldSize;
                float wz = (nz - 0.5f) * WorldSize;
                float edge = Mathf.Clamp01(Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) / 110f);
                float rolling = Mathf.PerlinNoise(nx * 3.4f + 11.3f, nz * 3.4f + 4.7f) * 2.1f;
                float detail = Mathf.PerlinNoise(nx * 11f, nz * 11f) * 0.45f;
                float hillRise = Mathf.SmoothStep(0f, 1f, edge) * 5.0f;
                // Keep the settlement readable and relatively level, with rolling ground toward the edges.
                float settlementFlatten = 1f - Mathf.SmoothStep(24f, 62f, Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)));
                float h = (rolling + detail + hillRise) * (1f - settlementFlatten * 0.88f);
                heights[z, x] = Mathf.Clamp01((h + TerrainBase) / data.size.y);
            }

            data.SetHeights(0, 0, heights);
            const string terrainDataPath = "Assets/_Project/Generated/BlackthornTerrainData.asset";
            TerrainData existingData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainDataPath);
            if (existingData != null) AssetDatabase.DeleteAsset(terrainDataPath);
            AssetDatabase.CreateAsset(data, terrainDataPath);
            AssetDatabase.SaveAssets();
            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Blackthorn - Continuous Sculpted Landscape";
            terrainObject.transform.SetParent(parent, false);
            terrainObject.transform.position = new Vector3(-WorldSize * 0.5f, 0f, -WorldSize * 0.5f);
            terrainObject.GetComponent<Terrain>().heightmapPixelError = 8;
            terrainObject.GetComponent<Terrain>().basemapDistance = 500f;
            terrainObject.GetComponent<Terrain>().drawInstanced = true;
            return terrainObject.GetComponent<Terrain>();
        }

        private static void CreateSquare(Transform parent, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Central Square - Paved";
            go.transform.SetParent(parent, false);
            float groundY = SampleGroundY(Vector3.zero);
            go.transform.position = new Vector3(0f, groundY + 0.13f, 0f);
            go.transform.localScale = new Vector3(27f, 0.22f, 27f);
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateRoad(Transform parent, Material material, Vector3[] points, float width, string name)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < points.Length; i++)
            {
                points[i].y = SampleGroundY(points[i]) + 0.13f;
                Vector3 tangent;
                if (i == 0) tangent = (points[1] - points[0]).normalized;
                else if (i == points.Length - 1) tangent = (points[i] - points[i - 1]).normalized;
                else tangent = (points[i + 1] - points[i - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized * (width * 0.5f);
                vertices.Add(points[i] - side);
                vertices.Add(points[i] + side);
                if (i > 0)
                {
                    int a = (i - 1) * 2;
                    triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(a + 2); triangles.Add(a + 3);
                }
            }
            var mesh = new Mesh();
            mesh.name = name + " Mesh";
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }

        private static float SampleGroundY(Vector3 position)
        {
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            return terrain != null ? terrain.SampleHeight(position) + terrain.transform.position.y : 0f;
        }

        private static void CreateRiver(Transform parent, Material material)
        {
            CreateRoad(parent, material, new Vector3[] {
                new Vector3(86f,0.08f,-100f), new Vector3(76f,0.08f,-72f),
                new Vector3(82f,0.08f,-42f), new Vector3(72f,0.08f,-12f),
                new Vector3(79f,0.08f,18f), new Vector3(67f,0.08f,48f),
                new Vector3(72f,0.08f,78f), new Vector3(60f,0.08f,110f)
            }, 8f, "River - Winding Water Channel");
        }

        private static void PlaceTownCollection(Transform parent, string path)
        {
            GameObject town = InstantiateModel(path);
            if (town == null) return;
            town.name = "Blackthorn - Medieval Small Town";
            town.transform.SetParent(parent, false);
            town.transform.position = new Vector3(0f, 0f, 48f);
            // Correct the same FBX axis orientation as the individual Meshy buildings.
            town.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            FitWidth(town, 46f);
            FitToTerrain(town);
            AddBuildingColliders(town);
        }

        private static void FitWidth(GameObject root, float targetWidth)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            float width = Mathf.Max(bounds.size.x, bounds.size.z);
            if (width > 0.001f) root.transform.localScale *= targetWidth / width;
        }

        private static void FitToTerrain(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            Vector3 position = root.transform.position;
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            float groundY = terrain != null ? terrain.SampleHeight(position) + terrain.transform.position.y : 0f;
            position.y += groundY - bounds.min.y;
            root.transform.position = position;
        }

        private static void PlaceDistributedHouses(Transform parent, string path)
        {
            // One validated house asset is reused as a first-pass village kit.
            // Locations form neighbourhoods along the road network, not a single stacked cluster.
            Vector3[] positions = {
                new Vector3(-31f,0f,18f), new Vector3(-42f,0f,29f),
                new Vector3(31f,0f,18f), new Vector3(43f,0f,29f),
                new Vector3(-30f,0f,-27f), new Vector3(-44f,0f,-39f),
                new Vector3(31f,0f,-27f), new Vector3(44f,0f,-39f),
                new Vector3(-68f,0f,49f), new Vector3(53f,0f,63f)
            };
            float[] rotations = { 0f, 24f, 180f, 155f, 0f, 28f, 180f, 150f, 55f, -35f };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject house = InstantiateModel(path);
                if (house == null) continue;
                house.name = "Blackthorn House " + (i + 1).ToString("00");
                house.transform.SetParent(parent, false);
                house.transform.position = positions[i];
                // Meshy FBX buildings are authored with their vertical axis on the FBX X axis.
                // Apply the -90 degree import-axis correction before the per-house yaw.
                house.transform.rotation = Quaternion.Euler(-90f, rotations[i], 0f);
                FitHeight(house, 5.2f);
                AddBuildingColliders(house);
            }
        }

        private static void FitHeight(GameObject root, float targetHeight)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            if (b.size.y < 0.001f) return;
            root.transform.localScale *= targetHeight / b.size.y;
            renderers = root.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            Vector3 p = root.transform.position;
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            float groundY = terrain != null ? terrain.SampleHeight(p) + terrain.transform.position.y : 0f;
            p.y += groundY - b.min.y;
            root.transform.position = p;
        }

        private static void AddBuildingColliders(GameObject root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var existing = filter.GetComponent<Collider>();
                if (existing != null) continue;
                var box = filter.gameObject.AddComponent<BoxCollider>();
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
            }
        }

        private static void RemoveGeneratedHouseCollection()
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(g => g.scene.IsValid() && g.name.IndexOf("Meshy - Medieval Houses Collection", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToArray())
                Undo.DestroyObjectImmediate(go);
            DisableNamedGeometry("Residential House A");
            DisableNamedGeometry("Residential House B");
        }

        private static string FindModel(params string[] tokens)
        {
            return AssetDatabase.FindAssets("t:Model", new[] { ImportedRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => tokens.Any(t => p.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderByDescending(p => tokens.Max(t => p.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0 ? t.Length : 0))
                .FirstOrDefault();
        }

        private static GameObject InstantiateModel(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            var instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            return instance != null ? instance : UnityEngine.Object.Instantiate(asset);
        }

        private static void CorrectModelAxis(string name, float xRotation)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(xRotation, 0f, 0f);
        }

        private static void MoveObject(string name, Vector3 position, float yaw)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void DisableNamedGeometry(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }

        private static void DisableBlockoutDistricts()
        {
            GameObject root = GameObject.Find("02 - District Blockouts");
            if (root == null) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }

        private static void ClearChildren(Transform root)
        {
            foreach (Transform child in root.Cast<Transform>().ToArray())
                Undo.DestroyObjectImmediate(child.gameObject);
        }

        private static Transform GetOrCreate(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string folder = "Assets/_Project/Generated/Materials";
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Generated"))
                AssetDatabase.CreateFolder("Assets/_Project", "Generated");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project/Generated", "Materials");
            string safe = name.Replace(" ", "_");
            string path = folder + "/" + safe + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject FindSceneObject(params string[] tokens)
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .FirstOrDefault(go => go.scene.IsValid() && tokens.All(t =>
                    go.name.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0));
        }
    }
}
#endif
