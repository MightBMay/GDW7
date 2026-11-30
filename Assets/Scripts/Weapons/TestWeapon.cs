using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

[CreateAssetMenu(menuName = "Weapon/Test Weapon")]
public class TestWeapon : BaseWeaponCode {
    protected override void OnWeaponFired() {
        Vector3 direction = GetShotDirection(stats.Spread);
        Collider hitboxCollider = FireRaycast(direction, 1000);
        if (!hitboxCollider) return;

        if (hitboxCollider.TryGetComponent<HitboxData>(out HitboxData hitbox)) {
            int damageAmount = Mathf.RoundToInt(stats.Damage * hitbox.damageMultiplier);
            hitbox.owner.TakeDamage(damageAmount);

            PointsMangager.instance.GivePoints(stats);


            Debug.Log($"hit enemy in {hitboxCollider.name} for {damageAmount} damage");
        }


        else if(hitboxCollider.TryGetComponent<IDamageable>(out IDamageable enemy)) {
            int damageAmount = stats.Damage;
            enemy.TakeDamage(damageAmount);
            PointsMangager.instance.GivePoints(stats);
            Debug.Log($"Damagable (no hitboxes) Hit for {damageAmount}");
        }
    }

    protected override void OnWeaponReload() {
        ReloadWeapon();
    }

}
