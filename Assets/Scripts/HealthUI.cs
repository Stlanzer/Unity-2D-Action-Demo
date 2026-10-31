using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    public Health playerHealth;
    private Slider hpSlider;

    private void Awake()
    {
        if (playerHealth == null) 
        {
            Debug.LogError("缺少Health，此脚本禁用", this);
            enabled = false;
            return;
        }
        hpSlider = GetComponent<Slider>();
    }

    void OnEnable()
    {
        playerHealth.OnHealthChanged += HealthChanging;
    }

    void Start()
    {
        HealthChanging();
    }

    void OnDisable()
    {
        playerHealth.OnHealthChanged -= HealthChanging;
    }

    void HealthChanging()
    {
        hpSlider.value = playerHealth.HealthPercentage;
    }
}
