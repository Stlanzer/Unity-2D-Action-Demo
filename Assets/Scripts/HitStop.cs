using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>场景内共用的顿帧控制器；重复命中只延长到最晚结束时间。</summary>
public sealed class HitStop : MonoBehaviour
{
    private static HitStop instance;
    private double endTime;
    private float previousTimeScale;
    private bool ownsTimeScale;

    public static bool IsActive => instance != null && instance.ownsTimeScale
        && Time.timeScale == 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        // 关闭 Domain Reload 时，也不能沿用上一次 Play 的时间状态。
        if (instance != null)
            instance.RestoreTimeScale();
        instance = null;
    }

    /// <summary>请求指定秒数的顿帧。外部已暂停时忽略请求。</summary>
    public static void Request(float seconds)
    {
        if (!Application.isPlaying || seconds <= 0f || float.IsNaN(seconds)
            || float.IsInfinity(seconds))
            return;

        if (Time.timeScale == 0f && !IsActive)
            return;

        if (instance == null)
        {
            HitStop existing = FindFirstObjectByType<HitStop>();
            if (existing != null && existing.isActiveAndEnabled)
                instance = existing;
            else
                instance = new GameObject("Hit Stop").AddComponent<HitStop>();
        }

        if (!instance.ownsTimeScale || Time.timeScale != 0f)
        {
            instance.previousTimeScale = Time.timeScale;
            instance.endTime = Time.unscaledTimeAsDouble;
            instance.ownsTimeScale = true;
            Time.timeScale = 0f;
        }

        instance.endTime = System.Math.Max(instance.endTime, Time.unscaledTimeAsDouble + seconds);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    private void OnEnable()
    {
        if (instance != null && instance != this)
            return;
        instance = this;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void Update()
    {
        if (!ownsTimeScale)
            return;

        // 其他系统主动改变时间倍率时，不再覆盖它的新值。
        if (Time.timeScale != 0f || Time.unscaledTimeAsDouble >= endTime)
            RestoreTimeScale();
    }

    private void OnSceneUnloaded(Scene scene)
    {
        RestoreTimeScale();
    }

    private void OnDisable()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        RestoreTimeScale();
        if (instance == this)
            instance = null;
    }

    private void OnDestroy()
    {
        RestoreTimeScale();
        if (instance == this)
            instance = null;
    }

    private void OnApplicationQuit()
    {
        RestoreTimeScale();
    }

    private void RestoreTimeScale()
    {
        if (ownsTimeScale && Time.timeScale == 0f)
            Time.timeScale = previousTimeScale;
        ownsTimeScale = false;
        endTime = 0d;
    }
}
