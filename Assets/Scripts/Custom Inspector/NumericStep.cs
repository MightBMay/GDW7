using UnityEngine;
using System;

// implementation of the Drawer for this using Odin Inspector is in the Editor/ folder.



/// <summary>
/// Draws a numeric field with a -/+ button to increment.
/// Hold Ctrl to step by <see cref="CtrlMultiplier"/>x, and shift for <see cref="ShiftMultiplier"/>x. 
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
public class NumericStepAttribute : Attribute {

    /// <summary>
    /// the base amount each button press changes the value by.
    /// </summary>
    public float Step;

    /// <summary>
    /// multiplier applied to <see cref="Step"/> when Ctrl is held.
    /// </summary>
    public float CtrlMultiplier;
    /// <summary>
    /// multiplier applied to <see cref="Step"/> when shift is held.
    /// </summary>
    public float ShiftMultiplier;

    /// <summary>
    /// Minimum value to clamp to when stepping.
    /// </summary>
    public float MinValue;

    /// <summary>
    /// Maximum value to clamp to when stepping.
    /// </summary>
    public float MaxValue;

    public NumericStepAttribute(
        float step = 1f,
        float ctrlMultiplier = 0.1f,
        float shiftMultiplier = 10f,
        float minValue = float.NegativeInfinity,
        float maxValue = float.PositiveInfinity
        
        ) {
        Step = step;
        CtrlMultiplier = ctrlMultiplier;
        ShiftMultiplier = shiftMultiplier;
        MinValue = minValue;
        MaxValue = maxValue;
    }

}
