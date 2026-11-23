using UnityEngine;

namespace DrSakuu.Humr
{
#if VRC_SDK_VRCSDK3
    using VRC.SDKBase;
    public class HumrFbxExporter : MonoBehaviour, IEditorOnly
#else
    public class HumrFbxExporter : MonoBehaviour
#endif
    {
        public AnimationClip[] clips = System.Array.Empty<AnimationClip>();

#if UNITY_EDITOR
        public void WithExportCopy(System.Action<Animator> export)
        {
            var copy = Instantiate(gameObject);
            try
            {
                copy.name = gameObject.name;
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (!copy.TryGetComponent<Animator>(out var animator)) animator = copy.AddComponent<Animator>();
                if (animator.isHuman && animator.avatar.isValid)
                {
                    var skeleton = animator.avatar.humanDescription.skeleton;
                    if (skeleton != null && skeleton.Length > 0 && !string.IsNullOrEmpty(skeleton[0].name))
                        copy.name = skeleton[0].name;
                }
                export(animator);
            }
            finally
            {
                DestroyImmediate(copy);
            }
        }
#endif
    }
}
