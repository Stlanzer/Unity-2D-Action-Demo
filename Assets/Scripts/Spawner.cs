using UnityEngine;
using System.Collections.Generic;

public class Spawner : MonoBehaviour
{
    public GameObject enemyPrefab;          // 敌人预制体
    public GameObject hpBarPrefab;          // 血条预制体
    public Transform canvasTransform;       // 血条父物体
    public Transform player;                // 追踪目标
    public List<Transform> spawnPoints;     // 敌人生成点
    public float spawnInterval = 1f;        // 敌人生成间隔
    
    private List<DynamicHpUI> hpBars;           // 血条列表
    private List<Transform> availablePoints;    // 可用生成点
    private float spawnTimer;                   // 生成计时器
    
    void Start()
    {
        hpBars = new List<DynamicHpUI>();
        availablePoints = new List<Transform>(spawnPoints);
    }

    void Update()
    {
        if (HitStop.IsActive || Time.timeScale <= 0f)
            return;

        if (spawnTimer >= spawnInterval)
        {
            SpawnEnemy();
            spawnTimer = 0;
        }
        if (availablePoints.Count > 0)
            spawnTimer += Time.deltaTime;
    }

    void SpawnEnemy()
    {
        if (availablePoints.Count <= 0) return;
        int randomIndex = Random.Range(0, availablePoints.Count);
        Transform chosenPoint = availablePoints[randomIndex];
        availablePoints.RemoveAt(randomIndex);
        Spawn(chosenPoint);
    }
    
    void Spawn(Transform point)
    {
        GameObject enemy = Instantiate(enemyPrefab, point.position, Quaternion.identity);
        EnemyAI enemyAI = enemy.GetComponent<EnemyAI>();
        enemyAI.target = player;
        Health hp = enemy.GetComponent<Health>();
        hp.OnDeath += () => availablePoints.Add(point);
        GetBar(hp);
    }

    void GetBar(Health target)
    {
        DynamicHpUI hpBar = null;
        foreach (var bar in hpBars)
        {
            if (bar.gameObject.activeSelf) continue;
            hpBar = bar;
            hpBar.gameObject.SetActive(true);
            Debug.Log("复用");
            break;
        }

        if (hpBar == null)
        {
            hpBar = Instantiate(hpBarPrefab, canvasTransform, false).GetComponent<DynamicHpUI>();
            hpBars.Add(hpBar);
            Debug.Log("新建");
        }
        hpBar.Bind(target);
    }
}
