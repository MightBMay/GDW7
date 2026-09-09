using UnityEngine;
using UnityEditor;

/// <summary>
/// Simple tool to rename a selections of objects sequentially.
/// eg: GameObject_1, GameObject_2, GameObject_3
/// </summary>
public class SequentialRenamer : EditorWindow {
    private string baseName = "Object";
    private int startNumber = 1;
    private int padding = 0; // number of 0's to add for padding (eg: 3 = 001, 002, ...)
    private string separator = "_";

    [MenuItem("Maytils/Sequential Renamer")]
    public static void ShowWindow() {
        GetWindow<SequentialRenamer>("Sequential Renamer");
    }

    private void OnGUI() {
        GUILayout.Label("Rename Selected Objects", EditorStyles.boldLabel);

        baseName = EditorGUILayout.TextField("Base Name", baseName);
        startNumber = EditorGUILayout.IntField("Start Number", startNumber);
        padding = EditorGUILayout.IntField("Zero Padding", padding);
        separator = EditorGUILayout.TextField("Separator", separator);

        EditorGUILayout.Space();

        int count = Selection.gameObjects.Length;
        EditorGUILayout.LabelField($"Selected: {count} object(s)");

        EditorGUILayout.Space();

        GUI.enabled = count > 0 && !string.IsNullOrWhiteSpace(baseName);
        if (GUILayout.Button("Rename Selected")) {
            RenameSelected();
        }
        GUI.enabled = true;
    }

    private void RenameSelected() {
        // Sort by current hierarchy order (sibling index) so renaming feels predictable
        GameObject[] selected = Selection.gameObjects;
        System.Array.Sort(selected, (a, b) =>
            a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

        Undo.RecordObjects(selected, "Sequential Rename");

        int number = startNumber;
        foreach (GameObject obj in selected) {
            string numberStr = padding > 0
                ? number.ToString().PadLeft(padding, '0')
                : number.ToString();

            obj.name = $"{baseName}{separator}{numberStr}";
            number++;
        }
    }
}