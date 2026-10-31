using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 3f;                // 最大生命值
    public float stunTime = 0.1f;               // 硬直时间
    public float knockbackForce = 1f;           // 击退力度
    public float invincibleTime = 0.5f;         // 无敌帧
    public event Action OnDeath;                // 死亡事件
    public event Action OnHealthChanged;        // 记录血量变化
    public bool destroyOnDeath = true;          // 死亡时销毁
    public bool IsStunned => stunTimer > 0;
    public float HealthPercentage => Mathf.Clamp01(currentHealth / maxHealth);
    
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
        if(invincibleTimer > 0)
            invincibleTimer -= Time.deltaTime;
        if(stunTimer > 0)
            stunTimer -= Time.deltaTime;
        if(transform.position.y < -10f)
            Die();
    }
    
    public void TakeDamage(float damage, Vector2 hitDir)
    {
        if(invincibleTimer > 0)
            return;
        stunTimer = stunTime;
        invincibleTimer = invincibleTime;
        currentHealth -= damage;
        rb.velocity = hitDir * knockbackForce;
        OnHealthChanged?.Invoke();
        if(currentHealth > 0)
            return;
        Die();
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
