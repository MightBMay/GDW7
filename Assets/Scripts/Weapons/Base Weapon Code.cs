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
    [SerializeField] protected int baseDamage;



    [Tooltip("How many bullets per second the base weapon can fire.")]
    [SerializeField] protected float baseFireRate;



    [Tooltip("The base accuracy spread (degrees) x/y of the weapon.")]
    [SerializeField] protected Vector2 baseSpread;



    [Tooltip("The base magazine size for this weapon.")]
    [SerializeField] protected int baseMagSize;

    [Tooltip("The base reload speed for this weapon.")]
    [SerializeField] protected float baseReloadSpeed;


    [SerializeField] protected int PointMultilpier = 1;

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
        : base(label, statType, percentage, quantity) {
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
public class WeaponStats : WeaponBaseStats {

    public bool isDirty = false;



    [Sirenix.OdinInspector.ReadOnly, SerializeField] int currentDamage = -1;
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
    [Sirenix.OdinInspector.ReadOnly, SerializeField] float currentFireRate = -1;

    public float FireRate {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentFireRate;
        }

    }


    Dictionary<string, StatMultiplier> fireRate_MultiplierSources = new();

    [Tooltip("Multiplicative fire rate increases for this weapon.")]
    [SerializeField] float fireRateMultiplier = 1;

    WaitForSeconds fireRateWaitForSeconds; // Cached whenever we update the fire rate. Used in the firing coroutine to delay between each shot.
    public WaitForSeconds FireRateWaitForSeconds => fireRateWaitForSeconds;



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


    [Sirenix.OdinInspector.ReadOnly, SerializeField] int currentMagSize = -1;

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





    [Sirenix.OdinInspector.ReadOnly, SerializeField] float currentReloadSpeed = -1;

    public float ReloadSpeed {
        get {
            if (isDirty) RecalculateStats(); // recalc if dirty.
            return currentReloadSpeed;
        }
    }

    Dictionary<string, StatMultiplier> reloadSpeed_MultiplierSources = new();
    [Tooltip("Multiplier for reload speed of this weapon.")]
    [SerializeField] float reloadSpeedMultiplier = 1;



    public int PointMultiplier => PointMultilpier;



    // we fully recalculate the bonuses/ multipliers instead of just keeping a running total,
    // as it gives us the flexability to REMOVE bonuses later, if we want.
    int Recalculate_FlatBonus(Dictionary<string, StatFlatBonus> bonusSources) {
        int total = 0;
        foreach (var source in bonusSources.Values) total += Mathf.RoundToInt(source.bonusAmount * source.quantity);
        return total;
    }

    float Recalculate_Multipler(Dictionary<string, StatMultiplier> multiplierSources) {
        // the specific value of 0.3 makes it so after 10 stacks, you are gaining very close to 50% of the first stack's bonus. 
        const float diminishingReturnPower = 0.3f;  // making the first 10 stacks the most important, and insentivising diversifying into other stats.
        float total = 1;
        foreach (var source in multiplierSources.Values) {
            float sourceBonus = 0; // this individual source starts at 0 bonus multiplier.
            for (int i = 1; i <= source.quantity; i++) // for every stack of this source, add the bonus % / this stacks number to the source bonus, ^dRP to adjust the rate it scales.
                sourceBonus += source.bonusAmount / MathF.Pow(i, diminishingReturnPower); // this applies deminishing returns. Each stack provides a less effective bonus then the last.
            total *= 1 + sourceBonus;
        }

        return total;
    }

    /// <summary>
    ///  dispatch to add to the according stat dictionaries.
    /// </summary>
    /// <param name="type"> What stat we are adding a bonus to (damage, fire rate, etc )</param>
    /// <param name="flatBonus"> The bonus we add to the chosen stat.</param>
    public void AddBonus(StatFlatBonus flatBonus) {
        Dictionary<string, StatFlatBonus>
            sources = flatBonus.statType switch {
                StatType.Damage => damage_FlatSources,
                StatType.FireRate => null, // null because these don't have flat sources.
                StatType.Spread => null,
                StatType.MagSize => null,
                StatType.ReloadSpeed => null,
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
                StatType.ReloadSpeed => reloadSpeed_MultiplierSources,
                _ => null
            };
        if (sources != null) {
            AddBonus(sources, multBonus);
        }
    }
    /// <summary>
    /// Actually adds the stat bonus to the proper dictionary.<br/>
    /// If dictionary already contains a bonus with the same label, it will increment the quantity instead.
    /// </summary>
    private void AddBonus<T>(Dictionary<string, T> dict, T newBonus) where T : StatBonus {
        string label = newBonus.label;

        if (dict.TryGetValue(label, out T existingBonus))
            existingBonus.quantity++;
        else
            dict.Add(label, newBonus);
    }



    public void RecalculateStats() {


        // we recalculate all bonuses as this gives us the flexibility to REMOVE bonuses
        // if we want to later. 
        damageMultiplier = Recalculate_Multipler(damage_MultiplierSources);
        damageFlatBonus = Recalculate_FlatBonus(damage_FlatSources);

        fireRateMultiplier = Recalculate_Multipler(fireRate_MultiplierSources);

        spreadMultiplier = Recalculate_Multipler(spread_MultiplierSources);

        magSizeMultiplier = Recalculate_Multipler(magSize_MultiplierSources);

        reloadSpeedMultiplier = Recalculate_Multipler(reloadSpeed_MultiplierSources);


        currentDamage = Mathf.RoundToInt(baseDamage * damageMultiplier) + damageFlatBonus;
        currentFireRate = baseFireRate * fireRateMultiplier;
        fireRateWaitForSeconds = new WaitForSeconds(1 / currentFireRate);
        currentSpread = baseSpread * spreadMultiplier;
        currentMagSize = Mathf.RoundToInt(baseMagSize * magSizeMultiplier);
        currentReloadSpeed = baseReloadSpeed * reloadSpeedMultiplier;
    }


}


