#if UNITY_EDITOR
using System;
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
                EditorUtility.DisplayDialog("Villager models not found", "Import the five FBX files into " + SourceFolder + " first.", "OK");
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

            string[] modelPaths = AssetDatabase.FindAssets("t:Model", new[] { SourceFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();

            for (int i = 0; i < FileKeys.Length; i++)
            {
                string match = modelPaths.FirstOrDefault(p =>
                    Path.GetFileName(p).IndexOf(FileKeys[i], StringComparison.OrdinalIgnoreCase) >= 0 &&
                    Path.GetFileName(p).IndexOf("animated", StringComparison.OrdinalIgnoreCase) >= 0);
                if (string.IsNullOrEmpty(match))
                    match = modelPaths.FirstOrDefault(p => Path.GetFileName(p).IndexOf(FileKeys[i], StringComparison.OrdinalIgnoreCase) >= 0);

                if (string.IsNullOrEmpty(match))
                {
                    Debug.LogWarning("THE HUNT: FBX not found for " + CharacterNames[i] + ". Expected filename containing " + FileKeys[i]);
                    continue;
                }

                // Meshy character FBXs were imported without an Avatar. Generate a Humanoid
                // Avatar from the model before creating the runtime Animator Controller.
                var modelImporter = AssetImporter.GetAtPath(match) as ModelImporter;
                if (modelImporter != null &&
                    (modelImporter.animationType != ModelImporterAnimationType.Human ||
                     modelImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel))
                {
                    modelImporter.animationType = ModelImporterAnimationType.Human;
                    modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    modelImporter.optimizeGameObjects = false;
                }

                // Locomotion clips must loop. Without Loop Time, imported walk/run
                // animations play once (often only a couple of steps) while the
                // CharacterController continues moving, which looks like skating.
                ModelImporterClipAnimation[] clipSettings = modelImporter.clipAnimations;
                if (clipSettings == null || clipSettings.Length == 0)
                    clipSettings = modelImporter.defaultClipAnimations;

                bool changedLoopSettings = false;
                foreach (var clip in clipSettings)
                {
                    string clipName = clip.name.ToLowerInvariant();
                    bool locomotion = clipName.Contains("walk") || clipName.Contains("run") ||
                                      clipName.Contains("sprint") || clipName.Contains("jog");
                    if (locomotion && (!clip.loopTime || !clip.loopPose))
                    {
                        clip.loopTime = true;
                        clip.loopPose = true;
                        changedLoopSettings = true;
                    }
                }

                if (changedLoopSettings || modelImporter.importSettingsMissing)
                {
                    modelImporter.clipAnimations = clipSettings;
                    modelImporter.SaveAndReimport();
                    Debug.Log("THE HUNT: Reimported " + Path.GetFileName(match) +
                        " with looping locomotion clips and Humanoid Avatar generation. Check the FBX Rig tab if mapping is invalid.");
                }

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(match);
                if (model == null) continue;

                var clips = AssetDatabase.LoadAllAssetsAtPath(match).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                string controllerPath = OutputFolder + "/" + FileKeys[i] + "_Animator.controller";
                var animatorController = BuildAnimatorController(controllerPath, clips);

                var root = new GameObject(CharacterNames[i].Replace(" ", ""));
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                FitVisualToGroundedCharacter(root.transform, visual.transform, 1.75f);

                var animator = visual.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = visual.AddComponent<Animator>();
                if (animator.avatar == null)
                {
                    var sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(match).OfType<Avatar>().FirstOrDefault();
                    if (sourceAvatar != null) animator.avatar = sourceAvatar;
                }
                animator.runtimeAnimatorController = animatorController;
                animator.applyRootMotion = false;
                if (animator.avatar == null)
                    Debug.LogWarning("THE HUNT: " + CharacterNames[i] + " has no imported Avatar. Check the FBX Rig tab and set Animation Type to Humanoid or Generic as appropriate.");
                else
                    FitVisualToAvatarFeet(root.transform, visual.transform, animator);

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
            Debug.Log("THE HUNT: Built " + roster.characters.Count + " playable villagers. Check the console for any missing FBX or animation warnings.");
            EditorUtility.DisplayDialog("Playable villagers created",
                "Created " + roster.characters.Count + " character prefabs and added the selection screen to the active scene. Save the scene, then press Play.", "OK");
        }

        private static void FitVisualToGroundedCharacter(Transform characterRoot, Transform visualRoot, float targetHeight)
        {
            var renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("THE HUNT: No renderers found while fitting " + visualRoot.name + ".");
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y <= 0.001f) return;

            float scale = targetHeight / bounds.size.y;
            visualRoot.localScale *= scale;

            renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            // Move the visual mesh so the lowest visible point rests on the character root's ground plane.
            // Bounds.min is a world-space AABB corner, so correct the visual using
            // its actual world-space lowest point rather than inverse-transforming that corner.
            float worldFootOffset = bounds.min.y - characterRoot.position.y;
            float verticalScale = Mathf.Max(0.0001f, characterRoot.lossyScale.y);
            visualRoot.localPosition += Vector3.up * (-worldFootOffset / verticalScale);
        }


        private static void FitVisualToAvatarFeet(Transform characterRoot, Transform visualRoot, Animator animator)
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                return;

            Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (leftFoot == null || rightFoot == null)
            {
                Debug.LogWarning("THE HUNT: Could not find both humanoid foot bones on " + visualRoot.name + ".");
                return;
            }

            float lowestFoot = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
            float correction = characterRoot.position.y - lowestFoot + 0.025f;
            visualRoot.position += Vector3.up * correction;
            Debug.Log("THE HUNT: Ground-aligned " + visualRoot.name + " using humanoid foot bones (offset " +
                      correction.ToString("F3") + "m).");
        }

        private static AnimatorController BuildAnimatorController(string path, AnimationClip[] clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.parameters = new AnimatorControllerParameter[0];
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var machine = controller.layers[0].stateMachine;
            machine.states = new ChildAnimatorState[0];
            var state = machine.AddState("Locomotion");
            state.writeDefaultValues = true;

            if (clips.Length == 0)
            {
                Debug.LogWarning("THE HUNT: No animation clips were embedded in " + path + ". The character will need animation clips before it can animate.");
                return controller;
            }

            Debug.Log("THE HUNT: Animation clips for " + Path.GetFileName(path) + ": " +
                string.Join(", ", clips.Select(c => c.name)));

            AnimationClip idle = FindLocomotionClip(clips, "idle", "stand") ?? clips[0];
            AnimationClip walk = FindLocomotionClip(clips, "walking", "walk", "move") ?? idle;
            AnimationClip run = FindLocomotionClip(clips, "running", "run_fast", "sprint", "run") ?? walk;

            if (walk == idle || run == walk)
                Debug.LogWarning("THE HUNT: " + Path.GetFileName(path) +
                    " does not contain distinct idle/walk/run clips. It will not show proper locomotion until the FBX includes those animations.");

            var blend = new BlendTree
            {
                name = "Villager Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            blend.AddChild(idle, 0f);
            if (walk != idle) blend.AddChild(walk, 0.5f);
            if (run != walk) blend.AddChild(run, 1f);
            AssetDatabase.AddObjectToAsset(blend, controller);
            state.motion = blend;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip FindLocomotionClip(AnimationClip[] clips, params string[] terms)
        {
            return clips
                .Where(c => terms.Any(term => c.name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(c =>
                {
                    string n = c.name.ToLowerInvariant();
                    int penalty = 0;
                    if (n.Contains("turn")) penalty += 100;
                    if (n.Contains("backward")) penalty += 80;
                    if (n.Contains("crouch")) penalty += 50;
                    return penalty;
                })
                .FirstOrDefault();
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
            var camera = Camera.main;
            if (camera != null)
            {
                var follow = camera.GetComponent<ThirdPersonCameraFollow>();
                if (follow == null) follow = camera.gameObject.AddComponent<ThirdPersonCameraFollow>();
                var cameraSerialized = new SerializedObject(follow);
                cameraSerialized.FindProperty("target").objectReferenceValue = null;
                cameraSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var so = new SerializedObject(select);
            so.FindProperty("roster").objectReferenceValue = roster;
            so.FindProperty("gameplayCamera").objectReferenceValue = camera;
            so.FindProperty("cameraFollow").objectReferenceValue = camera != null ? camera.GetComponent<ThirdPersonCameraFollow>() : null;
            var spawn = GameObject.Find("PlayerSpawnPoint");
            if (spawn == null) spawn = new GameObject("PlayerSpawnPoint");
            if (camera != null && spawn.transform.position == Vector3.zero)
                spawn.transform.position = camera.transform.position + camera.transform.forward * 3f;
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
