using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DrSakuu.Humr.Editor
{
    internal static class HumanoidClipBaker
    {
        // FBX stores local transforms. Sample the retargeted pose on the export rig,
        // keeping authored curves such as blend shapes and animated props on the clip.
        internal static AnimationClip Bake(AnimationClip source, Animator animator, List<AnimationClip> ownedClips)
        {
            var baked = Object.Instantiate(source);
            ownedClips.Add(baked);
            baked.name = source.name;
            var transforms = new List<Transform> { animator.transform };
            for (var i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                var bone = animator.GetBoneTransform((HumanBodyBones)i);
                if (bone != null) transforms.Add(bone);
            }

            var paths = transforms.Select(t => AnimationUtility.CalculateTransformPath(t, animator.transform)).ToArray();
            var sampledPaths = new HashSet<string>(paths);
            foreach (var binding in AnimationUtility.GetCurveBindings(baked))
            {
                if (binding.type == typeof(Animator) ||
                    (binding.type == typeof(Transform) && sampledPaths.Contains(binding.path)))
                    AnimationUtility.SetEditorCurve(baked, binding, null);
            }

            string[] properties = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
                "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
                "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
            var curves = new AnimationCurve[transforms.Count * properties.Length];
            var bindings = new EditorCurveBinding[curves.Length];
            for (var i = 0; i < curves.Length; i++)
            {
                curves[i] = new AnimationCurve();
                bindings[i] = EditorCurveBinding.FloatCurve(paths[i / properties.Length], typeof(Transform),
                    properties[i % properties.Length]);
            }

            var driver = ScriptableObject.CreateInstance<AnimationModeDriver>();
            try
            {
                AnimationMode.StartAnimationMode(driver);
                var lastFrame = Mathf.CeilToInt(source.length * source.frameRate);
                for (var frame = 0; frame <= lastFrame; frame++)
                {
                    var time = Mathf.Min(frame / source.frameRate, source.length);
                    AnimationMode.BeginSampling();
                    try { AnimationMode.SampleAnimationClip(animator.gameObject, source, time); }
                    finally { AnimationMode.EndSampling(); }

                    var index = 0;
                    foreach (var transform in transforms)
                    {
                        var p = transform.localPosition;
                        var q = transform.localRotation;
                        var s = transform.localScale;
                        for (var axis = 0; axis < 3; axis++) curves[index++].AddKey(time, p[axis]);
                        for (var axis = 0; axis < 4; axis++) curves[index++].AddKey(time, q[axis]);
                        for (var axis = 0; axis < 3; axis++) curves[index++].AddKey(time, s[axis]);
                    }
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode(driver);
                Object.DestroyImmediate(driver);
            }

            AnimationUtility.SetEditorCurves(baked, bindings, curves);
            baked.EnsureQuaternionContinuity();
            return baked;
        }
    }
}
