using UnityEngine;

public interface IDamageable {


    public int CurrentHealth { get; }
    public abstract void TakeDamage(int amount);
    public abstract void Heal(int amount);



}

