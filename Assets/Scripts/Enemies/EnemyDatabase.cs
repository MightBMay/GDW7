using UnityEngine;
using Sirenix.OdinInspector;
using System.Collections.Generic;


#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// The purpose of this class is to allow you to create an asset with a dictionary of enemies, which you can reuse with a simple drag and drop.
/// this also allows you to have multiple sets of enemies for different levels if we want later.
/// </summary>

[CreateAssetMenu(menuName ="Enemy/Enemy Database")]
public class EnemyDatabase : SerializedScriptableObject {
    [SerializeField, ValidateInput(nameof(ValidatePrefabsOnly), "All values must be prefab assets, not scene objects.")]
    Dictionary<string, GameObject> idToPrefab = new Dictionary<string, GameObject>();

    public Dictionary<string, GameObject> IdToPrefab => idToPrefab;

#if UNITY_EDITOR // editor code gotta be excluded in builds.
    private bool ValidatePrefabsOnly(Dictionary<string, GameObject> dict) {
        foreach (var kvp in dict) {
            if (kvp.Value != null && !PrefabUtility.IsPartOfPrefabAsset(kvp.Value))
                return false;
        }
        return true;
    }
#else
 private bool ValidatePrefabsOnly(Dictionary<string, GameObject> dict) => true;
#endif
}
