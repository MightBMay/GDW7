using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;


// capsule collider is used to prevent enemies from pathing through eachother. 
[RequireComponent(typeof(CapsuleCollider), typeof(Rigidbody), typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour, IDamageable {


    static Player player;

    [FoldoutGroup("Enemy Stats"), SerializeField] protected int curHealth;
    public int CurrentHealth => curHealth;

    [FoldoutGroup("Enemy Stats"), SerializeField] protected int maxHealth;
    public int MaxHealth => maxHealth;

    [FoldoutGroup("Enemy Stats"), SerializeField] protected int damage;
    public int Damage => damage;


    [FoldoutGroup("Enemy Stats"), SerializeField] protected float attackRange = 2f;
    [FoldoutGroup("Enemy Stats"), SerializeField] protected float attackCooldown = 1.5f;

    float nextAttackTime;


    [FoldoutGroup("References"), SerializeField] protected List<HitboxData> hitboxes;
    [FoldoutGroup("References"), SerializeField] protected ResourceBar healthbar;
    [FoldoutGroup("References"), SerializeField] NavMeshAgent navAgent;

    [FoldoutGroup("Enemy SFX"), SerializeField] List<AudioClip> deathSFX = new List<AudioClip>();

    HordeShooterTool hSTool;
    [SerializeField] Animator animator;

    private void Start() {
        if (!player) player = FindFirstObjectByType<Player>();
        hSTool = FindAnyObjectByType<HordeShooterTool>();
       // TryGetComponent(out animator);
    }

    // if the player moved less then N units since the last SetMoveDestination() call, ignore it.
    readonly float minRecalculationDistance = 0.5f;
    static float navMeshMinRecalculationDistance = -1; // minRecalculation is cached this way so that we only ever calculate it a single time.
    public virtual float MinRecalculationDistance {
        get {
            if (navMeshMinRecalculationDistance < 0)
                navMeshMinRecalculationDistance = minRecalculationDistance * minRecalculationDistance;
            return navMeshMinRecalculationDistance;
        }
    }

    protected Vector3 lastSetDestination = Vector2.zero;
    public virtual void SetMoveDestination(Vector3 newDestination) {
        if (navAgent == null) return;

        float distSQ = (newDestination - lastSetDestination).sqrMagnitude;

        if (distSQ < MinRecalculationDistance) return;

        navAgent.SetDestination(newDestination);
        lastSetDestination = newDestination;
    }

#if UNITY_EDITOR
    [PropertyOrder(-2), Button("Heal To Full")]
    void HealToFull() => Heal(maxHealth - curHealth);

#endif

    public void Attack() {
        // Do stuff for attacking in here
        animator.SetTrigger("Attack");

        player.TakeDamage(Damage);

    }

    public virtual void TakeDamage(int amount) {
        curHealth -= amount;
        if (healthbar != null)
            healthbar.UpdateValue(-amount, curHealth, maxHealth);

        animator.SetTrigger("Take Damage");

        if (curHealth < maxHealth / 2)
            animator.SetBool("IsHurt", true);

        if (curHealth <= 0) OnEnemyKill();

    }
    public virtual void Heal(int amount) {
        curHealth += amount;
        if (healthbar != null)
            healthbar?.UpdateValue(amount, curHealth, maxHealth);

        if (curHealth >= maxHealth / 2)
            animator.SetBool("IsHurt", false);
    }

    public virtual void OnEnemyKill() {
        hSTool.EnemyKilled();

        if (AudioManager.instance != null) {
            AudioManager.instance.PlaySFX(deathSFX[Random.Range(0, deathSFX.Count)]);
        }

        StartCoroutine(PlayAndWait());

        Destroy(gameObject);
        EnemyManager.instance.RemoveEnemy(this);

        // give the player money or wtv here as well.
    }

    IEnumerator PlayAndWait() {
        animator.SetTrigger("Dead");

        yield return null;

        yield return new WaitUntil(() => !animator.IsInTransition(0) &&
            animator.GetCurrentAnimatorStateInfo(0).IsName("Death") &&
            animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1.0f);
    }

    public void SetMaxHealth(int hNum) {
        maxHealth = hNum;
        curHealth = maxHealth;

        if (healthbar != null)
            healthbar.UpdateValue(-0, curHealth, maxHealth);
    }

    public void SetDamage(int dNum) {
        damage = dNum;
    }

    public void SetSpeed(int sNum) {
        if (gameObject.TryGetComponent(out NavMeshAgent nMAgent)) {
            nMAgent.speed = sNum;
        }
    }

    void Awake() {
        if (hitboxes.Count <= 0) return;

        foreach (var hitbox in hitboxes) hitbox.owner = this;
    }



    protected virtual void Update() {
        if (!player) return;
        if (Time.time < nextAttackTime) return;

        // Squared distance avoids a sqrt every frame.
        Vector3 toPlayer = player.Position - transform.position;
        toPlayer.y = 0f; // ignore height differences; remove if you want true 3D range

        if (toPlayer.sqrMagnitude <= attackRange * attackRange) {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }


    void OnDrawGizmosSelected() {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
