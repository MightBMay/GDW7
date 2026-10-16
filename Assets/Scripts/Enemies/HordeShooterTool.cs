using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class EnemyData
{
    public GameObject enemyPrefab;
    public float baseHealth;
    public float baseDamage;
    public float baseSpeed;
    public float baseDifficulty;
}

[Serializable]
public class RoomData
{
    public GameObject roomVolume;
    public List<GameObject> spawnPoints;
    private List<GameObject> prevSpawnPoints;
    public bool canSpawn = false;
}

public class HordeShooterTool : MonoBehaviour
{
    public List<EnemyData> enemyList = new List<EnemyData>();
    public float frequency;
    float timer = 0;

    public GameObject roomPrefab;
    public GameObject pointPrefab;
    public List<RoomData> roomList = new List<RoomData>();
    [HideInInspector]
    public List<RoomData> prevRoomList = new List<RoomData>();

    GameObject enemyToSpawn;
    BoxCollider spawnVolume;
    float maxSampleDistance = 1.0f;

    private void Start()
    {
        enemyToSpawn = enemyList[0].enemyPrefab; // will be replaced with an algorithm that chooses what type of enemy to spawn
    }

    void Update()
    {
        if (timer >= frequency)
        {
            SpawnEnemy(enemyToSpawn);
            timer = 0;
        }

        timer += Time.deltaTime;
    }

    void SpawnEnemy(GameObject enemyEntity)
    {
        if (enemyEntity == null) return;

        List<RoomData> canSpawnRooms = new List<RoomData>();

        for (int j = 0; j < roomList.Count; j++)
        {
            if (roomList[j].canSpawn) canSpawnRooms.Add(roomList[j]);
        }

        int k = UnityEngine.Random.Range(0, canSpawnRooms.Count);

        if (canSpawnRooms[k].spawnPoints.Count > 0)
        {
            spawnVolume = canSpawnRooms[k].spawnPoints[UnityEngine.Random.Range(0, canSpawnRooms[k].spawnPoints.Count)].GetComponent<BoxCollider>();
        }
        else
        {
            spawnVolume = canSpawnRooms[k].roomVolume.GetComponent<BoxCollider>();
        }

        if (spawnVolume == null) return;

        Vector3 randomPoint = GetRandomPointInBounds(spawnVolume.bounds);

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, maxSampleDistance, NavMesh.AllAreas))
        {
            Instantiate(enemyEntity, hit.position, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning("Could not find a valid NavMesh point inside the volume.");
        }
    }

    Vector3 GetRandomPointInBounds(Bounds bounds)
    {
        return new Vector3(
            UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
            UnityEngine.Random.Range(bounds.min.y, bounds.max.y),
            UnityEngine.Random.Range(bounds.min.z, bounds.max.z)
        );
    }

    private void OnValidate()
    {
        UpdateRoomList();
    }

    void UpdateRoomList()
    {
        if (prevRoomList.Count < roomList.Count) //Saved number of rooms is less than how many items are in the list.
        {
            GameObject clone = Instantiate(roomPrefab);
            roomList[roomList.Count - 1].roomVolume = clone;
            clone.transform.SetParent(transform, true);
            Undo.RegisterCreatedObjectUndo(clone, "Instantiate Object via List");
        }
        else if (prevRoomList.Count > roomList.Count) //Saved number of rooms is greater than how many items are in the list.
        {
            for (int i = 0; i < prevRoomList.Count; i++)
            {
                if (i >= roomList.Count || roomList[i] != prevRoomList[i])
                {
                    try
                    {
                        Undo.DestroyObjectImmediate(prevRoomList[i].roomVolume);
                    }
                    catch { }

                    i = prevRoomList.Count;
                }
            }
        }

        prevRoomList = new List<RoomData>(roomList);
    }
}
