using UnityEngine;

public class CameraTracking : MonoBehaviour
{
    public Transform target;                    // 跟随目标
    public float smoothSpeed = 5f;              // 平滑速度
    public float offsetZ = 10f;                 // 相机z轴偏移量
    public float offsetXMultiplier = 0.2f;      // 相机x轴偏移比
    public float offsetAcceleration = 100f;     // 偏移加速度

    private Rigidbody2D targetRb;
    private Camera cam;
    private float targetX;
    [SerializeField] private Vector2 boundsMin = new Vector2(-20f, -5f);
    [SerializeField] private Vector2 boundsMax = new Vector2(55f, 10f);
    
    void Start()
    {
        targetRb = target.GetComponent<Rigidbody2D>();
        cam = GetComponent<Camera>();
        CheckBounds();
    }
    
    void LateUpdate()
    {
        targetX = Mathf.MoveTowards(targetX, targetRb.velocity.x * offsetXMultiplier, offsetAcceleration * Time.deltaTime);
        Vector3 targetPos = new Vector3(target.position.x + targetX, target.position.y, target.position.z - offsetZ);
        float halfWidth = cam.orthographicSize * cam.aspect;
        float halfHeight = cam.orthographicSize;
        Vector2 clampMin, clampMax;
        clampMin.x = boundsMin.x + halfWidth;
        clampMin.y = boundsMin.y + halfHeight;
        clampMax.x = boundsMax.x - halfWidth;
        clampMax.y = boundsMax.y - halfHeight;
        targetPos.x = Mathf.Clamp(targetPos.x, Mathf.Min(clampMin.x, clampMax.x), Mathf.Max( clampMin.x, clampMax.x));
        targetPos.y = Mathf.Clamp(targetPos.y, Mathf.Min(clampMin.y, clampMax.y), Mathf.Max( clampMin.y, clampMax.y));
        transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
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
