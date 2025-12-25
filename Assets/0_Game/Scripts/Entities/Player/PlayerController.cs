// Assets/0_Game/Scripts/Entities/Player/PlayerController.cs
using UnityEngine;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    [Header("Компоненты")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public HealthBar healthBar;
    
    [Header("Системы")]
    public WeaponManager weaponManager;
    public PlayerStats playerStats;
    
    [Header("Визуальные эффекты")]
    public ParticleSystem damageParticles;
    public ParticleSystem healParticles;
    public ParticleSystem levelUpParticles;
    
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip hurtSound;
    public AudioClip levelUpSound;
    public AudioClip coinSound;
    
    [Header("Настройки")]
    public float rotationSpeed = 10f;
    public float invincibilityTime = 0.5f;
    
    // Приватные переменные
    private Camera mainCamera;
    private float invincibilityTimer = 0f;
    private bool isInvincible = false;
    
    // События
    public delegate void PlayerEventHandler();
    public event PlayerEventHandler OnPlayerDamaged;
    public event PlayerEventHandler OnPlayerHealed;
    public event PlayerEventHandler OnPlayerLevelUp;
    public event PlayerEventHandler OnCoinCollected;
    
    private void Awake()
    {
        InitializeComponents();
    }
    
    private void Start()
    {
        mainCamera = Camera.main;
        
        if (playerStats == null)
            playerStats = new PlayerStats();
        
        UpdateHealthBar();
    }
    
    private void Update()
    {
        HandleMovement();
        HandleRotation();
        HandleInvincibility();
        
        // Обновление таймеров
        playerStats.UpdateComboTimer(Time.deltaTime);
        playerStats.Regenerate(Time.deltaTime);
        
        // Обновление UI
        UpdateUI();
        
        // Проверка смерти
        if (playerStats.currentHealth <= 0)
        {
            Die();
        }
    }
    
    private void InitializeComponents()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        
        if (animator == null)
            animator = GetComponent<Animator>();
        
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        
        if (weaponManager == null)
            weaponManager = GetComponent<WeaponManager>();
        
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
    
    private void HandleMovement()
    {
        float moveHorizontal = Input.GetAxisRaw("Horizontal");
        float moveVertical = Input.GetAxisRaw("Vertical");
        
        Vector2 movement = new Vector2(moveHorizontal, moveVertical).normalized;
        rb.velocity = movement * playerStats.GetMoveSpeed();
        
        // Анимация
        if (animator != null)
        {
            bool isMoving = movement.magnitude > 0.1f;
            animator.SetBool("IsMoving", isMoving);
            
            if (isMoving)
            {
                animator.SetFloat("MoveX", movement.x);
                animator.SetFloat("MoveY", movement.y);
            }
        }
    }
    
    private void HandleRotation()
    {
        if (mainCamera == null) return;
        
        Vector3 mousePos = Input.mousePosition;
        mousePos = mainCamera.ScreenToWorldPoint(mousePos);
        
        Vector2 direction = new Vector2(
            mousePos.x - transform.position.x,
            mousePos.y - transform.position.y
        );
        
        transform.up = Vector3.Lerp(transform.up, direction, rotationSpeed * Time.deltaTime);
    }
    
    private void HandleInvincibility()
    {
        if (isInvincible)
        {
            invincibilityTimer -= Time.deltaTime;
            
            // Мигание при неуязвимости
            if (invincibilityTimer % 0.1f < 0.05f)
            {
                spriteRenderer.color = new Color(1f, 1f, 1f, 0.5f);
            }
            else
            {
                spriteRenderer.color = Color.white;
            }
            
            if (invincibilityTimer <= 0)
            {
                isInvincible = false;
                spriteRenderer.color = Color.white;
            }
        }
    }
    
    public void TakeDamage(int damage)
    {
        if (isInvincible || GameManager.Instance?.gameOver == true)
            return;
        
        playerStats.TakeDamage(damage);
        
        // Визуальные эффекты
        StartCoroutine(DamageFlash());
        
        if (damageParticles != null)
            damageParticles.Play();
        
        if (audioSource != null && hurtSound != null)
            audioSource.PlayOneShot(hurtSound);
        
        // Неуязвимость на короткое время
        isInvincible = true;
        invincibilityTimer = invincibilityTime;
        
        // Обновить UI
        UpdateHealthBar();
        
        // Событие
        OnPlayerDamaged?.Invoke();
    }
    
    private IEnumerator DamageFlash()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        if (!isInvincible)
            spriteRenderer.color = Color.white;
    }
    
    public void Heal(int amount)
    {
        playerStats.Heal(amount);
        
        if (healParticles != null)
            healParticles.Play();
        
        UpdateHealthBar();
        OnPlayerHealed?.Invoke();
    }
    
    public void AddExperience(int amount)
    {
        int oldLevel = playerStats.level;
        playerStats.AddExperience(amount);
        
        if (playerStats.level > oldLevel)
        {
            LevelUpEffects();
            OnPlayerLevelUp?.Invoke();
        }
    }
    
    private void LevelUpEffects()
    {
        if (levelUpParticles != null)
            levelUpParticles.Play();
        
        if (audioSource != null && levelUpSound != null)
            audioSource.PlayOneShot(levelUpSound);
    }
    
    public void AddCombo()
    {
        playerStats.AddCombo();
        
        // Визуальные эффекты при большом комбо
        if (playerStats.comboCounter % 10 == 0)
        {
            // TODO: эффект
        }
    }
    
    public void AddCoin(int amount = 1)
    {
        playerStats.AddCoin(amount);
        
        if (audioSource != null && coinSound != null)
            audioSource.PlayOneShot(coinSound);
        
        OnCoinCollected?.Invoke();
    }
    
    private void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(playerStats.maxHealth);
            healthBar.SetHealth(playerStats.currentHealth);
        }
    }
    
    private void UpdateUI()
    {
        // Обновить UI через UIManager
        UIManager.Instance?.UpdatePlayerStats(playerStats);
    }
    
    private void Die()
    {
        Debug.Log("Игрок погиб!");
        
        // Game Over
        GameManager.Instance?.GameOver();
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Coin"))
        {
            CoinController coin = other.GetComponent<CoinController>();
            if (coin != null)
            {
                AddCoin(coin.value);
                Destroy(other.gameObject);
            }
        }
        else if (other.CompareTag("HealthPack"))
        {
            Heal(30);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("AmmoPack"))
        {
            if (weaponManager != null)
            {
                weaponManager.AddAmmo(30);
            }
            Destroy(other.gameObject);
        }
    }
    
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Zombie"))
        {
            ZombieController zombie = collision.gameObject.GetComponent<ZombieController>();
            if (zombie != null)
            {
                TakeDamage(zombie.damage);
            }
        }
    }
    
    // Методы для получения характеристик
    public int GetSkillBonus(string skillName)
    {
        // TODO: интегрировать с SkillSystem
        return 0;
    }
    
    public bool TrySpendCoins(int amount)
    {
        return playerStats.TrySpendCoins(amount);
    }
}