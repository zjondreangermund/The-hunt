#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheHunt.EditorTools
{
    public static class BlackthornGreyboxBuilder
    {
        private const string RootName = "BLACKTHORN_GREYBOX_GENERATED";

        [MenuItem("THE HUNT/World/Build Blackthorn Greybox")]
        public static void Build()
        {
            if (GameObject.Find(RootName) != null)
            {
                if (!EditorUtility.DisplayDialog("Blackthorn Greybox",
                    "A generated greybox already exists. Replace it?", "Replace", "Cancel"))
                    return;
                Object.DestroyImmediate(GameObject.Find(RootName));
            }

            GameObject root = new GameObject(RootName);
            CreateBlock(root.transform, "Ground", new Vector3(0f, -0.6f, 0f),
                new Vector3(100f, 1f, 100f), new Color(0.25f, 0.29f, 0.24f));

            // Central square and main streets.
            CreateBlock(root.transform, "Village Square", new Vector3(0f, 0.02f, 0f),
                new Vector3(22f, 0.12f, 22f), new Color(0.42f, 0.40f, 0.36f));
            CreateBlock(root.transform, "North Road", new Vector3(0f, 0.03f, 20f),
                new Vector3(5f, 0.14f, 22f), new Color(0.35f, 0.33f, 0.29f));
            CreateBlock(root.transform, "South Road", new Vector3(0f, 0.03f, -20f),
                new Vector3(5f, 0.14f, 22f), new Color(0.35f, 0.33f, 0.29f));
            CreateBlock(root.transform, "East Road", new Vector3(20f, 0.03f, 0f),
                new Vector3(22f, 0.14f, 5f), new Color(0.35f, 0.33f, 0.29f));
            CreateBlock(root.transform, "West Road", new Vector3(-20f, 0.03f, 0f),
                new Vector3(22f, 0.14f, 5f), new Color(0.35f, 0.33f, 0.29f));

            // District landmarks are deliberately simple blockouts, not final buildings.
            Landmark(root.transform, "Tavern", new Vector3(-18f, 2f, 12f), new Vector3(12f, 4f, 9f), new Color(0.42f, 0.22f, 0.12f));
            Landmark(root.transform, "Market", new Vector3(17f, 1.5f, 12f), new Vector3(12f, 3f, 8f), new Color(0.62f, 0.43f, 0.20f));
            Landmark(root.transform, "Blacksmith", new Vector3(18f, 2f, -13f), new Vector3(11f, 4f, 9f), new Color(0.30f, 0.32f, 0.34f));
            Landmark(root.transform, "Church", new Vector3(-18f, 3f, -14f), new Vector3(10f, 6f, 13f), new Color(0.55f, 0.55f, 0.52f));
            Landmark(root.transform, "Graveyard", new Vector3(-34f, 0.8f, -15f), new Vector3(12f, 1.6f, 15f), new Color(0.25f, 0.30f, 0.24f));
            Landmark(root.transform, "Forest Edge", new Vector3(0f, 1f, 39f), new Vector3(48f, 2f, 12f), new Color(0.18f, 0.30f, 0.18f));
            Landmark(root.transform, "Mine Entrance", new Vector3(34f, 1.8f, 37f), new Vector3(10f, 3.6f, 9f), new Color(0.25f, 0.25f, 0.25f));
            Landmark(root.transform, "Watermill", new Vector3(0f, 2f, -42f), new Vector3(12f, 4f, 10f), new Color(0.35f, 0.25f, 0.16f));

            GameObject well = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            well.name = "Stone Well Placeholder";
            well.transform.SetParent(root.transform);
            well.transform.position = new Vector3(0f, 0.8f, 0f);
            well.transform.localScale = new Vector3(2.2f, 0.8f, 2.2f);
            SetColor(well, new Color(0.55f, 0.55f, 0.52f));

            CreateSpawn(root.transform, "Player Spawn", new Vector3(0f, 1f, -7f));
            CreateSpawn(root.transform, "NPC Route - Square", new Vector3(4f, 0.2f, 4f));
            CreateSpawn(root.transform, "NPC Route - Tavern", new Vector3(-14f, 0.2f, 12f));
            CreateSpawn(root.transform, "NPC Route - Market", new Vector3(14f, 0.2f, 12f));
            CreateSpawn(root.transform, "NPC Route - Church", new Vector3(-17f, 0.2f, -8f));
            CreateSpawn(root.transform, "NPC Route - Forest", new Vector3(2f, 0.2f, 34f));

            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Blackthorn Greybox",
                "Greybox blockout created. Add/adjust NavMeshSurface, bake navigation, then test player and NPC movement. This is a layout prototype, not a finished map.",
                "OK");
        }

        private static void Landmark(Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            GameObject obj = CreateBlock(parent, name + " Blockout", position, size, color);
            obj.name = name + " Blockout";
        }

        private static GameObject CreateBlock(Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = position;
            obj.transform.localScale = size;
            SetColor(obj, color);
            return obj;
        }

        private static void CreateSpawn(Transform parent, string name, Vector3 position)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent);
            marker.transform.position = position;
            marker.AddComponent<SphereCollider>().isTrigger = true;
            marker.GetComponent<SphereCollider>().radius = 0.35f;
        }

        private static void SetColor(GameObject obj, Color color)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer == null) return;
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (material.shader == null) material.shader = Shader.Find("Standard");
            material.color = color;
            renderer.sharedMaterial = material;
        }
    }
}
#endif
