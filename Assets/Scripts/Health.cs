using System;
using UnityEngine;

public readonly struct DamageInfo
{
    public readonly float Amount;
    public readonly Vector2 Direction;
    public readonly Vector3 Position;
    public readonly bool IsFatal;

    public DamageInfo(float amount, Vector2 direction, Vector3 position, bool isFatal)
    {
        Amount = amount;
        Direction = direction;
        Position = position;
        IsFatal = isFatal;
    }
}

public class Health : MonoBehaviour
{
    public float maxHealth = 3f;                // 最大生命值
    public float stunTime = 0.1f;               // 硬直时间
    public float knockbackForce = 1f;           // 击退力度
    public float invincibleTime = 0.5f;         // 无敌帧
    public event Action OnDeath;                // 死亡事件
    public event Action OnHealthChanged;        // 记录血量变化
    public event Action<DamageInfo> OnDamaged;   // 仅在伤害生效时触发，先于死亡事件
    public bool destroyOnDeath = true;          // 死亡时销毁
    public bool IsStunned => stunTimer > 0;
    public bool IsDead => dead;
    public float HealthPercentage => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
    
    private Rigidbody2D rb;
    private float currentHealth;
    private float stunTimer;
    private float invincibleTimer;
    private bool dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;
    }

    void Update()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f)
            return;

        if(invincibleTimer > 0)
            invincibleTimer -= Time.deltaTime;
        if(stunTimer > 0)
            stunTimer -= Time.deltaTime;
        if(transform.position.y < -10f)
            Die();
    }
    
    public void TakeDamage(float damage, Vector2 hitDir)
    {
        TryTakeDamage(damage, hitDir);
    }

    public bool TryTakeDamage(float damage, Vector2 hitDir)
    {
        if (dead || invincibleTimer > 0f || damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage))
            return false;

        stunTimer = stunTime;
        invincibleTimer = invincibleTime;
        float appliedDamage = Mathf.Min(damage, currentHealth);
        currentHealth = Mathf.Max(0f, currentHealth - damage);
        if (rb != null)
            rb.velocity = hitDir * knockbackForce;
        OnHealthChanged?.Invoke();
        OnDamaged?.Invoke(new DamageInfo(appliedDamage, hitDir, transform.position, currentHealth <= 0f));
        if (currentHealth <= 0f)
            Die();
        return true;
    }

    void Die()
    {
        if (dead) return;
        dead = true;
        OnDeath?.Invoke();
        if(destroyOnDeath)
            Destroy(gameObject);
    }
    
    public void ResetHealth()
    {
        currentHealth = maxHealth;
        stunTimer = 0;
        invincibleTimer = 0;
        dead = false;
        OnHealthChanged?.Invoke();
    }
}
