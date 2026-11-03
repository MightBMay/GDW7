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
    [HideInInspector]
    public List<GameObject> prevSpawnPoints;
    public bool canSpawn = false;
    public bool isDefault = false;
}

public class HordeShooterTool : MonoBehaviour
{
    public List<EnemyData> enemyList = new List<EnemyData>();
    public float frequency;
    float timer = 0;
    int index = 0;

    GameObject enemyToSpawn;
    BoxCollider spawnVolume;
    float maxSampleDistance = 10.0f;

    //=======================================================================================================
    #region RoomVariables
    public GameObject roomPrefab;
    public GameObject pointPrefab;
    public List<RoomData> roomList = new List<RoomData>();
    [HideInInspector]
    public List<RoomData> prevRoomList = new List<RoomData>();
    private List<RoomData> canSpawnRooms = new List<RoomData>();
    RoomVolume defaultRoom;
    #endregion RoomVariables

    //=======================================================================================================
    #region RoundVariables
    int roundNum = 0; //What round number the player is on
    int waveNum = 0; //What wave number the player is on
    int enemyTotal = 0;
    int enemyDead = 0;
    [Serializable]
    public struct WaveEnemyData // Contains an enemy type and how many of it
    {
        public EnemyData enemy;
        public int quantity;
    }
    [Serializable]
    public struct WaveData // Contains a list of WaveEnemyData
    {
        public List<WaveEnemyData> waveEnemyList;
    }
    [Serializable]
    public struct RoundData // Contains a list of WaveData
    {
        public List<WaveData> waveList;
    }
    public List<RoundData> roundList = new List<RoundData>(); // A list of rounds
    List<EnemyData> enemiesToSpawn = new List<EnemyData>(); // Temporary
    int toSpawnInt = 0; // Temporary
    #endregion RoundVariables

    private void Start()
    {
        foreach (RoomData roomObj in roomList)
        {
            if (roomObj.roomVolume.TryGetComponent(out RoomVolume vol))
            {
                vol.SetRoomIndex(index);
                vol.IsRoomDefault(roomObj.isDefault);

                if (roomObj.canSpawn) canSpawnRooms.Add(roomObj);
                if (roomObj.isDefault) defaultRoom = vol;
            }

            index++;
        }

        StartRound();
        enemyToSpawn = enemyList[0].enemyPrefab; // will be replaced with an algorithm that chooses what type of enemy to spawn
    }

    void Update()
    {
        if (enemyDead >= enemyTotal)
        {
            if (waveNum == roundList[roundNum].waveList.Count)
            {
                if (roundNum == roundList.Count)
                {
                    // Add "You win!" stuff here
                }
                else
                {
                    roundNum++;
                    StartRound();
                }
            }
            else
            {
                StartWave();
            }
        }
        else
        {
            if (timer >= frequency)
            {
                GetEnemyToSpawn();
                SpawnEnemy(enemyToSpawn);
                timer = 0;
            }
        }

        timer += Time.deltaTime;
    }

    private void OnValidate()
    {
        UpdateRoomList();
    }

    void StartRound()
    {
        waveNum = 0;

        StartWave();
    }

    void StartWave()
    {
        enemyTotal = 0;
        toSpawnInt = 0;

        Debug.Log(roundList.Count);
        Debug.Log(roundList[roundNum].waveList.Count);
        Debug.Log(roundList[roundNum].waveList[waveNum].waveEnemyList.Count);

        foreach (WaveEnemyData wEData in roundList[roundNum].waveList[waveNum].waveEnemyList)
        {
            enemyTotal += wEData.quantity;
            
            for (int i = 0; i < wEData.quantity; i++)
            {
                enemiesToSpawn.Add(wEData.enemy);
            }
        }
        Debug.Log(enemiesToSpawn.Count);
        waveNum++;
    }

    void GetEnemyToSpawn()
    {
        toSpawnInt++;

        if (toSpawnInt < enemiesToSpawn.Count)
        {
            enemyToSpawn = enemiesToSpawn[toSpawnInt - 1].enemyPrefab;
        }
    }

    public void EnemyKilled()
    {
        enemyDead++;
    }

    void SpawnEnemy(GameObject enemyEntity)
    {
        if (enemyEntity == null) return;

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

    void EditSpawnRooms(RoomData rData)
    {
        for (int i = 0; i < canSpawnRooms.Count; i++)
        {
            if (rData == canSpawnRooms[i])
            {
                canSpawnRooms.RemoveAt(i);

                if (canSpawnRooms.Count == 1) defaultRoom.IsRoomDefault(false);

                return;
            }
        }

        canSpawnRooms.Add(rData);
        defaultRoom.IsRoomDefault(true);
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

    public void ToggleRoomByName(string roomName)
    {
        for (int i = 0; i < roomList.Count; i++)
        {
            if (roomList[i].roomVolume.name == roomName)
            {
                roomList[i].canSpawn = !roomList[i].canSpawn;

                EditSpawnRooms(roomList[i]);

                return;
            }
        }
    }

    public void ToggleRoomByIndex(int roomIndex)
    {
        roomList[roomIndex].canSpawn = !roomList[roomIndex].canSpawn;

        EditSpawnRooms(roomList[roomIndex]);
    }
}
