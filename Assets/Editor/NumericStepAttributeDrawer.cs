#if UNITY_EDITOR


using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

using UnityEditor;
using UnityEngine;


public class NumericStepAttributeIntDrawer : OdinAttributeDrawer<NumericStepAttribute, int> {

    protected override void DrawPropertyLayout(GUIContent label) {
        int step = Mathf.Max(1, Mathf.RoundToInt(this.Attribute.Step)); // default step value type is float. 
        float multiplier = 1f;
        if (Event.current.control) multiplier = this.Attribute.CtrlMultiplier;
        else if (Event.current.shift) multiplier = this.Attribute.ShiftMultiplier;
        int effectiveStep = Mathf.Max(1, Mathf.RoundToInt(step * multiplier));



        bool atMin = this.ValueEntry.SmartValue <= this.Attribute.MinValue;
        bool atMax = this.ValueEntry.SmartValue >= this.Attribute.MaxValue;

        EditorGUILayout.BeginHorizontal();

        if (label != null)
            EditorGUILayout.PrefixLabel(label);

        EditorGUI.BeginDisabledGroup(atMin);

        GUIContent minusContent = new GUIContent(
            "-",
            atMin ? "Reached minimum value set in code." : null
        );

        if (GUILayout.Button(minusContent, GUILayout.Width(24)))
            this.ValueEntry.SmartValue -= effectiveStep;

        EditorGUI.EndDisabledGroup();

        this.ValueEntry.SmartValue = EditorGUILayout.IntField(this.ValueEntry.SmartValue);

        EditorGUI.BeginDisabledGroup(atMax);

        GUIContent plusContent = new GUIContent(
            "+",
            atMax ? "Reached maximum value set in code." : null
        );

        if (GUILayout.Button(plusContent, GUILayout.Width(24)))
            this.ValueEntry.SmartValue += effectiveStep;

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndHorizontal();
    }

}


public class NumericStepAttributeFloatDrawer : OdinAttributeDrawer<NumericStepAttribute, float> {
    protected override void DrawPropertyLayout(GUIContent label) {
        float multiplier = 1f;
        if (Event.current.control) multiplier = this.Attribute.CtrlMultiplier;
        else if (Event.current.shift) multiplier = this.Attribute.ShiftMultiplier;
        float effectiveStep = this.Attribute.Step * multiplier;

        bool atMin = this.ValueEntry.SmartValue <= this.Attribute.MinValue;
        bool atMax = this.ValueEntry.SmartValue >= this.Attribute.MaxValue;

        EditorGUILayout.BeginHorizontal();

        if (label != null)
            EditorGUILayout.PrefixLabel(label);

        EditorGUI.BeginDisabledGroup(atMin);

        GUIContent minusContent = new GUIContent(
            "-",
            atMin ? "Reached minimum value set in code." : null
        );

        if (GUILayout.Button(minusContent, GUILayout.Width(24)))
            this.ValueEntry.SmartValue -= effectiveStep;

        EditorGUI.EndDisabledGroup();

        this.ValueEntry.SmartValue = EditorGUILayout.FloatField(this.ValueEntry.SmartValue);

        EditorGUI.BeginDisabledGroup(atMax);

        GUIContent plusContent = new GUIContent(
            "+",
            atMax ? "Reached maximum value set in code." : null
        );

        if (GUILayout.Button(plusContent, GUILayout.Width(24)))
            this.ValueEntry.SmartValue += effectiveStep;

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndHorizontal();
    }
}



#endif