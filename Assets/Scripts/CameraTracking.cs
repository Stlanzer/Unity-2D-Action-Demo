using UnityEngine;

public class CameraTracking : MonoBehaviour
{
    public Transform target;                    // 跟随目标
    public float smoothSpeed = 5f;              // 平滑速度
    public float offsetZ = 10f;                 // 相机z轴偏移量
    public float offsetXMultiplier = 0.2f;      // 相机x轴偏移比
    public float offsetAcceleration = 100f;     // 偏移加速度

    private Rigidbody2D targetRb;
    private Transform cachedTarget;
    private Camera cam;
    private float targetX;
    private Vector3 followPosition;
    private bool followInitialized;
    private float shakeStrength;
    private float shakeDuration;
    private float shakeRemaining;
    private float shakeSeed;
    [SerializeField] private Vector2 boundsMin = new Vector2(-20f, -5f);
    [SerializeField] private Vector2 boundsMax = new Vector2(55f, 10f);
    
    void OnEnable()
    {
        cam = GetComponent<Camera>();
        cachedTarget = target;
        targetRb = target != null ? target.GetComponent<Rigidbody2D>() : null;
        followPosition = transform.position;
        followInitialized = true;
        targetX = 0f;
        shakeSeed = Mathf.Repeat(transform.position.x * 0.73f + transform.position.y * 1.37f, 100f);
        CheckBounds();
    }
    
    void LateUpdate()
    {
        if (cam == null)
            return;

        if (cachedTarget != target)
        {
            cachedTarget = target;
            targetRb = target != null ? target.GetComponent<Rigidbody2D>() : null;
            targetX = 0f;
        }

        if (target != null)
        {
            float velocityX = targetRb != null ? targetRb.velocity.x : 0f;
            targetX = Mathf.MoveTowards(targetX, velocityX * offsetXMultiplier,
                Mathf.Max(0f, offsetAcceleration) * Time.deltaTime);
            Vector3 targetPos = new Vector3(target.position.x + targetX, target.position.y,
                target.position.z - offsetZ);
            targetPos = ClampToBounds(targetPos);
            // 只平滑未震动的位置，防止上一帧的震动反馈到跟随坐标中。
            followPosition = Vector3.Lerp(followPosition, targetPos,
                Mathf.Max(0f, smoothSpeed) * Time.deltaTime);
        }

        followPosition = ClampToBounds(followPosition);
        Vector3 shakeOffset = Vector3.zero;
        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.unscaledDeltaTime);
            float envelope = shakeRemaining / shakeDuration;
            float noiseTime = Time.unscaledTime * 45f;
            shakeOffset.x = (Mathf.PerlinNoise(shakeSeed, noiseTime) * 2f - 1f)
                * shakeStrength * envelope;
            shakeOffset.y = (Mathf.PerlinNoise(shakeSeed + 17f, noiseTime) * 2f - 1f)
                * shakeStrength * envelope;
            if (shakeRemaining <= 0f)
                shakeStrength = 0f;
        }

        transform.position = ClampToBounds(followPosition + shakeOffset);
    }

    /// <summary>以世界单位指定震动强度，以真实时间秒数指定持续时间。</summary>
    public void Shake(float strength, float duration)
    {
        if (!isActiveAndEnabled || strength <= 0f || duration <= 0f
            || float.IsNaN(strength) || float.IsInfinity(strength)
            || float.IsNaN(duration) || float.IsInfinity(duration))
            return;

        shakeStrength = Mathf.Max(shakeStrength, strength);
        shakeRemaining = Mathf.Max(shakeRemaining, duration);
        shakeDuration = shakeRemaining;
    }

    private Vector3 ClampToBounds(Vector3 position)
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        float halfHeight = cam.orthographicSize;
        float minX = boundsMin.x + halfWidth;
        float maxX = boundsMax.x - halfWidth;
        float minY = boundsMin.y + halfHeight;
        float maxY = boundsMax.y - halfHeight;
        // 视野比关卡更宽/高时固定在中心，避免边界区间反转。
        position.x = minX <= maxX ? Mathf.Clamp(position.x, minX, maxX)
            : (boundsMin.x + boundsMax.x) * 0.5f;
        position.y = minY <= maxY ? Mathf.Clamp(position.y, minY, maxY)
            : (boundsMin.y + boundsMax.y) * 0.5f;
        return position;
    }

    private void OnDisable()
    {
        shakeStrength = 0f;
        shakeRemaining = 0f;
        if (followInitialized)
            transform.position = followPosition;
    }

    private void OnValidate()
    {
        CheckBounds();
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 safeMin = new Vector2(Mathf.Min(boundsMin.x, boundsMax.x), Mathf.Min(boundsMin.y, boundsMax.y)) ;
        Vector2 safeMax = new Vector2(Mathf.Max(boundsMin.x, boundsMax.x), Mathf.Max(boundsMin.y, boundsMax.y));
        Vector3 center = (safeMax + safeMin)/ 2f;
        center.z = 0f;
        Vector3 size;
        size.x = Mathf.Abs(safeMax.x - safeMin.x);
        size.y = Mathf.Abs(safeMax.y - safeMin.y);
        size.z = 0f;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(center, size);
    }
    
    void CheckBounds()
    {
        (boundsMin.x, boundsMax.x) = (Mathf.Min(boundsMin.x, boundsMax.x), Mathf.Max(boundsMin.x, boundsMax.x));
        (boundsMin.y, boundsMax.y) = (Mathf.Min(boundsMin.y, boundsMax.y), Mathf.Max(boundsMin.y, boundsMax.y));
    }
}
