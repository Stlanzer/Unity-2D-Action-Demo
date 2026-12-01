using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 通过反射验证默认 Assembly-CSharp，避免为现有游戏脚本引入新的程序集边界。
/// </summary>
public class CombatFeedbackTests
{
    private readonly List<object> damageEvents = new List<object>();
    private readonly List<string> eventOrder = new List<string>();
    private GameObject target;

    private static Type RuntimeType(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.That(type, Is.Not.Null, "找不到运行时类型 " + name);
        return type;
    }

    private Component CreateHealth()
    {
        target = new GameObject("Damage test target");
        Component health = target.AddComponent(RuntimeType("Health"));
        health.GetType().GetField("destroyOnDeath").SetValue(health, false);
        health.GetType().GetMethod("ResetHealth").Invoke(health, null);
        EventInfo damaged = health.GetType().GetEvent("OnDamaged");
        Type damageType = damaged.EventHandlerType.GetGenericArguments()[0];
        MethodInfo handler = GetType().GetMethod(nameof(RecordDamage), BindingFlags.Instance | BindingFlags.NonPublic)
            .MakeGenericMethod(damageType);
        damaged.AddEventHandler(health, Delegate.CreateDelegate(damaged.EventHandlerType, this, handler));
        health.GetType().GetEvent("OnDeath").AddEventHandler(health, (Action)(() => eventOrder.Add("death")));
        return health;
    }

    private void RecordDamage<T>(T damage)
    {
        damageEvents.Add(damage);
        eventOrder.Add("damage");
    }

    private static bool Damage(Component health, float amount)
    {
        return (bool)health.GetType().GetMethod("TryTakeDamage").Invoke(health, new object[] { amount, Vector2.right });
    }

    [TearDown]
    public void CleanupHealth()
    {
        if (target != null)
            UnityEngine.Object.DestroyImmediate(target);
        damageEvents.Clear();
        eventOrder.Clear();
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    [Test]
    public void OnlyAcceptedDamageEmitsFeedback_HealingAndInvincibilityDoNot()
    {
        Component health = CreateHealth();
        foreach (float invalid in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            Assert.That(Damage(health, invalid), Is.False);
        Assert.That(damageEvents, Is.Empty);

        // 无 Rigidbody2D 的可受伤对象也应正常扣血。
        Assert.That(Damage(health, 1f), Is.True);
        Assert.That(Damage(health, 1f), Is.False, "无敌帧应拒绝重复伤害");
        Assert.That(damageEvents.Count, Is.EqualTo(1));
        Assert.That((float)health.GetType().GetProperty("HealthPercentage").GetValue(health), Is.EqualTo(2f / 3f).Within(0.001f));
        Assert.That(damageEvents[0].GetType().GetField("Amount").GetValue(damageEvents[0]), Is.EqualTo(1f));
        Assert.That(damageEvents[0].GetType().GetField("IsFatal").GetValue(damageEvents[0]), Is.False);

        health.GetType().GetMethod("ResetHealth").Invoke(health, null);
        Assert.That(damageEvents.Count, Is.EqualTo(1), "回血不应触发受伤反馈");
        Assert.That((float)health.GetType().GetProperty("HealthPercentage").GetValue(health), Is.EqualTo(1f));
    }

    [Test]
    public void LethalHitEmitsFeedbackBeforeDeath_AndDeadTargetsRejectFurtherHits()
    {
        Component health = CreateHealth();
        health.GetType().GetField("invincibleTime").SetValue(health, 0f);
        Assert.That(Damage(health, 10f), Is.True);
        Assert.That(eventOrder, Is.EqualTo(new[] { "damage", "death" }));
        Assert.That(damageEvents[0].GetType().GetField("Amount").GetValue(damageEvents[0]), Is.EqualTo(3f));
        Assert.That(damageEvents[0].GetType().GetField("IsFatal").GetValue(damageEvents[0]), Is.True);
        Assert.That(Damage(health, 1f), Is.False);
        Assert.That(eventOrder.Count, Is.EqualTo(2));

        health.GetType().GetMethod("ResetHealth").Invoke(health, null);
        Assert.That(Damage(health, 1f), Is.True, "复活后应能再次受伤");
    }

    [UnityTest]
    public IEnumerator HitStopMergesRequests_RestoresSpeed_AndReleasesOnSceneUnload()
    {
        yield return new EnterPlayMode();
        Type hitStop = RuntimeType("HitStop");
        MethodInfo request = hitStop.GetMethod("Request");
        PropertyInfo active = hitStop.GetProperty("IsActive");
        float originalScale = Time.timeScale;
        Scene originalScene = SceneManager.GetActiveScene();
        Scene temporaryScene = SceneManager.CreateScene("HitStop regression scene");
        SceneManager.SetActiveScene(temporaryScene);

        try
        {
            Time.timeScale = 0.5f;
            request.Invoke(null, new object[] { 0.15f });
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(active.GetValue(null), Is.True);
            request.Invoke(null, new object[] { 0.01f });
            yield return new WaitForSecondsRealtime(0.04f);
            Assert.That(active.GetValue(null), Is.True, "短请求不得缩短已有顿帧");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(active.GetValue(null), Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));

            request.Invoke(null, new object[] { 0.04f });
            request.Invoke(null, new object[] { 0.2f });
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.That(active.GetValue(null), Is.True, "长请求应延长到更晚结束时间");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));

            Time.timeScale = 0f;
            request.Invoke(null, new object[] { 0.01f });
            yield return new WaitForSecondsRealtime(0.04f);
            Assert.That(active.GetValue(null), Is.False, "外部暂停时不应接管时间");
            Assert.That(Time.timeScale, Is.Zero);

            Time.timeScale = 0.75f;
            request.Invoke(null, new object[] { 10f });
            SceneManager.SetActiveScene(originalScene);
            yield return SceneManager.UnloadSceneAsync(temporaryScene);
            Assert.That(Time.timeScale, Is.EqualTo(0.75f), "切换场景必须释放顿帧");
            Assert.That(active.GetValue(null), Is.False);
        }
        finally
        {
            foreach (UnityEngine.Object controller in UnityEngine.Object.FindObjectsByType(hitStop, FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(((Component)controller).gameObject);
            Time.timeScale = originalScale;
            SceneManager.SetActiveScene(originalScene);
        }
        yield return new ExitPlayMode();
    }
}
