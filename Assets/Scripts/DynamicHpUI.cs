using UnityEngine;
using UnityEngine.UI;

public class DynamicHpUI : MonoBehaviour
{
    public float yOffsetUI = 0.5f;
    
    private Camera mainCamera;
    private Health hp;
    private Slider hpSlider;
    
    void Awake()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) 
        {
            Debug.LogError("未设置摄像机", this);
            enabled = false;
            return;
        }
        hpSlider = GetComponent<Slider>();
    }

    void Update()
    {
       if(hp == null) return; 
        Vector3 uiCenter = hp.transform.position + Vector3.up * yOffsetUI; 
        transform.position = mainCamera.WorldToScreenPoint(uiCenter);
    }
    
    void OnDisable()
    {
        if(hp == null) return;
        hp.OnDeath -= UIHiding;
        hp.OnHealthChanged -= HealthChanging;
    }

    void HealthChanging()
    {
        hpSlider.value = hp.HealthPercentage;
    }

    void UIHiding()
    {
        gameObject.SetActive(false);
    }

    public void Bind(Health target)
    {
        if (hp != null)
        {
            hp.OnDeath -= UIHiding;
            hp.OnHealthChanged -= HealthChanging;
        }
        hp = target;
        hp.OnDeath += UIHiding;
        hp.OnHealthChanged += HealthChanging;
        HealthChanging();
    }
}
