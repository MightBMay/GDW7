using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

[CreateAssetMenu(menuName = "Weapon/Test Weapon")]
public class TestWeapon : BaseWeaponCode
{
    protected override void OnWeaponFired() {
        Vector3 direction = GetShotDirection(Stats.Spread);
        Collider hitboxCollider = FireRaycast(direction, 1000);
        if (hitboxCollider)
            if (hitboxCollider.TryGetComponent<HitboxData>(out HitboxData hitbox)) {
                int damageAmount = Mathf.RoundToInt(Stats.Damage * hitbox.damageMultiplier);
                hitbox.owner.TakeDamage(damageAmount);


                Debug.Log($"hit enemy in {hitboxCollider.name} for {damageAmount} damage");
            }
    }

    protected override void OnWeaponReload() {
        ReloadWeapon();
    }

}
