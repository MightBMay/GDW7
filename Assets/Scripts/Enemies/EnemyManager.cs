using Sirenix.OdinInspector;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.PlayerLoop;
using UnityEngine.Pool;

public class EnemyManager : MonoBehaviour {
    public static EnemyManager instance;

    [Tooltip("Prefab must have a TMP_Text component. Used for damage numbers spawned by any ResourceBar.")]
    [FoldoutGroup("Damage Number Object Pool"),SerializeField] TMP_Text damageNumberPrefab;
    [FoldoutGroup("Damage Number Object Pool"), SerializeField] RectTransform damageNumberContainer;

    public static RectTransform DamageNumberContainer => instance.damageNumberContainer;
    public static IObjectPool<TMP_Text> DamageNumberPool { get; private set; }

    [FoldoutGroup("Damage Number Object Pool"), SerializeField, NumericStep(1, minValue: 0)] int poolDefaultCapacity = 16;
    [FoldoutGroup("Damage Number Object Pool"), SerializeField, NumericStep(1, minValue: 0)] int poolMaxCapacity = 32;


    [SerializeField] EnemyDatabase enemyDatabase;

    [Tooltip("How many enemies have their path recalculated per frame.")]
    [FoldoutGroup("Enemy NavMesh Updator"), SerializeField] float repathInterval;
    [FoldoutGroup("Enemy NavMesh Updator"), ReadOnly, SerializeField] List<Enemy> activeEnemies = new();
    [FoldoutGroup("Enemy NavMesh Updator"), ReadOnly, SerializeField] int currentIndex;
    [FoldoutGroup("Enemy NavMesh Updator"), SerializeField] Transform playerTransform;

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



    /// <summary>
    /// Spawn <paramref name="quantity"/> of randomly selected enemies from "<paramref name="enemyNames"/>" enemies.<br/>
    /// Make sure any <paramref name="enemyNames"/> matches the element's name in the <see cref="enemyDatabase"/>
    /// </summary>
    public void SpawnEnemy(string[] enemyNames, int quantity = 1) {
        if (enemyNames == null || enemyNames.Length == 0) {
            Debug.LogWarning($"[{nameof(EnemyManager)}] {nameof(SpawnEnemy)} was called with an empty {nameof(enemyNames)} array.");
            return;
        }

        // Validate all names up front so we fail loudly instead of silently skipping bad entries mid-spawn.
        List<string> validNames = new List<string>(enemyNames.Length);
        foreach (string name in enemyNames) {
            if (!enemyDatabase.IdToPrefab.ContainsKey(name)) {
                Debug.LogError($"[{nameof(EnemyManager)}] '{name}' does not exist in the enemy database. Skipping.");
                continue;
            }
            validNames.Add(name);
        }

        if (validNames.Count == 0) {
            Debug.LogError($"[{nameof(EnemyManager)}] None of the provided {nameof(enemyNames)} were found in the database. Aborting spawn.");
            return;
        }

        for (int i = 0; i < quantity; i++) {
            string chosenName = validNames[Random.Range(0, validNames.Count)];
            SpawnEnemyInternal(chosenName);
        }
    }

    /// <summary>
    /// Spawn <paramref name="quantity"/> of "<paramref name="enemyName"/>" enemies.<br/>
    /// Make sure <paramref name="enemyName"/> matches the element's name in the <see cref="enemyDatabase"/>
    /// </summary>
    public void SpawnEnemy(string enemyName, int quantity = 1) {
        if (string.IsNullOrEmpty(enemyName)) {
            Debug.LogWarning($"[{nameof(EnemyManager)}] {nameof(SpawnEnemy)} was called with a null or empty {nameof(enemyName)}.");
            return;
        }

        if (!enemyDatabase.IdToPrefab.ContainsKey(enemyName)) {
            Debug.LogError($"[{nameof(EnemyManager)}] '{enemyName}' does not exist in the enemy database. Aborting spawn.");
            return;
        }

        for (int i = 0; i < quantity; i++) {
            SpawnEnemyInternal(enemyName);
        }
    }



    [Button("Spawn Enemy", DisplayParameters = true)]

    /// <summary>
    /// Spawns <paramref name="quantity"/> random enemies.
    /// </summary>
    public void SpawnEnemy(int quantity = 1) {
        if (enemyDatabase.IdToPrefab.Count == 0) {
            Debug.LogError($" Enemy database empty. Aborting spawn.");
            return;
        }

        // Only allocate this once rather than per-call inside a loop.
        List<string> allKeys = new List<string>(enemyDatabase.IdToPrefab.Keys);

        for (int i = 0; i < quantity; i++) {
            string chosenName = allKeys[Random.Range(0, allKeys.Count)];
            SpawnEnemyInternal(chosenName);
        }
    }

    /// <summary>
    /// Shared instantiation logic used by all SpawnEnemy overloads.
    /// Assumes <paramref name="enemyName"/> has already been validated against <see cref="enemyDatabase"/>.
    /// </summary>
    private void SpawnEnemyInternal(string enemyName) {
        GameObject prefab = enemyDatabase.IdToPrefab[enemyName];

        // TODO: replace with your actual spawn-point selection logic
        Vector3 spawnPosition = GetEnemySpawnPosition();

        GameObject instance = Instantiate(prefab, spawnPosition, Quaternion.identity);

        if (!instance.TryGetComponent<Enemy>(out Enemy enemy)) {
            Debug.LogWarning($" Enemy Prefab {prefab.name} in EnemyDatabase does not have a component derrived from Enemy.");
            return;
        }
        activeEnemies.Add(enemy);
    }



    public void RemoveEnemy(Enemy enemy) {
        if(enemy == null) { Debug.Log("Tried to remove a null enemy."); return; }
        if (activeEnemies.Remove(enemy)) 
            Destroy(enemy.gameObject);
         else 
            Debug.LogWarning($"Enemy {enemy.gameObject.name} was requested to be destroyed, but wasn't in the EnemyManager's active enemies.");
        
    }

    // TODO: implement this properly.
    public Vector3 GetEnemySpawnPosition() {
        return Vector3.one;
    }

    private void Start() {
        if (playerTransform == null) playerTransform = FindFirstObjectByType<PlayerController>().transform;
    }

    private void FixedUpdate() {

        StaggerEnemyRepaths();

    }
    /// <summary>
    /// Staggers Enemy navmesh repathing over multiple frames, to avoid potential stutters from doing them all at once.
    /// </summary>
    void StaggerEnemyRepaths() {
        int enemiesPerFrame = Mathf.CeilToInt(activeEnemies.Count / (repathInterval / Time.deltaTime)); // choose how many enemies to update this FixedUpdate.
                                                                                                        // this staggers their repathing, preventing any chance of stutter from mass enemy repathing.
        enemiesPerFrame = Mathf.Max(1, enemiesPerFrame);
        Vector3 playerPosition = playerTransform.position; // might as well cache this
        for (int i = 0; i < enemiesPerFrame && activeEnemies.Count > 0; i++) {
            currentIndex = (currentIndex + 1) % activeEnemies.Count; // loop the index over however many enemies are alive right now.
            activeEnemies[currentIndex].SetMoveDestination(playerPosition);
        }
    }



    TMP_Text CreateDamageNumber() {
        if (damageNumberPrefab == null) {
            throw new System.Exception($"damageNumberPrefab on {gameObject.name} was not assigned.");
        }

        return Instantiate(damageNumberPrefab, damageNumberContainer);
    }
}