using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using NUnit.Framework.Constraints;
using System.Collections;




[System.Serializable]
public class WeaponBaseStats {

    [Tooltip("How much base damage the weapon deals")]
    [SerializeField] public int baseDamage;



    [Tooltip("How many bullets per second the base weapon can fire.")]
    [SerializeField] public float baseFireRate;



    [Tooltip("The base accuracy spread (degrees) x/y of the weapon.")]
    [SerializeField] public Vector2 baseSpread;



    [Tooltip("The base magazine size for this weapon.")]
    [SerializeField] public int baseMagSize;










}

[System.Serializable]
public struct StatMultiplier {
    public string label;
    public float percentage;
    public int quantity;
}

// seperate struct to make a clear distinction when we are using a flat vs multiplier bonus.
[System.Serializable]
public struct StatFlatBonus {
    public string label;
    public int bonusAmount;
    public int quantity;
}


[System.Serializable]
public class WeaponStats : WeaponBaseStats {

    public bool isDirty = false;



    [Sirenix.OdinInspector.ReadOnly, SerializeField] int currentDamage = 0;
    /// <summary>
    /// How much damage the weapon does.
    /// </summary>
    public int Damage {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentDamage;
        }

    }



    Dictionary<string, StatFlatBonus> damage_FlatSources = new();

    [Tooltip("Flat damage increases to this weapon.")]
    [SerializeField] int damageFlatBonus;


    Dictionary<string, StatMultiplier> damage_MultiplierSources = new();

    [Tooltip("Multiplicitive damage increases to this weapon.")]
    [SerializeField] float damageMultiplier = 1;







    /// <summary>
    /// How many bullets are fired per second.
    /// </summary>
    [Sirenix.OdinInspector.ReadOnly, SerializeField] float currentFireRate = 0;

    public float FireRate {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentFireRate;
        }

    }


    Dictionary<string, StatMultiplier> fireRate_MultiplierSources = new();

    [Tooltip("Multiplicative fire rate increases for this weapon.")]
    [SerializeField] float fireRateMultiplier = 1;




    [Sirenix.OdinInspector.ReadOnly, SerializeField] Vector2 currentSpread = Vector2.zero;

    /// <summary>
    /// Maximum range a bullet can be offset from perfectly accurate (degrees). Split between X/Y axis.
    /// </summary>
    public Vector2 Spread {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentSpread;
        }

    }


    Dictionary<string, StatMultiplier> spread_MultiplierSources = new();
    [Tooltip("Multipler to increase/decrease weapon spread.")]
    [SerializeField] float spreadMultiplier = 1;


    [Sirenix.OdinInspector.ReadOnly, SerializeField] int currentMagSize = 0;

    /// <summary>
    /// Maximum capacity for bullets in the magazine.
    /// </summary>
    public int MagSize {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentMagSize;
        }

    }

    Dictionary<string, StatMultiplier> magSize_MultiplierSources = new();
    [Tooltip("Multiplier for the magazine size of this weapon.")]
    [SerializeField] float magSizeMultiplier = 1;




    // we fully recalculate the bonuses/ multipliers instead of just keeping a running total,
    // as it gives us the flexability to REMOVE bonuses later, if we want.
    int Recalculate_FlatBonus(Dictionary<string, StatFlatBonus> bonusSources) {
        int total = 0;
        foreach (var source in bonusSources.Values) total += source.bonusAmount * source.quantity;
        return total;
    }

    float Recalculate_Multipler(Dictionary<string, StatMultiplier> multiplierSources) {
        float total = 1;
        foreach (var source in multiplierSources.Values) {
            float sourceBonus = 0; // this individual source starts at 0 bonus multiplier.
            for (int i = 1; i <= source.quantity; i++) // for every stack of this source, add the bonus % / this stacks number 
                sourceBonus += source.percentage / i; // to the source bonus. This applies deminishing returns. Each stack provides a less effective bonus then the last.
            total *= 1 + sourceBonus;
        }

        return total;
    }



    public void RecalculateStats() {


        // we recalculate all bonuses as this gives us the flexibility to REMOVE bonuses
        // if we want to later. 
        damageMultiplier = Recalculate_Multipler(damage_MultiplierSources);
        damageFlatBonus = Recalculate_FlatBonus(damage_FlatSources);

        fireRateMultiplier = Recalculate_Multipler(fireRate_MultiplierSources);

        spreadMultiplier = Recalculate_Multipler(spread_MultiplierSources);

        magSizeMultiplier = Recalculate_Multipler(magSize_MultiplierSources);

        currentDamage = Mathf.RoundToInt(baseDamage * damageMultiplier) + damageFlatBonus;
        currentFireRate = baseFireRate * fireRateMultiplier;
        currentSpread = baseSpread * spreadMultiplier;
        currentMagSize = Mathf.RoundToInt(baseMagSize * magSizeMultiplier);
    }


}
[System.Serializable]
[CreateAssetMenu(menuName = "Weapon/New Weapon")]
public abstract class BaseWeaponCode : SerializedScriptableObject {
    [SerializeField] WeaponStats Stats;

    Coroutine reloadRoutine = null; // "manually" time the reload with a coroutine.
                                    // Eventually replace this with an animation with events so it aligns with the visual

    public void SetWeaponDirty() { Stats.isDirty = true; }

    public void DirtyCheck() {
        if (Stats.isDirty) {
            Stats.RecalculateStats();
            Stats.isDirty = false;
        }
    }


    public void FireWeapon() {

        DirtyCheck();
        OnWeaponFired();
    }

    public void ReloadWeapon() {
        DirtyCheck();
        // if(reloadRoutine == null)   reloadRoutine = StartCoroutine(ReloadCoroutine);       // <<<--- Need to figure out the best place to get a reference to a gameobject,
        // "manually" time the reload with a coroutine.                                      //        to call StartCoroutine from, as we can't on scriptables.
        // Eventually replace this with an animation with events so it aligns with the visual


    }

    public void CancelReload() {
        //StopCoroutine(reloadRoutine);
    }

    IEnumerator ReloadCoroutine(float duration) {
        yield return new WaitForSeconds(duration);

        //currentMagAmmo = Stats.MagSize;
        reloadRoutine = null;

    }


    protected abstract void OnWeaponFired();
    protected abstract void OnWeaponReload();


}
