#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using TheHunt.AI;

namespace TheHunt.EditorTools
{
    /// <summary>
    /// Integrates Meshy/Mixamo rigged FBXs into existing Blackthorn NPC hosts.
    /// The rigged character FBX supplies both the visible skinned mesh and Avatar.
    /// The animation FBX supplies clips and must copy the character Avatar.
    /// </summary>
    public static class BlackthornNpcRiggingSetup
    {
        private const string Root = "Assets/_Project/Art/Imported/Rigged";
        private const string Output = "Assets/_Project/Art/AnimationControllers";

        [MenuItem("THE HUNT/8 - Configure Rigged NPC Animations")]
        public static void ConfigureAll()
        {
            if (!AssetDatabase.IsValidFolder(Root))
            {
                EditorUtility.DisplayDialog("NPC Rigging Setup", "Rigged character folders were not found under " + Root + ".", "OK");
                return;
            }

            EnsureFolder(Output);
            int configured = 0, skipped = 0;
            foreach (string folder in AssetDatabase.GetSubFolders(Root))
            {
                string character = Path.GetFileName(folder);
                string[] models = AssetDatabase.FindAssets("t:Model", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)).ToArray();

                string basePath = models.FirstOrDefault(p =>
                    NameHas(Path.GetFileNameWithoutExtension(p), "character", "rigged", "skin", "base"));
                if (basePath == null) basePath = models.FirstOrDefault(HasSkinnedMesh);
                if (basePath == null)
                {
                    Debug.LogWarning("[THE HUNT] " + character + ": no skinned character FBX found.");
                    skipped++; continue;
                }

                ModelImporter baseImporter = AssetImporter.GetAtPath(basePath) as ModelImporter;
                if (baseImporter == null) { skipped++; continue; }
                if (baseImporter.animationType != ModelImporterAnimationType.Human ||
                    baseImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    baseImporter.animationType = ModelImporterAnimationType.Human;
                    baseImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    baseImporter.importAnimation = true;
                    baseImporter.SaveAndReimport();
                }

                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(basePath).OfType<Avatar>()
                    .FirstOrDefault(a => a != null && a.isValid && a.isHuman);
                if (avatar == null)
                {
                    Debug.LogWarning("[THE HUNT] " + character + ": character FBX has no valid Humanoid Avatar.");
                    skipped++; continue;
                }

                AnimationClip idle = null, walk = null, run = null;
                foreach (string animationPath in models.Where(p => p != basePath))
                {
                    ModelImporter importer = AssetImporter.GetAtPath(animationPath) as ModelImporter;
                    if (importer != null && (importer.animationType != ModelImporterAnimationType.Human ||
                        importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther || importer.sourceAvatar != avatar))
                    {
                        importer.animationType = ModelImporterAnimationType.Human;
                        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                        importer.sourceAvatar = avatar;
                        importer.importAnimation = true;
                        importer.SaveAndReimport();
                    }

                    foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(animationPath).OfType<AnimationClip>())
                    {
                        if (clip == null || clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)) continue;
                        if (idle == null && NameHas(clip.name, "idle", "breath", "standing")) idle = clip;
                        if (walk == null && NameHas(clip.name, "walk", "walking", "locomotion")) walk = clip;
                        if (run == null && NameHas(clip.name, "running", "run")) run = clip;
                    }
                }

                if (idle == null || walk == null)
                {
                    Debug.LogWarning("[THE HUNT] " + character + ": Idle and Walking clips are required. Found idle=" + (idle != null) + ", walk=" + (walk != null));
                    skipped++; continue;
                }

