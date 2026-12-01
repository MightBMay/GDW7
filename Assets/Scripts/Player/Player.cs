using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Player : MonoBehaviour, IDamageable {

    [FoldoutGroup("Stats")]
    [FoldoutGroup("Stats/Health"), SerializeField] int curHp;
    [FoldoutGroup("Stats/Health"), SerializeField] int maxHp;
    [FoldoutGroup("Stats/Health"), SerializeField] int regenAmount;
    [FoldoutGroup("Stats/Health"), SerializeField] float healPostHitDelay = 3.5f;


    [FoldoutGroup("References"), SerializeField] ResourceBar healthBar;
    [FoldoutGroup("References"), SerializeField] AdaptiveCrosshair crosshair;

    [SerializeField] PlayerController playerController;
    [SerializeField] BaseWeaponCode weapon;
    public BaseWeaponCode Weapon => weapon;

    public int CurrentHealth => curHp;

    public Vector3 Position => playerController.transform.position;

    [FoldoutGroup("Player SFX")]
    [FoldoutGroup("Player SFX"), SerializeField] AudioClip playerDeath;
    [FoldoutGroup("Player SFX"), SerializeField] List<AudioClip> walkSFX = new List<AudioClip>();
    [FoldoutGroup("Player SFX"), SerializeField] List<AudioClip> gunSFX = new List<AudioClip>();
    [FoldoutGroup("Player SFX"), SerializeField] AudioClip meleeAttack;
    [FoldoutGroup("Player SFX"), SerializeField] AudioClip meleeHit;
    [FoldoutGroup("Player SFX"), SerializeField] AudioClip rangeAttack;
    [FoldoutGroup("Player SFX"), SerializeField] AudioClip grenade;

    public Image gameOver;
    public float alphaTime = 1.5f;
    bool isDead = false;
    float timeLastHit = Mathf.NegativeInfinity;

    /// <summary>
    /// Deal damage to the player equal to <paramref name="amount"/>
    /// </summary>
    public void TakeDamage(int amount) {
        curHp -= amount;
        timeLastHit = Time.time;
        if (curHp <= 0) KillPlayer();
        if (healthBar == null) return;
        healthBar.UpdateValue(-amount, curHp, maxHp);
    }

    /// <summary>
    /// Heal health to the player equal to <paramref name="amount"/>
    /// </summary>
    public void Heal(int amount) {
        if (amount <= 0 || curHp >= maxHp) return;

        int actualHealed = Mathf.Min(amount, maxHp - curHp);
        curHp += actualHealed;

        if (healthBar == null) return;
        healthBar.UpdateValue(actualHealed, curHp, maxHp);
    }

    void KillPlayer()
    {
        //prevent player from moving around

        if (gameOver != null & isDead == false)
        {
            isDead = true;
            AudioManager.instance.PlaySFX(playerDeath);
            StartCoroutine(FadeTo(1f));
        }
    }

    IEnumerator FadeTo(float targetAlpha)
    {
        Color startColor = gameOver.color;
        float startAlpha = startColor.a;
        float elapsed = 0f;

        while (elapsed < alphaTime)
        {
            elapsed += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / alphaTime);
            gameOver.color = new Color(startColor.r, startColor.g, startColor.b, newAlpha);
            yield return null;
        }
    }

    private void Awake() {
        if(playerController == null) GetComponentInChildren<PlayerController>();
        if(weapon != null ) weapon.SetPlayer(this);
    }

    void OnEnable() {
        if(playerController!= null) playerController.playerInput.Player.Attack.performed += OnFireWeapon;
    }

    void OnDisable() {
        if (playerController != null) playerController.playerInput.Player.Attack.performed -= OnFireWeapon;
    }


    public void UpdateCrosshair(Vector2 newSpread) {
        if (crosshair == null) return;
        crosshair.TargetSpread = newSpread;
    }

    float regenTimer = 0;
    private void Update() {
        if (Time.time - timeLastHit > healPostHitDelay) {
            regenTimer -= Time.deltaTime;
            if(regenTimer <= 0) {
                Heal(regenAmount);
                regenTimer = 1;
            }
        }
    }

    public void UpdateCrosshair(Vector2 newSpread, CrosshairMode mode) {
        if (crosshair == null) return;

        crosshair.TargetSpread = newSpread;
        crosshair.Mode = mode;
    }

    void OnFireWeapon(InputAction.CallbackContext ctx) {
        weapon.FireWeapon();

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(rangeAttack);
        }

        if (crosshair != null) 
            crosshair.TargetSpread = weapon.Stats.Spread;            
    }

#if UNITY_EDITOR // these are editor only utiltiy functions, so exclude from builds.

    [PropertyOrder(1), FoldoutGroup("Stats/Health/Testing"), SerializeField, NumericStep(1, minValue: 0)] int healthChangeAmount;

    [PropertyOrder(0), HorizontalGroup("Stats/Health/Testing/Split", 0.4f), Button("Damage")]
    void TakeDamage() {
        curHp -= healthChangeAmount;
        if (healthBar == null) return;
        healthBar.UpdateValue(-healthChangeAmount, curHp, maxHp);
    }

    [PropertyOrder(0), HorizontalGroup("Stats/Health/Testing/Split", 0.4f), Button("Heal")]
    void Heal() {
        curHp += healthChangeAmount;
        if (healthBar == null) return;
        healthBar.UpdateValue(healthChangeAmount, curHp, maxHp);
    }
    [PropertyOrder(0), HorizontalGroup("Stats/Health/Testing/Split", 0.2f), Button("Set Full")]
    void SetFull() {
        int delta = maxHp - curHp;
        curHp = maxHp;
        if (healthBar == null) return;
        healthBar.UpdateValue(delta, curHp, maxHp);
    }
#endif
}
