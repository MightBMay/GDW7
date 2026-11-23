using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class EnemyData
{
    public GameObject enemyPrefab;
    public int baseHealth;
    public int baseDamage;
    public int baseSpeed;
    public int baseDifficulty;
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
    public bool infiniteRound = false;
    bool victory = false;
    float timer = 0;
    int index = 0;

    EnemyData enemyToSpawn;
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

        if (canSpawnRooms.Count == 1)
        {
            canSpawnRooms[0].isDefault = true;
        }

        StartRound();
    }

    void Update()
    {
        if (enemyDead >= enemyTotal)
        {
            if (waveNum == roundList[roundNum].waveList.Count - 1)
            {
                if (roundNum == roundList.Count - 1)
                {
                    if (infiniteRound == false & victory == false)
                    {
                        // Add "You win!" stuff here
                        Debug.Log("YOU WIN!!");
                        victory = true;
                    }
                }
                else
                {
                    roundNum++;
                    StartRound();
                }
            }
            else
            {
                waveNum++;
                StartWave();
            }
        }
        else if (toSpawnInt < enemiesToSpawn.Count)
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

        Debug.Log("There are " + roundList.Count + " rounds.");
        Debug.Log("There are " + roundList[roundNum].waveList.Count + " waves in this round.");
        Debug.Log("There are " + roundList[roundNum].waveList[waveNum].waveEnemyList.Count + " enemies in this wave.");

        foreach (WaveEnemyData wEData in roundList[roundNum].waveList[waveNum].waveEnemyList)
        {            
            for (int i = 0; i < wEData.quantity; i++)
            {
                enemiesToSpawn.Add(wEData.enemy);
            }
        }
        Debug.Log(enemiesToSpawn.Count);
        ShuffleList(enemiesToSpawn);
        enemyTotal = enemiesToSpawn.Count;
    }

    void GetEnemyToSpawn() // will be replaced with an algorithm that chooses what type of enemy to spawn
    {
        toSpawnInt++;

        if (toSpawnInt < enemiesToSpawn.Count)
        {
            enemyToSpawn = enemiesToSpawn[toSpawnInt - 1];
        }
    }

    public void EnemyKilled()
    {
        enemyDead++;
    }

    void SpawnEnemy(EnemyData enemyEntity)
    {
        if (enemyEntity == null) return;

        int k = UnityEngine.Random.Range(0, canSpawnRooms.Count);

        if (canSpawnRooms[k].spawnPoints.Count > 0)
        {
            GameObject enemyInstance = Instantiate(enemyEntity.enemyPrefab, canSpawnRooms[k].spawnPoints[UnityEngine.Random.Range(0, canSpawnRooms[k].spawnPoints.Count)].transform.position, Quaternion.identity);
            //EnemySpawnStats(enemyEntity);

            int modifier = CalcDifficultyMod(enemyEntity.baseDifficulty);

            if (enemyInstance.TryGetComponent(out Enemy eComponent))
            {
                eComponent.SetMaxHealth(enemyEntity.baseHealth * modifier);
                eComponent.SetSpeed(enemyEntity.baseSpeed * modifier);
                eComponent.SetDamage(enemyEntity.baseDamage * modifier);
            }
        }
        else
        {
            spawnVolume = canSpawnRooms[k].roomVolume.GetComponent<BoxCollider>();

            if (spawnVolume == null) return;

            Vector3 randomPoint = GetRandomPointInBounds(spawnVolume.bounds);

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, maxSampleDistance, NavMesh.AllAreas))
            {
                GameObject enemyInstance = Instantiate(enemyEntity.enemyPrefab, hit.position, Quaternion.identity);
                //EnemySpawnStats(enemyEntity);

                int modifier = CalcDifficultyMod(enemyEntity.baseDifficulty);

                if (enemyInstance.TryGetComponent(out Enemy eComponent))
                {
                    eComponent.SetMaxHealth(enemyEntity.baseHealth * modifier);
                    eComponent.SetSpeed(enemyEntity.baseSpeed * modifier);
                    eComponent.SetDamage(enemyEntity.baseDamage * modifier);
                }
            }
            else
            {
                Debug.LogWarning("Could not find a valid NavMesh point inside the volume.");
            }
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

    void EnemySpawnStats(EnemyData theEnemy)
    {
        int modifier = CalcDifficultyMod(theEnemy.baseDifficulty);

        if (theEnemy.enemyPrefab.TryGetComponent(out Enemy eComponent))
        {
            eComponent.SetMaxHealth(theEnemy.baseHealth * modifier);
            eComponent.SetSpeed(theEnemy.baseSpeed * modifier);
            eComponent.SetDamage(theEnemy.baseDamage * modifier);
        }
    }

    int CalcDifficultyMod(int num) //Will have an algorithm of sorts to calculate the modifier. Might also be different for each stat
    {
        return num;
    }

    void EditSpawnRooms(RoomData rData)
    {
        if (rData.canSpawn)
        {
            canSpawnRooms.Add(rData);
        }
        else
        {
            for (int i = 0; i < canSpawnRooms.Count; i++)
            {
                if (rData == canSpawnRooms[i])
                {
                    canSpawnRooms.RemoveAt(i);

                    return;
                }
            }
        }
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

    public void ToggleRoomByName(string roomName, bool isOn)
    {
        for (int i = 0; i < roomList.Count; i++)
        {
            if (roomList[i].roomVolume.name == roomName)
            {
                ToggleRoom(i, isOn);

                return;
            }
        }
    }

    public void ToggleRoomByIndex(int roomIndex, bool isOn)
    {
        ToggleRoom(roomIndex, isOn);
    }

    void ToggleRoom(int num, bool isOn)
    {
        if (roomList[num].canSpawn != isOn)
        {
            if (isOn == false & canSpawnRooms.Count > 1)
            {
                roomList[num].canSpawn = isOn;

                EditSpawnRooms(roomList[num]);

                if (canSpawnRooms.Count == 1)
                {
                    roomList[0].isDefault = true;
                }
            }
            else if (isOn == true)
            {
                roomList[num].canSpawn = isOn;

                EditSpawnRooms(roomList[num]);

                roomList[0].isDefault = false;
            }
        }
    }

    void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);

            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}
