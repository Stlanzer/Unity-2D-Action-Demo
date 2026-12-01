using UnityEngine;

/// <summary>Only accepted damage produces feedback; visuals never change collision or movement.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public class HitFeedback : MonoBehaviour
{
    [Header("Impact")]
    [SerializeField, Min(0f)] private float hitStopDuration = 0.045f;
    [SerializeField, Min(0f)] private float shakeStrength = 0.1f;
    [SerializeField, Min(0f)] private float shakeDuration = 0.14f;
    [SerializeField, Range(1f, 3f)] private float lethalMultiplier = 1.4f;

    [Header("Flash")]
    [Tooltip("Leave empty to use all SpriteRenderers on this actor.")]
    [SerializeField] private SpriteRenderer[] sprites;
    [SerializeField] private Material flashMaterial;
    [SerializeField, Min(0f)] private float flashDuration = 0.09f;

    [Header("Sparks")]
    [SerializeField] private Material particleMaterial;
    [SerializeField] private Color sparkColor = new Color(1f, 0.72f, 0.3f, 1f);
    [SerializeField, Range(0, 32)] private int particleCount = 12;

    [Header("Audio")]
    [Tooltip("Optional. A short synthesized impact is used when no clip is assigned.")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.28f;

    private Health health;
    private Material[] originalMaterials;
    private CameraTracking cameraTracking;
    private float flashRemaining;
    private bool flashing;
    private static HitFeedbackPool pool;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pool = null;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        if (sprites == null || sprites.Length == 0)
            sprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalMaterials = new Material[sprites.Length];
    }

    private void OnEnable()
    {
        health.OnDamaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnDamaged -= OnDamaged;
        RestoreMaterials();
    }

    private void Update()
    {
        if (!flashing)
            return;

        // The flash remains visible while the gameplay clock is stopped.
        flashRemaining -= Time.unscaledDeltaTime;
        if (flashRemaining <= 0f)
            RestoreMaterials();
    }

    private void OnDamaged(DamageInfo damage)
    {
        float strength = damage.IsFatal ? lethalMultiplier : 1f;
        BeginFlash();

        if (cameraTracking == null && Camera.main != null)
            cameraTracking = Camera.main.GetComponent<CameraTracking>();
        if (cameraTracking != null)
            cameraTracking.Shake(shakeStrength * strength, shakeDuration * strength);

        if ((particleMaterial != null && particleCount > 0) || volume > 0f)
        {
            if (pool == null)
            {
                GameObject effects = new GameObject("Hit Feedback Effects");
                pool = effects.AddComponent<HitFeedbackPool>();
            }

            SpriteRenderer sortingSource = null;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null)
                {
                    sortingSource = sprites[i];
                    break;
                }
            }
            pool.Play(damage.Position, damage.Direction, particleMaterial, sparkColor,
                Mathf.RoundToInt(particleCount * strength), hitSound, volume,
                damage.IsFatal, sortingSource);
        }

        HitStop.Request(hitStopDuration * strength);
    }

    private void BeginFlash()
    {
        if (flashMaterial == null || flashDuration <= 0f)
            return;

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null)
                continue;
            // Save the current material once, including any changes made since the last hit.
            if (!flashing)
                originalMaterials[i] = sprites[i].sharedMaterial;
            sprites[i].sharedMaterial = flashMaterial;
        }
        flashRemaining = flashDuration;
        flashing = true;
    }

    private void RestoreMaterials()
    {
        if (!flashing)
            return;
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null && sprites[i].sharedMaterial == flashMaterial)
                sprites[i].sharedMaterial = originalMaterials[i];
        }
        flashRemaining = 0f;
        flashing = false;
    }
}

// Runtime-only scene object. It is independent of the actor so lethal hits can finish playing.
// Fixed pool sizes bound both particle count and overlapping sound volume.
internal sealed class HitFeedbackPool : MonoBehaviour
{
    private const int EmitterCount = 4;
    private const int VoiceCount = 6;
    private const int MaximumParticlesPerHit = 40;
    private readonly ParticleSystem[] emitters = new ParticleSystem[EmitterCount];
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly System.Random random = new System.Random(749);
    private AudioClip synthesizedImpact;
    private int nextEmitter;
    private int nextVoice;

