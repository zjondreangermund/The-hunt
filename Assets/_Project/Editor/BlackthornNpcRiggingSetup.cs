#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TheHunt.EditorTools
{
    /// <summary>
    /// Finalizes externally auto-rigged character FBXs for Unity.
    /// Place a skinned base FBX and separate animation FBXs in:
    /// Assets/_Project/Art/Imported/Rigged/{CharacterName}/
    /// Name clips with Idle and Walk/Walking to let this tool build the controller.
    /// The source mesh must already contain a valid skeleton and skin weights.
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
                EditorUtility.DisplayDialog("NPC Rigging Setup",
                    "Create " + Root + " and add each auto-rigged character folder first. Each folder needs a skinned base FBX plus Idle and Walk animation FBXs.", "OK");
                return;
            }

            EnsureFolder(Output);
            int configured = 0;
            int skipped = 0;
            foreach (string folder in AssetDatabase.GetSubFolders(Root))
            {
                string character = Path.GetFileName(folder);
                string[] models = AssetDatabase.FindAssets("t:Model", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                string basePath = models.FirstOrDefault(p =>
                    NameHas(Path.GetFileNameWithoutExtension(p), "rig", "base", "character", "skin"));
                if (basePath == null)
                    basePath = models.FirstOrDefault(p => HasSkinnedMesh(p));

                if (basePath == null)
                {
                    Debug.LogWarning("[THE HUNT] " + character + ": no skinned base FBX found. Skipped.");
                    skipped++;
                    continue;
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
                    Debug.LogWarning("[THE HUNT] " + character + ": base FBX did not produce a valid Humanoid Avatar. Check the auto-rigging result.");
                    skipped++;
                    continue;
                }

                AnimationClip idle = null;
                AnimationClip walk = null;
                AnimationClip run = null;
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

                    // Meshy can export several named Mixamo takes into one FBX.
                    // Select clips by their actual take names, not only by the FBX filename.
                    var clips = AssetDatabase.LoadAllAssetsAtPath(animationPath).OfType<AnimationClip>()
                        .Where(clip => clip != null && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                    foreach (AnimationClip clip in clips)
                    {
                        if (idle == null && NameHas(clip.name, "idle", "breath", "standing")) idle = clip;
                        if (walk == null && NameHas(clip.name, "walk", "walking", "locomotion")) walk = clip;
                        if (run == null && NameHas(clip.name, "running", "run")) run = clip;
                    }
                }

                if (idle == null || walk == null)
                {
                    Debug.LogWarning("[THE HUNT] " + character + ": valid rig found, but both Idle and Walk clips are required. Add animation FBXs named with Idle and Walk.");
                    skipped++;
                    continue;
                }

                string controllerPath = Output + "/" + character + ".controller";
                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                    AssetDatabase.DeleteAsset(controllerPath);
                AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
                controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                machine.states = Array.Empty<ChildAnimatorState>();
                AnimatorState idleState = machine.AddState("Idle");
                idleState.motion = idle;
                idleState.writeDefaultValues = false;
                AnimatorState walkState = machine.AddState("Walk");
                walkState.motion = walk;
                walkState.writeDefaultValues = false;
                machine.defaultState = idleState;

                AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
                toWalk.hasExitTime = false;
                toWalk.duration = 0.18f;
                toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
                AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.2f;
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

                AssignController(character, controller, avatar);
                configured++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("NPC Rigging Setup",
                "Controllers configured: " + configured + "\nSkipped: " + skipped +
                "\n\nIf a character was skipped, check the Console for missing Avatar or animation clips.", "OK");
        }

        private static void AssignController(string character, AnimatorController controller, Avatar avatar)
        {
            string[] hosts = character.ToLowerInvariant().Contains("peasant")
                ? new[] { "NPC Farmer - Placeholder" }
                : character.ToLowerInvariant().Contains("bram") || character.ToLowerInvariant().Contains("tavern")
                    ? new[] { "NPC Merchant - Placeholder" }
                    : character.ToLowerInvariant().Contains("herbal") ? new[] { "NPC Herbalist - Placeholder" } : Array.Empty<string>();

            foreach (string hostName in hosts)
            {
                GameObject host = GameObject.Find(hostName);
                if (host == null) continue;
                Animator animator = host.GetComponentInChildren<Animator>(true);
                if (animator == null)
                {
                    Debug.LogWarning("[THE HUNT] " + hostName + ": no Animator found on the imported visual.");
                    continue;
                }
                Undo.RecordObject(animator, "Assign NPC Animator Controller");
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                EditorUtility.SetDirty(animator);

                var driver = host.GetComponent<TheHunt.AI.VillageNpcAnimationDriver>();
                if (driver == null) driver = Undo.AddComponent<TheHunt.AI.VillageNpcAnimationDriver>(host);
                driver.SetAnimator(animator);
            }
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