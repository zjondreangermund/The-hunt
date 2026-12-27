#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheHunt.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace TheHunt.Editor
{
    public static class PlayableVillagerBuilder
    {
        private const string SourceFolder = "Assets/_Project/Characters/Villagers";
        private const string OutputFolder = "Assets/_Project/Generated/PlayableVillagers";
        private const string RosterPath = OutputFolder + "/PlayableVillagerRoster.asset";
        private static readonly string[] CharacterNames = { "Curly Daydreamer", "Melvin the Mindful Marsling", "Shrugging Silas" };
        private static readonly string[] FileKeys = { "Curly_Daydreamer", "Melvin_the_Mindful_Marsling", "Shrugging_Silas" };

        [MenuItem("THE HUNT/Build Playable Villagers")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(SourceFolder))
            {
                EditorUtility.DisplayDialog("Villager models not found",
                    "Import the five FBX files into " + SourceFolder + " first.", "OK");
                return;
            }

            EnsureFolder("Assets/_Project/Generated");
            EnsureFolder(OutputFolder);
            var roster = AssetDatabase.LoadAssetAtPath<PlayableCharacterRoster>(RosterPath);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<PlayableCharacterRoster>();
                AssetDatabase.CreateAsset(roster, RosterPath);
            }
            roster.characters.Clear();

            for (int i = 0; i < FileKeys.Length; i++)
            {
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SourceFolder });
                string match = guids.Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileName(p).IndexOf(FileKeys[i], StringComparison.OrdinalIgnoreCase) >= 0
                        && Path.GetFileName(p).IndexOf("animated", StringComparison.OrdinalIgnoreCase) >= 0);

                if (string.IsNullOrEmpty(match))
                    match = guids.Select(AssetDatabase.GUIDToAssetPath)
                        .FirstOrDefault(p => Path.GetFileName(p).IndexOf(FileKeys[i], StringComparison.OrdinalIgnoreCase) >= 0);

                if (string.IsNullOrEmpty(match))
                {
                    Debug.LogWarning("THE HUNT: FBX not found for " + CharacterNames[i] + ". Expected filename containing " + FileKeys[i]);
                    continue;
                }

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(match);
                if (model == null) continue;

                var root = new GameObject(CharacterNames[i].Replace(" ", ""));
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);

                var animator = visual.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = visual.AddComponent<Animator>();
                animator.applyRootMotion = false;

                var capsule = root.AddComponent<CharacterController>();
                capsule.height = 1.75f;
                capsule.radius = 0.32f;
                capsule.center = new Vector3(0f, 0.9f, 0f);
                root.AddComponent<ThirdPersonPlayerController>();

                string prefabPath = OutputFolder + "/" + FileKeys[i] + "_Playable.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);

                roster.characters.Add(new PlayableCharacterRoster.Entry
                {
                    displayName = CharacterNames[i],
                    description = "A distinctive Blackthorn villager. Explore the village in this character.",
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)
                });
            }

            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            SetupScene(roster);
            Debug.Log("THE HUNT: Built " + roster.characters.Count + " playable villager prefabs. Review their imported rigs and animation clips before testing.");
            EditorUtility.DisplayDialog("Playable villagers created",
                "Created " + roster.characters.Count + " character prefabs and the selection screen in the active scene. Save the scene, then press Play.", "OK");
        }

        private static void SetupScene(PlayableCharacterRoster roster)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var existing = UnityEngine.Object.FindFirstObjectByType<PlayableCharacterSelect>();
            var host = existing != null ? existing.gameObject : new GameObject("Playable Character Select");
            var doc = host.GetComponent<UIDocument>();
            if (doc == null) doc = host.AddComponent<UIDocument>();

            string panelPath = OutputFolder + "/CharacterSelectPanelSettings.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            doc.panelSettings = panel;

            var select = host.GetComponent<PlayableCharacterSelect>();
            if (select == null) select = host.AddComponent<PlayableCharacterSelect>();
            var so = new SerializedObject(select);
            so.FindProperty("roster").objectReferenceValue = roster;
            var camera = Camera.main;
            so.FindProperty("gameplayCamera").objectReferenceValue = camera;
            if (camera != null)
                so.FindProperty("cameraFollow").objectReferenceValue = camera.GetComponent<TheHunt.Player.ThirdPersonCameraFollow>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var spawn = GameObject.Find("PlayerSpawnPoint");
            if (spawn == null)
            {
                spawn = new GameObject("PlayerSpawnPoint");
                if (camera != null) spawn.transform.position = camera.transform.position + camera.transform.forward * 3f;
            }
            so = new SerializedObject(select);
            so.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
