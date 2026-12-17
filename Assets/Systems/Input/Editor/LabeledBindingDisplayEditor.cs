using System.Collections.Generic;
using CookingGame.Input;
using UnityEditor;
using UnityEngine.InputSystem;

namespace CookingGame.Editor
{
    [CustomEditor(typeof(LabeledBindingDisplay))]
    public sealed class LabeledBindingDisplayEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "bindingId");
            var reference = serializedObject.FindProperty("actionReference").objectReferenceValue as InputActionReference;
            var id = serializedObject.FindProperty("bindingId");
            var labels = new List<string> { "Choose an individual binding" };
            var ids = new List<string> { "" };
            int selected = 0;
            if (reference != null && reference.action != null)
                foreach (var binding in reference.action.bindings)
                {
                    if (binding.isComposite) continue;
                    labels.Add(string.IsNullOrEmpty(binding.name) ? binding.path : $"{binding.name}: {binding.path}");
                    ids.Add(binding.id.ToString());
                    if (id.stringValue == binding.id.ToString()) selected = ids.Count - 1;
                }
            int choice = EditorGUILayout.Popup("Binding", selected, labels.ToArray());
            if (choice != selected) id.stringValue = ids[choice];
            if (selected == 0) EditorGUILayout.HelpBox("Select one binding. Move directions are separate entries; composite roots cannot be selected.", MessageType.Info);
            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed && UnityEngine.Application.isPlaying) ((LabeledBindingDisplay)target).RefreshBinding();
        }
    }
}
