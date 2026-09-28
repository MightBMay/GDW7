using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EnemyData
{
    public GameObject enemyPrefab;
    public float baseHealth;
    public float baseDamage;
    public float baseSpeed;
    public float baseDifficulty;
}

public class HordeShooterTool : MonoBehaviour
{
    public List<EnemyData> enemyList = new List<EnemyData>();
    public float frequency;
    float timer = 0;

    void Update()
    {
        if (timer >= frequency)
        {
            Instantiate(enemyList[0].enemyPrefab, new Vector3(0,1.5f,0), Quaternion.identity);
            timer = 0;
        }

        timer += Time.deltaTime;
    }
}
