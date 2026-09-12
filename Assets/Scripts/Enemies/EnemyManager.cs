using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

public class EnemyManager : MonoBehaviour {
    public static EnemyManager instance;

    [Tooltip("Prefab must have a TMP_Text component. Used for damage numbers spawned by any ResourceBar.")]
    [SerializeField] TMP_Text damageNumberPrefab;
    [SerializeField] RectTransform damageNumberContainer;

    public static RectTransform DamageNumberContainer => instance.damageNumberContainer;
    public static IObjectPool<TMP_Text> DamageNumberPool { get; private set; }

    [SerializeField, NumericStep(1, minValue: 0)] int poolDefaultCapacity = 16;
    [SerializeField, NumericStep(1, minValue: 0)] int poolMaxCapacity = 32;

    private void Awake() {
        instance = this;

        DamageNumberPool = new ObjectPool<TMP_Text>(
            createFunc: CreateDamageNumber,
            actionOnGet: t => t.gameObject.SetActive(true),
            actionOnRelease: t => t.gameObject.SetActive(false),
            actionOnDestroy: t => Destroy(t.gameObject),
            collectionCheck: false,
            defaultCapacity: poolDefaultCapacity,
            maxSize: poolMaxCapacity
        );
    }

    TMP_Text CreateDamageNumber() {
        if (damageNumberPrefab == null) {
            throw new System.Exception($"damageNumberPrefab on {gameObject.name} was not assigned.");
        }

        return Instantiate(damageNumberPrefab, damageNumberContainer);
    }
}