using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using NUnit.Framework.Constraints;
using System.Collections;
using JetBrains.Annotations;
using System.Xml.Schema;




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
public abstract class StatBonus {
    public string label;
    public StatType statType;
    public float bonusAmount;
    public int quantity;

    public StatBonus(string label, StatType statType, float bonusAmount, int quantity) {
        this.label = label;
        this.statType = statType;
        this.bonusAmount = bonusAmount;
        this.quantity = quantity;
    }
}

// seperate class to make a clear distinction when we are using a flat vs multiplier bonus.
[System.Serializable]
public class StatMultiplier : StatBonus {
    


    public StatMultiplier(string label, StatType statType, float percentage, int quantity) 
        : base (label, statType, percentage, quantity){
        this.label = label;
        this.statType = statType;
        this.bonusAmount = percentage;
        this.quantity = quantity;
    }
}

// seperate class to make a clear distinction when we are using a flat vs multiplier bonus.
[System.Serializable]
public class StatFlatBonus : StatBonus {


    public StatFlatBonus(string label, StatType statType, int bonusAmount, int quantity)
            : base(label, statType, bonusAmount, quantity) {

    }
}


[System.Serializable]
public class WeaponStats : WeaponBaseStats
{

    public bool isDirty = false;



    [Sirenix.OdinInspector.ReadOnly, SerializeField] int currentDamage = 0;
    /// <summary>
    /// How much damage the weapon does.
    /// </summary>
    public int Damage
    {
        get
        {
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

    public float FireRate
    {
        get
        {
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
    public Vector2 Spread
    {
        get
        {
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
    public int MagSize
    {
        get
        {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentMagSize;
        }

    }

    Dictionary<string, StatMultiplier> magSize_MultiplierSources = new();
    [Tooltip("Multiplier for the magazine size of this weapon.")]
    [SerializeField] float magSizeMultiplier = 1;




    // we fully recalculate the bonuses/ multipliers instead of just keeping a running total,
    // as it gives us the flexability to REMOVE bonuses later, if we want.
    int Recalculate_FlatBonus(Dictionary<string, StatFlatBonus> bonusSources)
    {
        int total = 0;
        foreach (var source in bonusSources.Values) total += Mathf.RoundToInt(source.bonusAmount * source.quantity);
        return total;
    }

    float Recalculate_Multipler(Dictionary<string, StatMultiplier> multiplierSources)
    {
        // the specific value of 0.3 makes it so after 10 stacks, you are gaining very close to 50% of the first stack's bonus. 
        const float diminishingReturnPower = 0.3f;  // making the first 10 stacks the most important, and insentivising diversifying into other stats.
        float total = 1;
        foreach (var source in multiplierSources.Values)
        {
            float sourceBonus = 0; // this individual source starts at 0 bonus multiplier.
            for (int i = 1; i <= source.quantity; i++) // for every stack of this source, add the bonus % / this stacks number to the source bonus, ^dRP to adjust the rate it scales.
                sourceBonus += source.bonusAmount/ MathF.Pow(i, diminishingReturnPower); // this applies deminishing returns. Each stack provides a less effective bonus then the last.
            total *= 1 + sourceBonus;
        }

        return total;
    }

    /// <summary>
    ///  dispatch to add to the according stat dictionaries.
    /// </summary>
    /// <param name="type"> What stat we are adding a bonus to (damage, fire rate, etc )</param>
    /// <param name="flatBonus"> The bonus we add to the chosen stat.</param>
    public void AddBonus(StatFlatBonus flatBonus)
    {
        Dictionary<string, StatFlatBonus> 
            sources = flatBonus.statType switch {
            StatType.Damage => damage_FlatSources,
            StatType.FireRate => null, // null because these don't have flat sources.
            StatType.Spread => null,
            StatType.MagSize => null,
            _ => null
        };
        if (sources != null) {
            AddBonus(sources, flatBonus);
        }
    }
    /// <summary>
    ///  dispatch to add to the according stat dictionaries.
    /// </summary>
    /// <param name="type"> What stat we are adding a bonus to (damage, fire rate, etc )</param>
    /// <param name="multBonus"> The bonus we add to the chosen stat.</param>
    public void AddBonus(StatMultiplier multBonus) {
        Dictionary<string, StatMultiplier>
            sources = multBonus.statType switch {
                StatType.Damage => damage_MultiplierSources,
                StatType.FireRate => fireRate_MultiplierSources,
                StatType.Spread => spread_MultiplierSources,
                StatType.MagSize => magSize_MultiplierSources,
                _ => null
            };
        if(sources != null) {
            AddBonus(sources, multBonus);
        }
    }
    /// <summary>
    /// Actually adds the stat bonus to the proper dictionary.<br/>
    /// If dictionary already contains a bonus with the same label, it will increment the quantity instead.
    /// </summary>
    private void AddBonus<T>(Dictionary<string, T> dict , T newBonus) where T : StatBonus {
        string label = newBonus.label;

        if (dict.TryGetValue(label, out T existingBonus))
            existingBonus.quantity++;
        else
            dict.Add(label, newBonus);
    }



    public void RecalculateStats()
    {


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


[Serializable] public enum StatType{
    Damage, 
    FireRate,
    Spread,
    MagSize,

}

[System.Serializable]
[CreateAssetMenu(menuName = "Weapon/New Weapon")]
public abstract class BaseWeaponCode : SerializedScriptableObject
{
    [SerializeField] WeaponStats Stats;

    Coroutine reloadRoutine = null; // "manually" time the reload with a coroutine.
                                    // Eventually replace this with an animation with events so it aligns with the visual

    public void SetWeaponDirty() { Stats.isDirty = true; }

    public void DirtyCheck()
    {
        if (Stats.isDirty)
        {
            Stats.RecalculateStats();
            Stats.isDirty = false;
        }
    }


    public void FireWeapon()
    {

        DirtyCheck();
        OnWeaponFired();
    }

    public void ReloadWeapon()
    {
        DirtyCheck();
        // if(reloadRoutine == null)   reloadRoutine = StartCoroutine(ReloadCoroutine);       // <<<--- Need to figure out the best place to get a reference to a gameobject,
        // "manually" time the reload with a coroutine.                                      //        to call StartCoroutine from, as we can't on scriptables.
        // Eventually replace this with an animation with events so it aligns with the visual
    }

    public void CancelReload()
    {
        //StopCoroutine(reloadRoutine);
    }

    IEnumerator ReloadCoroutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        //currentMagAmmo = Stats.MagSize;
        reloadRoutine = null;

    }


    protected abstract void OnWeaponFired();
    protected abstract void OnWeaponReload();


    protected virtual void UpgradeWeapon(StatFlatBonus flatBonus) => Stats.AddBonus(flatBonus);

    protected virtual void UpgradeWeapon(StatMultiplier multBonus) => Stats.AddBonus(multBonus);
    


}
