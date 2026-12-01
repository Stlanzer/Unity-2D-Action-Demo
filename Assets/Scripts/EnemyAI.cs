using System;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    public float patrollingSpeed = 4f;  // 巡逻速度
    public float detectRange;           // 检测范围
    public float chasingSpeed = 6f;     // 追击速度
    public float chasingDuration;       // 追击持续时间
    public float attackRange;           // 攻击距离
    public float attackDuration;        // 攻击持续时间
    public float attackOffset;          // 攻击中心相对角色偏移
    public float damage;                // 伤害
    public float attackCooldown;        // 攻击冷却
    public bool attackPreview;          // 攻击预览
    public LayerMask groundLayer;       // 用于检测“地面”的层
    public Transform target;            // 追踪目标
    private enum EnemyState
    {
        Patrol,
        Chase,
        Attack,
        Stunned
    }
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Health hp;
    [SerializeField] private EnemyState state;              // 当前状态
    [SerializeField] private LayerMask targetLayer;         // 攻击检测层
    [SerializeField] private float detectDistance = 0.1f;   // 检测距离
    private float chasingTimer;                             // 追击计时器
    private float attackTimer;                              // 攻击计时器
    private float attackCooldownTimer;                      // 攻击冷却计时器
    private float facingDirection = 1f;                     // 朝向记录
    private bool hasAttacked;                               // 攻击执行标记
    private Collider2D hitItem;                             // 命中目标
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        hp = GetComponent<Health>();
        if (hp == null)
        {
            Debug.LogError("缺少Health，此脚本禁用", this);
            enabled = false;
            return;
        }
        attackPreview = false;
        targetLayer = 1 << target.gameObject.layer;
    }

    void Update()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f || hp.IsDead)
            return;

        attackCooldownTimer = Mathf.Max(0, attackCooldownTimer - Time.deltaTime);
        
        if (hp.IsStunned && state != EnemyState.Stunned)
        {
            state = EnemyState.Stunned;
        }
        
        switch (state)
        {
            case EnemyState.Patrol:
                Patrol();
                break;
            case EnemyState.Chase:
                Chase();
                break;
            case EnemyState.Attack:
                Attack();
                break;
            case EnemyState.Stunned:
                Stunned();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    
    void FixedUpdate()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f || hp.IsDead || hp.IsStunned)
            return;

        if(state is EnemyState.Patrol or EnemyState.Chase)  
            Move();
    }

    private bool CheckCollision()      // 检测碰撞(墙体)
    {
        Bounds bounds = boxCollider.bounds;
        RaycastHit2D hit = Physics2D.BoxCast(
            bounds.center,      // 起点（中心）
            bounds.size,              // 盒体大小
            0f,                    // 角度
            new Vector2(facingDirection, 0f),                   // 方向
            detectDistance,              // 检测距离
            groundLayer               // 只检测指定层
        );
        return hit.collider != null;
    }

    private bool CheckEdge()
    {
        float direction = facingDirection;
        Bounds bounds = boxCollider.bounds;
        float originX = bounds.center.x + direction * (bounds.size.x / 2f - 0.05f);
        RaycastHit2D edge = Physics2D.Raycast(
            new Vector2(originX,bounds.min.y),
            new Vector2(direction,-1f),
            detectDistance,
            groundLayer
            );
        return edge.collider == null;
    }

    void Facing()                           // 朝向
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facingDirection;
        transform.localScale = scale;
    }

    private float TargetDirection()         // 目标所在方向
    {
        return Mathf.Sign(target.position.x - transform.position.x);
    }

    void Move()
    {
        float xVel;
        if (CheckEdge() || CheckCollision())
            xVel = 0f;
        else xVel = state == EnemyState.Patrol ? patrollingSpeed : chasingSpeed;
        Facing();
        rb.velocity = new Vector2(facingDirection * xVel, rb.velocity.y);
    }

    private bool Hit()                  // 命中检测
    {
        Vector2 attackCenter = transform.position + new Vector3(facingDirection * attackOffset, 0, 0);
        Collider2D hit = Physics2D.OverlapCircle(attackCenter, attackRange, targetLayer);
        hitItem = hit;
        return hit != null;
    }
    
    void Patrol()
    {
        if (CheckEdge() || CheckCollision())
            facingDirection = -facingDirection;
        
        float distance = Vector2.Distance(transform.position, target.position);
        float targetDirection = TargetDirection();
        if(distance < detectRange && targetDirection * facingDirection > 0)
            state = EnemyState.Chase;
    }

    void Chase()
    {
        facingDirection = TargetDirection();
        float distance = Vector2.Distance(transform.position, target.position);
        if (distance > detectRange)
        {
            chasingTimer -= Time.deltaTime;
            if(chasingTimer <= 0)
                state = EnemyState.Patrol;
        }
        else chasingTimer = chasingDuration;
        
        if(distance < attackRange && attackCooldownTimer <= 0)
        {
            rb.velocity = Vector2.zero;
            state = EnemyState.Attack;
            attackTimer = attackDuration;
            hasAttacked = false;
        }
    }
    
    void Attack()
    {
        if(attackTimer <= 0)
        {
            state = EnemyState.Chase;
            attackCooldownTimer = attackCooldown;
            return;
        }
        attackTimer -= Time.deltaTime;
        
        if(hasAttacked || !Hit())
            return;
        
        Health item = hitItem.GetComponentInParent<Health>();
        if (item != null)
        {
            Vector2 hitDir = new Vector2(TargetDirection(), 0f);
            item.TryTakeDamage(damage, hitDir);
        }
        hasAttacked = true;
    }
    
    void Stunned()
    {
        if(!hp.IsStunned)
            state = EnemyState.Chase;
    }
    
    private void OnDrawGizmos()
    {
        if(attackPreview || attackTimer > 0)
        {
            Vector3 attackCenter = transform.position + new Vector3(facingDirection * attackOffset, 0, 0);
            Gizmos.color = Hit() ? Color.green : Color.red;
            Gizmos.DrawWireSphere(attackCenter, attackRange);
        }
    }
}
