using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DrSakuu.Humr.Editor
{
    internal class TempControllerBuilder
    {
        private string _controllerPath;
        public AnimatorController Controller { get; private set; }

        public void Setup(string humrPath)
        {
            PathUtils.CreateDirectoryIfNotExist($"{humrPath}");
            _controllerPath = AssetDatabase.GenerateUniqueAssetPath($"{humrPath}/TmpAniCon.controller");
            Controller = AnimatorController.CreateAnimatorControllerAtPath(_controllerPath);
        }

        public void AddClipToController(AnimationClip clip)
        {
            if (Controller == null || Controller.layers.Length == 0) return;
            Controller.layers[0].stateMachine.AddState(clip.name).motion = clip;
        }

        public void DeleteControllerAsset()
        {
            if (Controller != null) AssetDatabase.DeleteAsset(_controllerPath);
        }
    }
}