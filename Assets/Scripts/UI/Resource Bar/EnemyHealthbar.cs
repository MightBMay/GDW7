using TMPro;
using UnityEngine;
using UnityEngine.Pool;

public class EnemyHealthbar : ResourceBar {

#if UNITY_EDITOR

    /// hides a field in the inspector to prevent accidental setting.
    protected override bool HideResoruceChangeTextParent => true;
#endif
    private void Start() {
        resourceChangeTextParent = EnemyManager.DamageNumberContainer;
    }
    protected override IObjectPool<TMP_Text> ChangeTextPool => EnemyManager.DamageNumberPool;




}