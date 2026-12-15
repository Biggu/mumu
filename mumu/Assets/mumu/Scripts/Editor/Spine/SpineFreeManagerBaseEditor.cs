using System;
using System.Linq;
using SpineFreeLib;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpineFreeManagerBase), true)]
public class SpineFreeManagerBaseEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var manager = (SpineFreeManagerBase)target;

        EditorGUILayout.PropertyField(serializedObject.FindProperty("atlas"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("texture"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("motionFile"));

        var scaleProp = serializedObject.FindProperty("scale");
        if (scaleProp != null) EditorGUILayout.PropertyField(scaleProp);

        if (GUILayout.Button("Load Motions"))
        {
            manager.Load();
            EditorUtility.SetDirty(manager);
            serializedObject.Update();
        }

        var names = manager.MotionNames.ToArray();
        EditorGUILayout.LabelField("Motions (" + names.Length + ")", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        foreach (var name in names) EditorGUILayout.LabelField(name);
        EditorGUI.indentLevel--;

        var motionProp = serializedObject.FindProperty("motion");
        if (names.Length > 0)
        {
            int index = Math.Max(Array.IndexOf(names, motionProp.stringValue), 0);
            motionProp.stringValue = names[EditorGUILayout.Popup("Motion", index, names)];
        }

        serializedObject.ApplyModifiedProperties();
    }
}