[Serializable]
public enum StatType {
    Damage,
    FireRate,
    Spread,
    MagSize,
    ReloadSpeed,

}

[System.Serializable]
[CreateAssetMenu(menuName = "Weapon/New Weapon")]
public abstract class BaseWeaponCode : SerializedScriptableObject {
    [SerializeField] protected WeaponStats stats;
    [SerializeField] protected int currentMagAmmo = 0;
    [SerializeField] protected CrosshairMode crosshairMode;

    public WeaponStats Stats => stats;

    [NonSerialized] Coroutine reloadRoutine = null; // "manually" time the reload with a coroutine.
                                                    // Eventually replace this with an animation with events so it aligns with the visual

    [NonSerialized] Coroutine fireRoutine = null; // handles the period between shots of this weapon.

    protected Transform playerTransform;
    protected Player player;

    static protected int enemyLayerMask;


    static protected Transform camTransform;

    protected virtual void OnEnable() {
        currentMagAmmo = Stats.MagSize;
    }


    protected virtual void OnDisable() {
        reloadRoutine = null;
        fireRoutine = null;
    }

    public void SetPlayer(Player newPlayer) {
        player = newPlayer;
        playerTransform = newPlayer.transform;

        enemyLayerMask = LayerMask.GetMask("Enemy");
        camTransform = Camera.main.transform;

    }

    public virtual void UpgradeWeapon(StatFlatBonus flatBonus) {
        SetWeaponDirty();
        stats.AddBonus(flatBonus);
    }

    public virtual void UpgradeWeapon(StatMultiplier multBonus) {
        SetWeaponDirty();
        stats.AddBonus(multBonus);
    }

    public void SetWeaponDirty() { stats.isDirty = true; }

    public void DirtyCheck() {
        if (stats.isDirty) {
            stats.RecalculateStats();
            stats.isDirty = false;
            player.UpdateCrosshair(Stats.Spread, crosshairMode);

        }
    }




    protected abstract void OnWeaponFired();
    protected abstract void OnWeaponReload();


    /*
     
     Weapon Firing Pipeline / instructions.


    Call FireWeapon() when mouse is clicked.


    When making new weapons, override OnWeaponFired() to :
    - Call GetShotDirection()
    - Call FireRaycast()

    if FireRaycast returns != null, 
        if(TryGetComponent<HitboxData>(out HitboxData hitbox))
            hitbox.owner.TakeDamage(Stats.currentDamage * hitbox.damageMultiplier)

    */

    public void FireWeapon() {
        if (fireRoutine != null) return; // if in the duration between shots (determined by fire rate) do not shoot.

        DirtyCheck();
        if (currentMagAmmo > 0) {
            OnWeaponFired();
            fireRoutine = player.StartCoroutine(FireRateCoroutine(Stats.FireRateWaitForSeconds));
            currentMagAmmo--;
        }
        if (currentMagAmmo <= 0) // if the firing of the weapon just brought us to or below 0 ammo, reload automatically.
            ReloadWeapon();
    }




    IEnumerator FireRateCoroutine(WaitForSeconds wait) {
        yield return wait;
        fireRoutine = null;
    }


    public void ReloadWeapon() {
        DirtyCheck();
        if (reloadRoutine == null)   // player is used here as we need a gameobject/mono script to call startcoroutine.      
            reloadRoutine = player.StartCoroutine(ReloadCoroutine(stats.ReloadSpeed));
        // "manually" time the reload with a coroutine.                                    
        // eventually replace this with an animation with events so it aligns with the visual.
    }

    public void CancelReload() {
        player.StopCoroutine(reloadRoutine);
    }

    IEnumerator ReloadCoroutine(float duration) {
        yield return new WaitForSeconds(duration);
        currentMagAmmo = stats.MagSize;
        reloadRoutine = null;

    }



    /// <summary>
    /// Apply spread to the Camera's forward vector to get a direction for our shots.
    /// </summary>
    /// <param name="spread"> amount of spread (degrees) to spread the shot by.</param>
    /// <param name="fixedSpread"> when true, will rotate the shot direction by exactly <paramref name="spread"/>, instead of randomly from the range -/+ spread</param>
    protected Vector3 GetShotDirection(Vector2 spread, bool fixedSpread = false) {


        Vector2 halfSpread = spread * 0.5f;

        Vector2 offset =
            fixedSpread ?
            halfSpread :
            new Vector2(
                UnityEngine.Random.Range(-halfSpread.x, halfSpread.x),
                UnityEngine.Random.Range(-halfSpread.y, halfSpread.y)
            );




        // rotate cam.forward by the offset angles around the camera's local right/up axes
        Quaternion spreadRotation = Quaternion.AngleAxis(offset.y, camTransform.up) *
                                     Quaternion.AngleAxis(offset.x, camTransform.right);

        return spreadRotation * camTransform.forward;

    }

    /// <summary>
    /// Fires a raycast in <paramref name="direction"/>, for <paramref name="distance"/> units, and returns the Collider on the Enemy layer if it hits one.
    /// </summary>
    /// <param name="direction"></param>
    /// <param name="distance"></param>
    /// <returns></returns>
    protected Collider FireRaycast(Vector3 direction, float distance) {

        if (Physics.Raycast(camTransform.position, direction, out RaycastHit hit, distance, enemyLayerMask))
            return hit.collider;
        return null;
    }



}
