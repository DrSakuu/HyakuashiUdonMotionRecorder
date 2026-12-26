using System;
using System.Collections.Generic;
using static DrSakuu.Humr.Editor.ExportAssetPaths;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DrSakuu.Humr.Editor
{
    [CustomEditor(typeof(HumrFbxExporter))]
    public class HumrFbxExporterEditor : UnityEditor.Editor
    {
        private const string DefaultAnimationClipName = "HUMRAnimation";
        private const string BlenderHipFixKey = "DrSakuu.Humr.BlenderHipFix";
        private const string StripNonDeformingBonesKey = "DrSakuu.Humr.StripNonDeformingBones";
        private static bool BlenderHipFix
        {
            get => EditorPrefs.GetBool(BlenderHipFixKey, true);
            set => EditorPrefs.SetBool(BlenderHipFixKey, value);
        }

        private static bool StripNonDeformingBones
        {
            get => EditorPrefs.GetBool(StripNonDeformingBonesKey, true);
            set => EditorPrefs.SetBool(StripNonDeformingBonesKey, value);
        }

        internal static void DrawFbxSettings()
        {
            BlenderHipFix = EditorGUILayout.Toggle(new GUIContent("Blender hip fix",
                    "If a skinned mesh renderer's Root Bone is not set to Armature, the .fbx file will import into Blender with incorrect bone structure."),
                BlenderHipFix);

            StripNonDeformingBones = EditorGUILayout.Toggle(new GUIContent("Strip non-deforming bones",
                    "Remove unused branches from FBX exports. Keep meshes, skin bones, humanoid bones, animated objects and their ancestors."),
                StripNonDeformingBones);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HumrFbxExporter.clips)), true);
            serializedObject.ApplyModifiedProperties();
            DrawFbxSettings();
            ReplaceExisting = (ReplaceExistingAction)EditorGUILayout.EnumPopup("Replace existing", ReplaceExisting);

            var exporter = (HumrFbxExporter)target;
            var clips = (exporter.clips ?? Array.Empty<AnimationClip>()).Where(clip => clip != null).ToArray();
            var animator = exporter.GetComponent<Animator>();
            var humanoid = animator != null && animator.avatar != null && animator.avatar.isValid && animator.isHuman;
            string error = null;
            if (clips.Length == 0) error = "Assign at least one AnimationClip.";
            else if (clips.Select(clip => clip.name).Distinct().Count() != clips.Length)
                error = "Give each clip a unique name before exporting.";
            else if (!humanoid && clips.Any(clip => clip.humanMotion))
                error = "Assign a valid Humanoid avatar to the root Animator to export Humanoid clips.";

            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Info);
            using var disabled = new EditorGUI.DisabledScope(error != null);
            if (GUILayout.Button("Export .fbx"))
                ExportAssignedClips(exporter, clips, humanoid);
        }

        private static void ExportAssignedClips(HumrFbxExporter exporter, AnimationClip[] clips, bool humanoid)
        {
            var path = GetAssetPath("FBXs", "", exporter.gameObject.name, "fbx");
            Export(exporter, path, humanoid, (animator, controller, ownedClips) =>
            {
                // The FBX package also discovers controllers and legacy animations below the root.
                foreach (var child in animator.GetComponentsInChildren<Animator>(true))
                    if (child != animator) child.runtimeAnimatorController = null;
                foreach (var animation in animator.GetComponentsInChildren<Animation>(true))
                    DestroyImmediate(animation);

                foreach (var clip in clips)
                {
                    var motion = clip.humanMotion ? HumanoidClipBaker.Bake(clip, animator, ownedClips) : clip;
                    if (motion.legacy)
                    {
                        motion = Instantiate(motion);
                        ownedClips.Add(motion);
                        motion.name = clip.name;
                        motion.legacy = false;
                    }
                    controller.AddClipToController(motion);
                }
            });
        }

        internal static void Export(HumrFbxExporter exporter, string exportPath, bool humanoid,
            Action<Animator, TempControllerBuilder, List<AnimationClip>> addClips)
        {
            var controller = new TempControllerBuilder();
            var ownedClips = new List<AnimationClip>();
            try
            {
                exporter.WithExportCopy(animator =>
                {
                    controller.Setup(HumrPath);
                    animator.runtimeAnimatorController = controller.Controller;
                    addClips(animator, controller, ownedClips);
                    WriteFbx(animator, controller, exportPath, humanoid);
                });
            }
            finally
            {
                controller.DeleteControllerAsset();
                foreach (var clip in ownedClips) DestroyImmediate(clip);
            }
        }

        private static void WriteFbx(Animator animator, TempControllerBuilder tempController, string exportPath,
            bool humanoid)
        {
            if (StripNonDeformingBones)
                StripUnusedExportObjects(animator.transform, animator, tempController.Controller.animationClips);
            var originalRootBones = ApplyBlenderHipFix(animator);
            var exportMaterials = new Dictionary<Material, Material>();

            try
            {
                PrepareExportMaterials(animator.gameObject, exportMaterials);

                exportPath = ResolveExistingAssetPath(exportPath, ReplaceExisting);

                ExportFbx(exportPath, animator.gameObject);

                SelectExportedAsset(exportPath);

                var importer = AssetImporter.GetAtPath(exportPath) as ModelImporter;
                if (importer == null) return;

                importer.isReadable = true;
                importer.importBlendShapeNormals = ModelImporterNormals.None;

                foreach (var identifier in importer.GetExternalObjectMap().Keys)
                    if (identifier.type == typeof(Material))
                        importer.RemoveRemap(identifier);
                foreach (var pair in exportMaterials)
                    if (EditorUtility.IsPersistent(pair.Key))
                        importer.AddRemap(
                            new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Value.name), pair.Key);

                if (humanoid)
                    SetHumanImportSettings(importer, animator.avatar);
                else
                {
                    importer.animationType = ModelImporterAnimationType.Generic;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.sourceAvatar = null;
                }
                importer.SaveAndReimport();
            }
            finally
            {
                RestoreRootBones(originalRootBones);
                foreach (var material in exportMaterials.Values)
                    DestroyImmediate(material);
            }
        }

        private static void PrepareExportMaterials(GameObject root, Dictionary<Material, Material> exportMaterials)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            var originalNames = new HashSet<string>(renderers.SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material != null).Select(material => material.name));
            var usedNames = new HashSet<string>();
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var original = materials[i];
                    if (original == null) continue;
                    if (!exportMaterials.TryGetValue(original, out var exportMaterial))
                    {
                        var exportName = original.name;
                        if (!usedNames.Add(exportName))
                        {
                            var suffix = 1;
                            do { exportName = $"{original.name}_{suffix++}"; }
                            while (originalNames.Contains(exportName) || !usedNames.Add(exportName));
                        }
                        exportMaterial = new Material(original)
                        {
                            name = exportName,
                            hideFlags = HideFlags.HideAndDontSave
                        };
                        exportMaterials.Add(original, exportMaterial);
                    }
                    materials[i] = exportMaterial;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private static void StripUnusedExportObjects(Transform root, Animator animator, AnimationClip[] clips)
        {
            var keep = new HashSet<Transform> { root };

            void KeepWithAncestors(Transform node)
            {
                if (node == null || !node.IsChildOf(root)) return;
                while (node != null && keep.Add(node))
                    node = node.parent;
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                KeepWithAncestors(renderer.transform);
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>(true))
                KeepWithAncestors(mesh.transform);
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                KeepWithAncestors(skin.rootBone);
                foreach (var bone in skin.bones)
                    KeepWithAncestors(bone);
            }

            KeepWithAncestors(animator.transform);
            if (animator.isHuman)
                for (var bone = 0; bone < (int)HumanBodyBones.LastBone; bone++)
                    KeepWithAncestors(animator.GetBoneTransform((HumanBodyBones)bone));

            foreach (var clip in clips)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip)
                    .Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip));
                foreach (var binding in bindings)
                    KeepWithAncestors(string.IsNullOrEmpty(binding.path)
                        ? animator.transform
                        : animator.transform.Find(binding.path));
            }

            // Delete only unused branch roots; retained descendants always retain their ancestors.
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                if (node != null && !keep.Contains(node) && keep.Contains(node.parent))
                    DestroyImmediate(node.gameObject);
        }

        private static void ExportFbx(string path, Object target)
        {
#if FBX_EXPORTER_5_OR_NEWER
            var options = new ExportModelOptions
            {
                UseMayaCompatibleNames = false,
                ExportFormat = ExportFormat.Binary
            };
            ModelExporter.ExportObjects(path, new Object[] { target }, options);
#else
            // FBX Exporter 4.2.1 exposes custom export options only through its internal API.
            var exporterType = typeof(ModelExporter);
            var optionsType = exporterType.Assembly.GetType(
                "UnityEditor.Formats.Fbx.Exporter.ExportModelSettingsSerialize", throwOnError: true);
            var options = Activator.CreateInstance(optionsType, nonPublic: true);
            MethodInfo RequireMethod(string name) =>
                optionsType.GetMethod(name) ?? throw new MissingMethodException(optionsType.FullName, name);

            RequireMethod("SetUseMayaCompatibleNames").Invoke(options, new object[] { false });
            // The enum type differs between FBX Exporter versions, so read it from the method signature.
            var setExportFormat = RequireMethod("SetExportFormat");
            var formatType = setExportFormat.GetParameters()[0].ParameterType;
            setExportFormat.Invoke(options, new object[] { Enum.Parse(formatType, "Binary") });

            var export = exporterType.GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                .Single(method => method.Name == "ExportObjects" && method.GetParameters().Length == 4);
            export.Invoke(null, new object[] { path, new Object[] { target }, options, null });
#endif
        }

        private static List<(SkinnedMeshRenderer renderer, Transform rootBone)> ApplyBlenderHipFix(Animator animator)
        {
            var originalRootBones = new List<(SkinnedMeshRenderer renderer, Transform rootBone)>();

            if (!BlenderHipFix || animator == null || !animator.isHuman)
                return originalRootBones;

            var hipsTransform = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hipsTransform == null || hipsTransform.parent == null)
                return originalRootBones;

            var armatureRoot = hipsTransform.parent;
            var skinnedRenderers = animator.GetComponentsInChildren<SkinnedMeshRenderer>();

            foreach (var renderer in skinnedRenderers)
            {
                if (renderer.rootBone == armatureRoot) continue;

                originalRootBones.Add((renderer, renderer.rootBone));
                renderer.rootBone = armatureRoot;
            }

            return originalRootBones;
        }

        private static void SelectExportedAsset(string exportPath)
        {
            EditorUtility.FocusProjectWindow();

            var createdAsset = AssetDatabase.LoadAssetAtPath<Object>(exportPath);
            if (createdAsset == null) return;

            Selection.activeObject = createdAsset;
            EditorGUIUtility.PingObject(createdAsset);
        }

        private static void SetHumanImportSettings(ModelImporter importer, Avatar sourceAvatar)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;

            var clipAnimations = importer.clipAnimations.Length == 0
                ? importer.defaultClipAnimations
                : importer.clipAnimations;

            foreach (var clipAnimation in clipAnimations)
            {
                clipAnimation.lockRootRotation = true;
                clipAnimation.keepOriginalOrientation = true;
                clipAnimation.lockRootHeightY = true;
                clipAnimation.keepOriginalPositionY = true;
                clipAnimation.lockRootPositionXZ = true;
                clipAnimation.keepOriginalPositionXZ = true;

                if (string.IsNullOrEmpty(clipAnimation.name))
                    clipAnimation.name = DefaultAnimationClipName;
            }

            importer.clipAnimations = clipAnimations;
        }

        private static void RestoreRootBones(
            IEnumerable<(SkinnedMeshRenderer renderer, Transform rootBone)> originalRootBones)
        {
            foreach (var (renderer, rootBone) in originalRootBones)
                renderer.rootBone = rootBone;
        }
    }
}
