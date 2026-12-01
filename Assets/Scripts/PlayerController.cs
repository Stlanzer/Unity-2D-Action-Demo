using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 8f;                // 行走速度
    public float runSpeed = 14f;                // 奔跑速度
    public float airSpeed = 14f;                // 空中速度
    public float wallPushSpeed = 8f;            // 离墙速度
    public float jumpForce = 12f;               // 跳跃力度
    public float airJumpForce = 8f;             // 多段跳力度
    public int extraJumps = 1;                  // 多段跳跃
    public float fallGravityMultiplier = 2.5f;  // 下落加速
    public LayerMask groundLayer;               // 用于检测“地面”的层
    public float coyoteTime = 0.5f;             // 土狼时间
    public float jumpCutMultiplier = 0.5f;      // 松开跳跃时，上升速度削减系数
    public float wallJumpForce = 8f;            // 蹬墙跳水平力
    public float wallSlideSpeed = 2f;           // 贴墙下滑速度
    public float wallJumpLockTime = 0.2f;       // 蹬墙锁定时间
    public float groundAcceleration = 100f;     // 地面加速度
    public float groundDeceleration = 120f;     // 地面减速度
    public float airAcceleration = 15f;         // 空中加速度
    public float airDeceleration = 8f;          // 空中减速度
    public float airTurnAcceleration = 12f;     // 空中变向加速度
    public int dashCount = 1;                   // 冲刺次数
    public float dashSpeed = 20f;               // 冲刺速度
    public float dashTime = 0.2f;               // 冲刺持续时间
    public float dashCooldown = 0.5f;           // 冲刺冷却时间
    public float dashHoldThreshold = 0.15f;     // 冲刺执行阈值
    public Vector2 startPos = Vector2.zero;     // 出生点

    private enum PlayerState
    {
        Ground,
        Air,
        WallSlide,
        WallJump,
        Dash
    }
    
    [SerializeField] private float detectDistance = 0.1f;
    private InputSystem_Actions actions;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Health health;
    private float normalGravityScale;           // 正常重力系数
    private int currentJumps;                   // 剩余多段跳次数
    private bool cutAllowed;                    // 是否允许跳跃减速
    private float extraGravityPerSecond;        // 下落加速度
    private float coyoteTimer;                  // 土狼时间计时器
    private float wallJumpTimer;                // 蹬墙锁定计时器
    private int currentDashCount;               // 剩余冲刺次数
    private float dashTimer;                    // 冲刺计时器
    private float dashCooldownTimer;            // 冲刺冷却计时器
    private float dashHoldTimer;                // 冲刺按住计时器
    private float facingDirection = 1f;         // 逻辑朝向
    private PlayerState state;                  // 当前状态
    private bool reloadRequested;

    void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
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
        if (health != null)
        {
            health.OnDeath += Revive;
            health.OnDamaged += InterruptMovement;
        }
    }
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        normalGravityScale = rb.gravityScale;
        currentJumps = extraJumps;
        currentDashCount = dashCount;
        extraGravityPerSecond = Physics2D.gravity.y * (fallGravityMultiplier - 1);
        facingDirection = 1f;
        state = PlayerState.Ground;
    }
    
    void Update()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f || health.IsStunned || health.IsDead)
            return;
        
        switch (state)
        {
            case PlayerState.Ground:
            case PlayerState.WallSlide:
                coyoteTimer = Mathf.Max(coyoteTime, 0f);
                break;
            case PlayerState.Air:
            case PlayerState.WallJump:
            case PlayerState.Dash:
                coyoteTimer -= Time.deltaTime;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        if (actions.Player.Jump.WasPressedThisFrame())
        {
            float wallDir = WallDirection();
            switch (state)
            {
                case PlayerState.Ground:
                    FullJump();
                    break;
                case PlayerState.Air:
                case PlayerState.WallJump:
                case PlayerState.Dash:
                    if (coyoteTimer > 0)
                        FullJump();
                    else if (wallDir != 0)
                        WallJump(wallDir);
                    else if (currentJumps > 0)
                    {
                        currentJumps--;
                        cutAllowed = false;
                        Jump();
                    }
                    break;
                case PlayerState.WallSlide:
                    WallJump(wallDir);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        if (actions.Player.Jump.WasReleasedThisFrame() && rb.velocity.y > 0 && cutAllowed)
        {
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * jumpCutMultiplier);
        }

        if (actions.Player.Sprint.WasPressedThisFrame())
        {
            dashHoldTimer = dashHoldThreshold;
        }
        
        if (dashHoldTimer > 0 )
        {
            dashHoldTimer -= Time.deltaTime;
            if (actions.Player.Sprint.WasReleasedThisFrame())
            {
                switch (state)
                {
                    case PlayerState.Ground:
                    case PlayerState.WallSlide:
                        if (dashCooldownTimer == 0)
                            dashCooldownTimer = dashCooldown;
                        Dash();
                        break;
                    case PlayerState.Air:
                        Dash();
                        break;
                    case PlayerState.WallJump:
                    case PlayerState.Dash:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
        
        if (actions.Player.Reset.WasPressedThisFrame())
        {
            Revive();
        }
        
    }
    void FixedUpdate()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f || health.IsStunned || health.IsDead)
            return;
        float moveInput = actions.Player.Move.ReadValue<Vector2>().x;   //移动

        switch (state)
        {
            case PlayerState.Ground:
                GroundUpdate(moveInput);
                break;
            case PlayerState.Air:
                AirUpdate(moveInput);
                break;
            case PlayerState.WallSlide:
                WallSlideUpdate(moveInput);
                break;
            case PlayerState.WallJump:
                if (wallJumpTimer > 0)
                {
                    wallJumpTimer -= Time.fixedDeltaTime;
                    return;
                }
                IdleUpdate(moveInput);
                break;
            case PlayerState.Dash:
                if (dashTimer > 0)
                {
                    dashTimer -= Time.fixedDeltaTime;
                    return;
                }
                rb.gravityScale = normalGravityScale;
                IdleUpdate(moveInput);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        if (dashCooldownTimer > 0)
        {
            dashCooldownTimer -= Time.fixedDeltaTime;
        }
        else if (currentDashCount < dashCount && state != PlayerState.Air)
        {
            currentDashCount++;
            if (currentDashCount != dashCount)
                dashCooldownTimer = dashCooldown;
        }
                        
        if (moveInput != 0)
        {
            Facing(moveInput);
        }
    }

    void OnDisable()
    {
        if(health != null)
        {
            health.OnDeath -= Revive;
            health.OnDamaged -= InterruptMovement;
        }
        actions?.Disable();
    }
    
    void OnDestroy()
    {
        actions?.Dispose();
    }

    private void InterruptMovement(DamageInfo damage)
    {
        // 受击中断冲刺，硬直期间也恢复重力，保留 Health 设置的击退速度。
        if (rb == null)
            return;
        rb.gravityScale = normalGravityScale;
        dashTimer = 0f;
        wallJumpTimer = 0f;
        dashHoldTimer = 0f;
        coyoteTimer = 0f;
        cutAllowed = false;
        state = PlayerState.Air;
    }
    private bool CheckHit(Vector2 direction)
    {
        Bounds bounds = boxCollider.bounds;
        RaycastHit2D hit = Physics2D.BoxCast(
            bounds.center,      // 起点（中心）
            bounds.size,              // 盒体大小
            0f,                    // 角度
            direction,                   // 方向
            detectDistance,                // 检测距离
            groundLayer               // 只检测指定层
        );
        return hit.collider != null;
    }
    
    private bool IsGrounded() => CheckHit(Vector2.down);   // 地面检测
    
    private float WallDirection()               // 墙壁方向
    {
        if (CheckHit(Vector2.right))
        {
            return 1f;  // 墙在右
        }
        if (CheckHit(Vector2.left))
        {
            return -1f; // 墙在左
        }
        return 0f;      // 无墙
    }
    
    private float Direction(float move)
    {
        if (move > 0)
        {
            return 1f;
        }
        if (move < 0)
        {
            return -1f;
        }
        return facingDirection;
    }
    
    void Jump()                     // 跳跃
    {
        float force = coyoteTimer > 0 || IsGrounded() ? jumpForce : airJumpForce;
        rb.velocity = new Vector2(rb.velocity.x, force);
        dashTimer = 0;
        wallJumpTimer = 0;
    }
    
    void FullJump()
    {
        currentJumps = extraJumps;
        cutAllowed = true; 
        Jump();
        coyoteTimer = 0;
    }
    
    void WallJump(float direction)  // 蹬墙跳
    {
        currentJumps = extraJumps;
        cutAllowed = true;
        wallJumpTimer = wallJumpLockTime;
        state = PlayerState.WallJump;
        rb.gravityScale = normalGravityScale;
        rb.velocity = new Vector2(-direction * wallJumpForce, jumpForce);
        Facing(-direction);
    }

    void Dash() // 冲刺
    {
        if (currentDashCount == 0) return;
        
        dashTimer = dashTime;
        currentDashCount--;
        state = PlayerState.Dash;
        rb.gravityScale = 0f;
        float dir = Direction(actions.Player.Move.ReadValue<Vector2>().x);
        rb.velocity = new Vector2(dir * dashSpeed, 0f);
        Facing(dir);
    }
    
    void Facing(float direction)    // 角色朝向
    {
        // direction 1 向右 -1 向左
        facingDirection = Direction(direction);
        float targetX = Mathf.Abs(transform.localScale.x) * facingDirection;
        transform.localScale = new Vector3(targetX, transform.localScale.y, transform.localScale.z);
    }
    
    void ResetDash()
    {
        currentDashCount = dashCount;
        dashCooldownTimer = 0;
    }
   
    void ResetPos()
    {
        transform.position = startPos;
        rb.velocity = Vector2.zero; 
        currentJumps = extraJumps;
    }

    void Revive()
    {
        if (reloadRequested)
            return;
        reloadRequested = true;
        ResetPos();
        ResetDash();
        // 新场景会重新初始化血量；卸载完成前保持死亡状态，防止重复死亡/重载。
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    void GroundUpdate(float move)
    {
        if (!IsGrounded())
        {
            state = PlayerState.Air;
            return;
        }

        bool isRunning = actions.Player.Sprint.IsPressed();
        float maxSpeed = isRunning ? runSpeed : walkSpeed;
        float accel = move != 0 ? groundAcceleration : groundDeceleration;
        float targetX = move * maxSpeed;
        float xVel = Mathf.MoveTowards(rb.velocity.x, targetX, accel * Time.fixedDeltaTime);
        rb.velocity = new Vector2(xVel, rb.velocity.y);
    }
    
    void AirUpdate(float move)
    {
        if (IsGrounded())
        {
            state = PlayerState.Ground;
            ResetDash();
            return;
        }
        if (WallDirection() * move > 0f)
        {
            state = PlayerState.WallSlide;
            ResetDash();
            return;
        }

        if (WallDirection() != 0f)
        {
            ResetDash();
            rb.velocity = new Vector2(move * wallPushSpeed, rb.velocity.y);
        }
        else
        {
            float accel = move != 0
                ? (move * rb.velocity.x > 0 ? airAcceleration : airTurnAcceleration)
                : airDeceleration;
            float targetX = move * airSpeed;
            float xVel = Mathf.MoveTowards(rb.velocity.x, targetX, accel * Time.fixedDeltaTime);
            rb.velocity = new Vector2(xVel, rb.velocity.y);
            if (rb.velocity.y >= 0) return;
            float extraGravity = extraGravityPerSecond * Time.fixedDeltaTime;
            rb.velocity += new Vector2(0f, extraGravity);
        }
    }
    
    void WallSlideUpdate(float move)
    {
        if (IsGrounded())
        {
            state = PlayerState.Ground;
            return;
        }
        if (WallDirection() * move <= 0f)
        {
            state = PlayerState.Air;
            return;
        }

        float yVel = Mathf.Max(rb.velocity.y, -wallSlideSpeed);
        rb.velocity = new Vector2(0f, yVel);
    }
    
    void IdleUpdate(float move)
    {
        if (IsGrounded())
        {
            if (state != PlayerState.Dash)
            {
                ResetDash();
            }
            state = PlayerState.Ground;
        }
        else if (WallDirection() * move > 0f)
        {
            state = PlayerState.WallSlide;
        }
        else
        {
            state = PlayerState.Air;
        }
    }

    void OnDrawGizmos()
    {
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();
        
        if (boxCollider == null)
            return;
        
        Bounds bounds = boxCollider.bounds;
        Gizmos.DrawWireCube(bounds.center, bounds.size);
        Gizmos.color = IsGrounded() ? Color.green : Color.red;
        Gizmos.DrawWireCube(bounds.center + Vector3.down * detectDistance, bounds.size);
    }

    private void OnDrawGizmosSelected()
    {
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();
        
        if (boxCollider == null)
            return;
        
        Bounds bounds = boxCollider.bounds;
        Gizmos.color = CheckHit(Vector2.left) ? Color.blue : Color.red;
        Gizmos.DrawWireCube(bounds.center + Vector3.left * detectDistance, bounds.size);
        Gizmos.color = CheckHit(Vector2.right) ? Color.blue : Color.red;
        Gizmos.DrawWireCube(bounds.center + Vector3.right * detectDistance, bounds.size);
    }
}
