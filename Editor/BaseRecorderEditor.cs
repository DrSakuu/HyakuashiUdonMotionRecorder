#if UDONSHARP
using UnityEditor;
using UdonSharpEditor;

namespace DrSakuu.Humr.Editor
{
    [CustomEditor(typeof(BaseRecorder), true)]
    [CanEditMultipleObjects]
    public class BaseRecorderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(targets)) return;

            serializedObject.Update();
            var targetName = serializedObject.FindProperty("targetName");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(targetName);
            if (EditorGUI.EndChangeCheck())
                targetName.stringValue = HumrLogger.FilterReservedCharacters(targetName.stringValue);

            DrawPropertiesExcluding(serializedObject, "m_Script", "targetName");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
