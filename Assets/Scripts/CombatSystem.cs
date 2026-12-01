using System;
using UnityEngine;

[Serializable]
public class ComboStep
{
    public float attackRange = 0.5f;           // 攻击范围
    public float attackOffset = 0.5f;          // 攻击中心相对角色中心偏移量
    public float attackDuration = 0.2f;        // 攻击持续时长
    public float damage = 1f;                  // 伤害
}

[RequireComponent(typeof(Health))]
public class CombatSystem : MonoBehaviour
{
    public ComboStep[] combo;
    public float comboTime = 0.2f;             // 连击输入窗口
    public bool attackPreview;
    
    private enum CombatState
    {
        Idle,
        Attacking
    };
    private InputSystem_Actions actions;
    private Health hp;
    [SerializeField] private CombatState state;     // 当前状态
    [SerializeField] private LayerMask targetLayer; // 攻击目标检测层
    private float attackTimer;                      // 攻击计时器
    private float comboTimer;                       // 连击计时器
    [SerializeField] private int comboIndex;        // 连击计数
    private bool hasHit;                            // 攻击检测标记
    private Collider2D hitItem;                     // 命中目标
    
    void Awake()
    {
        hp = GetComponent<Health>();
        if (hp == null)
        {
            Debug.LogError("缺少Health，此脚本禁用", this);
            enabled = false;
            return;
        }
        actions = new InputSystem_Actions();
    }

    void OnEnable()
    {
        actions?.Enable();
        if (hp != null)
            hp.OnDamaged += InterruptAttack;
    }
    
    void Start()
    {
        state = CombatState.Idle;
        attackTimer = 0f;
        attackPreview = false;
    }
    
    void Update()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f || hp.IsStunned || hp.IsDead)
           return;
        
        switch (state)
        {
            case CombatState.Idle:
                break;
            case CombatState.Attacking:
                if(attackTimer > 0)
                {
                    Attacking(combo[comboIndex]);
                    return;
                }
                AttackEnd();
                break;
            default:
                throw new ArgumentException();
        }

        if (actions.Player.Attack.WasPressedThisFrame())
        {
            Attack();
        }
    }
    
    void OnDisable()
    {
        actions?.Disable();
        if (hp != null)
            hp.OnDamaged -= InterruptAttack;
        ResetAttack();
    }
    
    void OnDestroy()
    {
        actions?.Dispose();
    }

    private void InterruptAttack(DamageInfo damage) => ResetAttack();

    private void ResetAttack()
    {
        state = CombatState.Idle;
        attackTimer = 0f;
        comboTimer = 0f;
        comboIndex = 0;
        hasHit = false;
    }
    
    private Vector3 AttackCenter(ComboStep step)
    {
        float facing = Mathf.Sign(transform.localScale.x);
        return transform.position + new Vector3(facing * step.attackOffset, 0, 0);
    }

    private bool Hit(ComboStep step)
    {
        Vector2 attackCenter = AttackCenter(step);
        Collider2D hit = Physics2D.OverlapCircle(attackCenter, step.attackRange, targetLayer);
        hitItem = hit;
        return  hit != null;
    }
    void Attack()
    {
        if (combo == null || combo.Length == 0)
        {
            Debug.LogWarning("未配置连招段");
            return;
        }
        switch (state)
        {
            case(CombatState.Idle):
                state = CombatState.Attacking;
                comboIndex = 0;
                break;
            case(CombatState.Attacking):
                comboIndex = (comboIndex + 1) % combo.Length;
                break;
            default:
                throw new ArgumentException();
        } 
        attackTimer = combo[comboIndex].attackDuration;
        comboTimer = comboTime;
        hasHit = false;
    }

    void Attacking(ComboStep step)
    {
        attackTimer -= Time.deltaTime;
        if (hasHit || !Hit(step))
            return;
        
        Health target = hitItem.GetComponentInParent<Health>();
        if(target != null)
        {
            Vector2 hitDir = (target.transform.position - transform.position).normalized;
            target.TryTakeDamage(step.damage, hitDir);
        }
        hasHit = true;
    }

    void AttackEnd()
    {
        if(comboTimer > 0)
        {
            comboTimer -= Time.deltaTime;
            return;
        }
        state = CombatState.Idle;
    }
    
    private void OnDrawGizmos()
    {
        if (combo == null || combo.Length == 0)
        {
            return;
        }
        int safeIndex = (comboIndex % combo.Length + combo.Length) % combo.Length;
        switch (state)
        {
            case(CombatState.Idle):
                break;
            case(CombatState.Attacking):
                AttackVisualization(combo[safeIndex]);
                break;
            default:
                throw new ArgumentException();
        }
    }

    void AttackVisualization(ComboStep step)
    {
        Vector3 attackCenter = AttackCenter(step);
        Gizmos.color = attackTimer > 0 || attackPreview
            ? (Hit(step) ? Color.green : Color.red)
            : Color.yellow;
        Gizmos.DrawWireSphere(attackCenter, step.attackRange);
    }
}