                AnimatorController controller = BuildController(character, idle, walk, run);
                IntegrateIntoScene(character, basePath, avatar, controller);
                configured++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("NPC Rigging Setup",
                "Integrated characters: " + configured + "\nSkipped: " + skipped +
                "\n\nCheck the Console for any missing Avatar or animation clips. Test in Play mode before adding more NPCs.", "OK");
        }

        private static AnimatorController BuildController(string character, AnimationClip idle, AnimationClip walk, AnimationClip run)
        {
            string controllerPath = Output + "/" + character + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idleState = machine.AddState("Idle");
            AnimatorState walkState = machine.AddState("Walk");
            idleState.motion = idle;
            walkState.motion = walk;
            idleState.writeDefaultValues = false;
            walkState.writeDefaultValues = false;
            machine.defaultState = idleState;

            AnimatorStateTransition idleToWalk = idleState.AddTransition(walkState);
            idleToWalk.hasExitTime = false; idleToWalk.duration = 0.18f;
            idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.12f, "Speed");
            AnimatorStateTransition walkToIdle = walkState.AddTransition(idleState);
            walkToIdle.hasExitTime = false; walkToIdle.duration = 0.2f;
            walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");

            if (run != null)
            {
                AnimatorState runState = machine.AddState("Run");
                runState.motion = run;
                runState.writeDefaultValues = false;
                AnimatorStateTransition walkToRun = walkState.AddTransition(runState);
                walkToRun.hasExitTime = false; walkToRun.duration = 0.16f;
                walkToRun.AddCondition(AnimatorConditionMode.Greater, 0.68f, "Speed");
                AnimatorStateTransition runToWalk = runState.AddTransition(walkState);
                runToWalk.hasExitTime = false; runToWalk.duration = 0.18f;
                runToWalk.AddCondition(AnimatorConditionMode.Less, 0.58f, "Speed");
                AnimatorStateTransition runToIdle = runState.AddTransition(idleState);
                runToIdle.hasExitTime = false; runToIdle.duration = 0.2f;
                runToIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");
            }
            return controller;
        }

        private static void IntegrateIntoScene(string character, string basePath, Avatar avatar, AnimatorController controller)
        {
            string lower = character.ToLowerInvariant();
            string hostName = lower.Contains("peasant") ? "NPC Farmer - Placeholder" :
                (lower.Contains("bram") || lower.Contains("tavern")) ? "NPC Merchant - Placeholder" :
                lower.Contains("herbal") ? "NPC Herbalist - Placeholder" : null;
            if (hostName == null) { Debug.Log("[THE HUNT] " + character + ": controller created; no matching scene NPC host."); return; }

            GameObject host = GameObject.Find(hostName);
            if (host == null) { Debug.LogWarning("[THE HUNT] Scene host not found: " + hostName); return; }

            // Replace the previous static visual with the actual skinned FBX that owns this Avatar.
            foreach (Transform child in host.transform.Cast<Transform>()
                .Where(t => t.name == "Meshy Visual" || t.name.StartsWith("Rigged Visual", StringComparison.OrdinalIgnoreCase)).ToArray())
                Undo.DestroyObjectImmediate(child.gameObject);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            if (prefab == null) { Debug.LogWarning("[THE HUNT] Could not load " + basePath); return; }
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (visual == null) visual = UnityEngine.Object.Instantiate(prefab);
            Undo.RegisterCreatedObjectUndo(visual, "Integrate rigged NPC visual");
            visual.name = "Rigged Visual - " + character;
            visual.transform.SetParent(host.transform, false);
            visual.transform.localPosition = Vector3.zero;
            // FBX models are already converted to Unity's Y-up coordinate system by the importer.
            // Applying the old Meshy static-model -90 degree correction here tips the rig onto its back.
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Animator animator = visual.GetComponentInChildren<Animator>(true);
            if (animator == null) animator = visual.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            FitToHeight(visual, 1.75f);
            VillageNpcAnimationDriver driver = host.GetComponent<VillageNpcAnimationDriver>();
            if (driver == null) driver = Undo.AddComponent<VillageNpcAnimationDriver>(host);
            driver.SetAnimator(animator);
            Debug.Log("[THE HUNT] " + hostName + " now uses rigged skinned visual and " + controller.name + ".");
        }

        private static void FitToHeight(GameObject target, float targetHeight)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y <= 0.001f) return;
            float factor = targetHeight / bounds.size.y;
            target.transform.localScale *= factor;
            renderers = target.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            target.transform.position += Vector3.up * (target.transform.position.y - bounds.min.y);
        }

        private static bool HasSkinnedMesh(string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return model != null && model.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
        }

        private static bool NameHas(string value, params string[] tokens)
        {
            return tokens.Any(t => value.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
