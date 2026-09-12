using UnityEngine;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System;
public class BasicEnemy : MonoBehaviour, IDamageable
{


    [SerializeField] protected int curHealth;
    public int CurrentHealth => curHealth;

    [SerializeField] protected int maxHealth;
    public int MaxHealth => maxHealth;

#if UNITY_EDITOR
    [Button("Heal To Full")]
    void HealToFull() {
        int healAmount = maxHealth - curHealth;
        curHealth = maxHealth;
        healthbar.UpdateValue(healAmount, curHealth, maxHealth);
    }

#endif
    [SerializeField] protected ResourceBar healthbar;
#if UNITY_EDITOR
    [Button("TakeDamage")]
#endif

    public void TakeDamage(int amount) {
        curHealth -= amount;
        healthbar.UpdateValue(-amount, curHealth, maxHealth);
    }
    public void Heal(int amount) {
        curHealth += amount;
        healthbar.UpdateValue(amount, curHealth, maxHealth);
    }


    public void OnEnemyKill() {
  
    }


    static protected Transform playerTransform;



    [SerializeField] protected List<HitboxData> hitboxes;


    void Awake() {
        // assign player target the first time we spawn an enemy.
        if (playerTransform == null) playerTransform = FindFirstObjectByType<PlayerController>().transform;

        foreach (var hitbox in hitboxes) hitbox.owner = this;
    }

   

  
}