    internal void Play(Vector3 position, Vector2 direction, Material material, Color color,
        int count, AudioClip clip, float volume, bool lethal, SpriteRenderer sortingSource)
    {
        if (material != null && count > 0)
            PlaySparks(position, direction, material, color, count, sortingSource);
        if (volume > 0f)
            PlaySound(clip, volume, lethal);
    }

    private void PlaySparks(Vector3 position, Vector2 direction, Material material,
        Color color, int count, SpriteRenderer sortingSource)
    {
        int index = nextEmitter;
        nextEmitter = (nextEmitter + 1) % EmitterCount;
        ParticleSystem particles = emitters[index];
        if (particles == null)
            particles = emitters[index] = CreateEmitter();

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = sortingSource != null ? sortingSource.sortingLayerID : 0;
        renderer.sortingOrder = sortingSource != null ? sortingSource.sortingOrder + 2 : 2;
        particles.Play();

        float baseAngle = direction.sqrMagnitude > 0.001f
            ? Mathf.Atan2(direction.y, direction.x) : 0f;
        int safeCount = Mathf.Clamp(count, 0, MaximumParticlesPerHit);
        for (int i = 0; i < safeCount; i++)
        {
            float angle = baseAngle + Range(-1.2f, 1.2f);
            float speed = Range(1.8f, 4.5f);
            ParticleSystem.EmitParams emission = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed,
                startLifetime = Range(0.12f, 0.28f),
                startSize = Range(0.035f, 0.09f),
                startColor = color
            };
            particles.Emit(emission, 1);
        }
    }

    private ParticleSystem CreateEmitter()
    {
        GameObject emitter = new GameObject("Impact Sparks");
        emitter.transform.SetParent(transform, false);
        ParticleSystem particles = emitter.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.4f;
        main.startSpeed = 0f;
        main.gravityModifier = 0.35f;
        main.maxParticles = MaximumParticlesPerHit;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = false;
        ParticleSystem.ColorOverLifetimeModule fading = particles.colorOverLifetime;
        fading.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fading.color = gradient;
        return particles;
    }

    private void PlaySound(AudioClip clip, float volume, bool lethal)
    {
        int index = nextVoice;
        nextVoice = (nextVoice + 1) % VoiceCount;
        AudioSource source = voices[index];
        if (source == null)
        {
            source = voices[index] = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        if (clip == null)
        {
            if (synthesizedImpact == null)
                synthesizedImpact = CreateImpactSound();
            clip = synthesizedImpact;
        }

        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Range(0.94f, 1.06f) * (lethal ? 0.82f : 1f);
        source.Play();
    }

    private static AudioClip CreateImpactSound()
    {
        const int sampleRate = 22050;
        const float duration = 0.12f;
        float[] samples = new float[Mathf.CeilToInt(sampleRate * duration)];
        System.Random noise = new System.Random(173);
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float progress = time / duration;
            float envelope = Mathf.Sin(Mathf.Min(1f, time / 0.002f) * Mathf.PI * 0.5f)
                * Mathf.Pow(1f - progress, 3f);
            phase += 2f * Mathf.PI * Mathf.Lerp(180f, 55f, progress) / sampleRate;
            float crack = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-time * 60f);
            samples[i] = (Mathf.Sin(phase) * 0.65f + crack * 0.35f) * envelope;
        }
        AudioClip result = AudioClip.Create("Synthesized Impact", samples.Length, 1, sampleRate, false);
        result.SetData(samples, 0);
        return result;
    }

    private float Range(float minimum, float maximum)
    {
        return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
    }

    private void OnDestroy()
    {
        if (synthesizedImpact != null)
            Destroy(synthesizedImpact);
    }
}
