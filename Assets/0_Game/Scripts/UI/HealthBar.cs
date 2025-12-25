// Assets/0_Game/Scripts/UI/HealthBar.cs
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Компоненты")]
    public Slider healthSlider;
    public Image healthFill;
    public Text healthText;
    public GameObject damageFlash;
    
    [Header("Настройки")]
    public bool showText = true;
    public bool useColorGradient = true;
    public bool showDamageFlash = true;
    
    [Header("Цвета")]
    public Color fullHealthColor = Color.green;
    public Color lowHealthColor = Color.red;
    public Color damageFlashColor = new Color(1f, 0.5f, 0.5f, 0.7f);
    
    [Header("Эффекты")]
    public float damageFlashDuration = 0.2f;
    public float smoothDecreaseSpeed = 2f;
    
    // Приватные переменные
    private float currentHealth = 100f;
    private float maxHealth = 100f;
    private float displayHealth = 100f;
    private float damageFlashTimer = 0f;
    private Image damageFlashImage;
    
    private void Awake()
    {
        InitializeComponents();
    }
    
    private void Update()
    {
        UpdateHealthDisplay();
        UpdateDamageFlash();
    }
    
    private void InitializeComponents()
    {
        if (healthSlider == null)
            healthSlider = GetComponent<Slider>();
        
        if (healthFill == null && healthSlider != null)
            healthFill = healthSlider.fillRect.GetComponent<Image>();
        
        if (damageFlash != null)
            damageFlashImage = damageFlash.GetComponent<Image>();
        
        // Начальная настройка
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
        
        UpdateVisuals();
    }
    
    public void SetMaxHealth(float max)
    {
        maxHealth = max;
        currentHealth = maxHealth;
        displayHealth = maxHealth;
        
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
        
        UpdateVisuals();
    }
    
    public void SetHealth(float health)
    {
        float previousHealth = currentHealth;
        currentHealth = Mathf.Clamp(health, 0f, maxHealth);
        
        // Эффект повреждения
        if (currentHealth < previousHealth && showDamageFlash)
        {
            ShowDamageFlash();
        }
        
        UpdateVisuals();
    }
    
    private void UpdateHealthDisplay()
    {
        // Плавное изменение отображаемого здоровья
        if (Mathf.Abs(displayHealth - currentHealth) > 0.1f)
        {
            displayHealth = Mathf.Lerp(displayHealth, currentHealth, Time.deltaTime * smoothDecreaseSpeed);
        }
        else
        {
            displayHealth = currentHealth;
        }
        
        if (healthSlider != null)
        {
            healthSlider.value = displayHealth;
        }
        
        if (healthText != null && showText)
        {
            healthText.text = $"{(int)currentHealth}/{(int)maxHealth}";
        }
        
        // Обновление цвета
        if (useColorGradient && healthFill != null)
        {
            float healthPercentage = currentHealth / maxHealth;
            healthFill.color = Color.Lerp(lowHealthColor, fullHealthColor, healthPercentage);
        }
    }
    
    private void UpdateVisuals()
    {
        float healthPercentage = currentHealth / maxHealth;
        
        // Цвет заполнения
        if (useColorGradient && healthFill != null)
        {
            healthFill.color = Color.Lerp(lowHealthColor, fullHealthColor, healthPercentage);
        }
        
        // Текст
        if (healthText != null && showText)
        {
            healthText.text = $"{(int)currentHealth}/{(int)maxHealth}";
            healthText.color = Color.Lerp(lowHealthColor, fullHealthColor, healthPercentage);
        }
        
        // Предупреждение при низком здоровье
        if (healthPercentage < 0.3f)
        {
            PulseEffect();
        }
    }
    
    private void ShowDamageFlash()
    {
        if (damageFlash != null && damageFlashImage != null)
        {
            damageFlash.SetActive(true);
            damageFlashTimer = damageFlashDuration;
            damageFlashImage.color = damageFlashColor;
        }
    }
    
    private void UpdateDamageFlash()
    {
        if (damageFlashTimer > 0f)
        {
            damageFlashTimer -= Time.deltaTime;
            
            if (damageFlashImage != null)
            {
                float alpha = damageFlashTimer / damageFlashDuration;
                damageFlashImage.color = new Color(
                    damageFlashColor.r,
                    damageFlashColor.g,
                    damageFlashColor.b,
                    alpha * damageFlashColor.a
                );
            }
            
            if (damageFlashTimer <= 0f)
            {
                damageFlash.SetActive(false);
            }
        }
    }
    
    private void PulseEffect()
    {
        // Пульсация при низком здоровье
        if (healthFill != null)
        {
            float pulse = Mathf.PingPong(Time.time * 3f, 0.3f) + 0.7f;
            healthFill.color = Color.Lerp(
                lowHealthColor,
                fullHealthColor,
                (currentHealth / maxHealth) * pulse
            );
        }
    }
    
    public void Show()
    {
        gameObject.SetActive(true);
    }
    
    public void Hide()
    {
        gameObject.SetActive(false);
    }
    
    public bool IsVisible()
    {
        return gameObject.activeSelf;
    }
    
    // Методы для событий
    public void OnPlayerDamaged(float damage)
    {
        SetHealth(currentHealth - damage);
    }
    
    public void OnPlayerHealed(float amount)
    {
        SetHealth(currentHealth + amount);
    }
    
    #region Статические методы для быстрого доступа
    
    public static HealthBar Create(Transform parent, Vector3 offset)
    {
        GameObject healthBarObj = new GameObject("HealthBar");
        healthBarObj.transform.SetParent(parent);
        healthBarObj.transform.localPosition = offset;
        
        // Добавить компоненты
        Canvas canvas = healthBarObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        
        RectTransform rectTransform = healthBarObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(100f, 20f);
        
        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(healthBarObj.transform);
        sliderObj.transform.localPosition = Vector3.zero;
        
        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = new GameObject("Fill").AddComponent<RectTransform>();
        slider.fillRect.SetParent(sliderObj.transform);
        slider.fillRect.anchorMin = Vector2.zero;
        slider.fillRect.anchorMax = Vector2.one;
        slider.fillRect.sizeDelta = Vector2.zero;
        
        Image fillImage = slider.fillRect.gameObject.AddComponent<Image>();
        fillImage.color = Color.green;
        
        HealthBar healthBar = healthBarObj.AddComponent<HealthBar>();
        healthBar.healthSlider = slider;
        healthBar.healthFill = fillImage;
        
        return healthBar;
    }
    
    #endregion
}