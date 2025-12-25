// Assets/0_Game/Scripts/Entities/Zombies/ZombieController.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum ZombieType
{
    Normal,
    Fast,
    Tank,
    Boss,
    Exploder,
    Ranged
}

[System.Serializable]
public class ZombieStats
{
    public ZombieType type;
    public string name;
    public int baseHealth;
    public int baseDamage;
    public float baseSpeed;
    public int expValue;
    public Color color;
    public float attackRange = 1.5f;
    public float attackCooldown = 1f;
    public bool canExplode = false;
    public float explosionRadius = 3f;
    public bool isRanged = false;
    public GameObject projectilePrefab;
}

public class ZombieController : MonoBehaviour
{
    [Header("Основные настройки")]
    public ZombieType zombieType = ZombieType.Normal;
    public int level = 1;
    public int currentHealth;
    public float moveSpeed = 2f;
    public int damage = 5;
    public int expValue = 10;
    
    [Header("Компоненты")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Collider2D zombieCollider;
    public HealthBar healthBar;
    
    [Header("Визуальные эффекты")]
    public ParticleSystem damageParticles;
    public ParticleSystem deathParticles;
    public ParticleSystem explosionParticles;
    
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip attackSound;
    public AudioClip deathSound;
    public AudioClip hurtSound;
    
    [Header("Ссылки")]
    public Transform target; // Обычно игрок
    private PlayerController player;
    
    [Header("Состояние")]
    public bool isAlive = true;
    public bool isAttacking = false;
    public bool canMove = true;
    private float attackTimer = 0f;
    private float stunTimer = 0f;
    
    // Для зомби-стрелка
    private float rangedAttackTimer = 0f;
    public float rangedAttackCooldown = 2f;
    
    // Для взрывающегося зомби
    public bool isExploding = false;
    public float explosionCountdown = 2f;
    private float explosionTimer = 0f;
    
    // Статистика
    private ZombieStats stats;
    
    private void Awake()
    {
        InitializeComponents();
        InitializeStats();
    }
    
    private void Start()
    {
        FindPlayer();
        SetupZombie();
    }
    
    private void Update()
    {
        if (!isAlive || GameManager.Instance?.gameOver == true)
            return;
        
        if (stunTimer > 0)
        {
            stunTimer -= Time.deltaTime;
            return;
        }
        
        UpdateAttackTimers();
        
        if (target != null && canMove)
        {
            MoveTowardsTarget();
            
            if (zombieType == ZombieType.Ranged)
            {
                HandleRangedAttack();
            }
            else
            {
                HandleMeleeAttack();
            }
        }
        
        if (zombieType == ZombieType.Exploder && !isExploding)
        {
            CheckExplosionRange();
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
        
        if (zombieCollider == null)
            zombieCollider = GetComponent<Collider2D>();
        
        if (healthBar == null)
            healthBar = GetComponentInChildren<HealthBar>();
    }
    
    private void InitializeStats()
    {
        // Базовые характеристики по типу
        switch (zombieType)
        {
            case ZombieType.Normal:
                stats = new ZombieStats
                {
                    type = ZombieType.Normal,
                    name = "Обычный зомби",
                    baseHealth = 25,
                    baseDamage = 5,
                    baseSpeed = 2f,
                    expValue = 10,
                    color = Color.green
                };
                break;
                
            case ZombieType.Fast:
                stats = new ZombieStats
                {
                    type = ZombieType.Fast,
                    name = "Быстрый зомби",
                    baseHealth = 15,
                    baseDamage = 3,
                    baseSpeed = 3.6f,
                    expValue = 15,
                    color = Color.cyan
                };
                break;
                
            case ZombieType.Tank:
                stats = new ZombieStats
                {
                    type = ZombieType.Tank,
                    name = "Танк-зомби",
                    baseHealth = 60,
                    baseDamage = 8,
                    baseSpeed = 1.2f,
                    expValue = 20,
                    color = new Color(0.55f, 0.27f, 0.07f) // Коричневый
                };
                break;
                
            case ZombieType.Boss:
                stats = new ZombieStats
                {
                    type = ZombieType.Boss,
                    name = "Босс-зомби",
                    baseHealth = 200,
                    baseDamage = 15,
                    baseSpeed = 1.6f,
                    expValue = 100,
                    color = new Color(0.5f, 0f, 0.5f), // Фиолетовый
                    attackRange = 2.5f
                };
                break;
                
            case ZombieType.Exploder:
                stats = new ZombieStats
                {
                    type = ZombieType.Exploder,
                    name = "Взрывающийся зомби",
                    baseHealth = 20,
                    baseDamage = 25,
                    baseSpeed = 1.8f,
                    expValue = 25,
                    color = new Color(0.55f, 0f, 0f), // Темно-красный
                    canExplode = true,
                    explosionRadius = 3f
                };
                break;
                
            case ZombieType.Ranged:
                stats = new ZombieStats
                {
                    type = ZombieType.Ranged,
                    name = "Зомби-стрелок",
                    baseHealth = 30,
                    baseDamage = 8,
                    baseSpeed = 1.4f,
                    expValue = 30,
                    color = new Color(0f, 0.4f, 0f), // Темно-зеленый
                    isRanged = true,
                    attackCooldown = 2f
                };
                break;
        }
        
        // Масштабирование с уровнем
        float levelMultiplier = 1f + (level - 1) * 0.2f;
        
        currentHealth = Mathf.RoundToInt(stats.baseHealth * levelMultiplier);
        damage = Mathf.RoundToInt(stats.baseDamage * levelMultiplier);
        moveSpeed = stats.baseSpeed;
        expValue = Mathf.RoundToInt(stats.expValue * levelMultiplier);
    }
    
    private void SetupZombie()
    {
        // Визуальная настройка
        if (spriteRenderer != null)
            spriteRenderer.color = stats.color;
        
        // Настройка health bar
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(currentHealth);
            healthBar.SetHealth(currentHealth);
            
            // Показывать только у боссов и танков
            healthBar.gameObject.SetActive(zombieType == ZombieType.Boss || zombieType == ZombieType.Tank);
        }
        
        // Настройка размера
        float sizeMultiplier = 1f;
        if (zombieType == ZombieType.Boss) sizeMultiplier = 1.4f;
        if (zombieType == ZombieType.Tank) sizeMultiplier = 1.2f;
        if (zombieType == ZombieType.Fast) sizeMultiplier = 0.9f;
        
        transform.localScale = Vector3.one * sizeMultiplier;
        
        Debug.Log($"Создан зомби: {stats.name} Уровень: {level} Здоровье: {currentHealth}");
    }
    
    private void FindPlayer()
    {
        player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            target = player.transform;
        }
        else
        {
            Debug.LogWarning("Игрок не найден!");
        }
    }
    
    private void MoveTowardsTarget()
    {
        if (target == null || !canMove || isAttacking)
            return;
        
        Vector2 direction = (target.position - transform.position).normalized;
        
        // Движение
        rb.velocity = direction * moveSpeed;
        
        // Вращение в сторону цели
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            Quaternion.AngleAxis(angle, Vector3.forward),
            Time.deltaTime * 5f
        );
        
        // Анимация движения
        if (animator != null)
        {
            animator.SetBool("IsMoving", rb.velocity.magnitude > 0.1f);
        }
    }
    
    private void UpdateAttackTimers()
    {
        if (attackTimer > 0)
            attackTimer -= Time.deltaTime;
        
        if (rangedAttackTimer > 0)
            rangedAttackTimer -= Time.deltaTime;
        
        if (explosionTimer > 0)
            explosionTimer -= Time.deltaTime;
    }
    
    private void HandleMeleeAttack()
    {
        if (target == null || attackTimer > 0 || isAttacking)
            return;
        
        float distanceToTarget = Vector2.Distance(transform.position, target.position);
        
        if (distanceToTarget <= stats.attackRange)
        {
            StartCoroutine(PerformAttack());
        }
    }
    
    private void HandleRangedAttack()
    {
        if (target == null || rangedAttackTimer > 0 || stats.projectilePrefab == null)
            return;
        
        float distanceToTarget = Vector2.Distance(transform.position, target.position);
        
        if (distanceToTarget <= 8f && distanceToTarget >= 3f) // Дистанция для стрельбы
        {
            PerformRangedAttack();
        }
    }
    
    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        canMove = false;
        
        // Анимация атаки
        if (animator != null)
            animator.SetTrigger("Attack");
        
        // Звук атаки
        if (audioSource != null && attackSound != null)
            audioSource.PlayOneShot(attackSound);
        
        yield return new WaitForSeconds(0.3f); // Задержка перед уроном
        
        // Нанесение урона
        if (target != null)
        {
            float distance = Vector2.Distance(transform.position, target.position);
            if (distance <= stats.attackRange * 1.2f)
            {
                PlayerController player = target.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(damage);
                }
            }
        }
        
        yield return new WaitForSeconds(0.2f); // Завершение анимации
        
        isAttacking = false;
        canMove = true;
        attackTimer = stats.attackCooldown;
    }
    
    private void PerformRangedAttack()
    {
        if (stats.projectilePrefab == null)
            return;
        
        // Создание снаряда
        GameObject projectile = Instantiate(
            stats.projectilePrefab,
            transform.position,
            Quaternion.identity
        );
        
        // Направление к игроку
        Vector2 direction = (target.position - transform.position).normalized;
        projectile.transform.up = direction;
        
        // Настройка снаряда
        BulletController bullet = projectile.GetComponent<BulletController>();
        if (bullet != null)
        {
            bullet.damage = damage;
            bullet.speed = 8f;
        }
        
        // Анимация
        if (animator != null)
            animator.SetTrigger("Attack");
        
        // Звук
        if (audioSource != null && attackSound != null)
            audioSource.PlayOneShot(attackSound);
        
        // КД
        rangedAttackTimer = rangedAttackCooldown;
    }
    
    public void TakeDamage(int damageAmount)
    {
        if (!isAlive)
            return;
        
        currentHealth -= damageAmount;
        
        // Визуальные эффекты
        StartCoroutine(DamageFlash());
        
        if (damageParticles != null)
            damageParticles.Play();
        
        if (audioSource != null && hurtSound != null)
            audioSource.PlayOneShot(hurtSound);
        
        // Обновить health bar
        if (healthBar != null && healthBar.gameObject.activeSelf)
            healthBar.SetHealth(currentHealth);
        
        // Проверка смерти
        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            // Кратковременный стан
            stunTimer = 0.2f;
            rb.velocity = Vector2.zero;
        }
    }
    
    private IEnumerator DamageFlash()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.1f);
            spriteRenderer.color = stats.color;
        }
    }
    
    private void Die()
    {
        if (!isAlive)
            return;
        
        isAlive = false;
        canMove = false;
        
        // Отключить коллайдер
        if (zombieCollider != null)
            zombieCollider.enabled = false;
        
        // Анимация смерти
        if (animator != null)
            animator.SetTrigger("Die");
        
        // Звук смерти
        if (audioSource != null && deathSound != null)
            audioSource.PlayOneShot(deathSound);
        
        // Эффекты
        if (deathParticles != null)
            deathParticles.Play();
        
        // Награда игроку
        if (player != null)
        {
            player.AddExperience(expValue);
            player.AddCombo();
        }
        
        // Сообщить GameManager
        GameManager.Instance?.ZombieKilled(this);
        
        // Уничтожить через время
        Destroy(gameObject, 2f);
        
        Debug.Log($"Зомби убит: {stats.name} +{expValue} опыта");
    }
    
    private void CheckExplosionRange()
    {
        if (target == null || isExploding)
            return;
        
        float distance = Vector2.Distance(transform.position, target.position);
        
        if (distance <= 2f) // Дистанция для начала взрыва
        {
            StartExplosion();
        }
    }
    
    private void StartExplosion()
    {
        if (isExploding)
            return;
        
        isExploding = true;
        canMove = false;
        
        // Визуальный эффект подготовки к взрыву
        if (animator != null)
            animator.SetTrigger("Explode");
        
        // Начать обратный отсчет
        StartCoroutine(ExplosionCountdown());
    }
    
    private IEnumerator ExplosionCountdown()
    {
        float timer = explosionCountdown;
        
        while (timer > 0)
        {
            // Мигание
            spriteRenderer.color = timer % 0.3f < 0.15f ? Color.red : stats.color;
            timer -= Time.deltaTime;
            yield return null;
        }
        
        // Взорваться
        Explode();
    }
    
    private void Explode()
    {
        // Эффект взрыва
        if (explosionParticles != null)
        {
            explosionParticles.transform.parent = null;
            explosionParticles.Play();
            Destroy(explosionParticles.gameObject, 2f);
        }
        
        // Найти все цели в радиусе взрыва
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position, 
            stats.explosionRadius
        );
        
        foreach (Collider2D collider in colliders)
        {
            if (collider.CompareTag("Player"))
            {
                PlayerController player = collider.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(damage);
                }
            }
            else if (collider.CompareTag("Zombie") && collider.gameObject != gameObject)
            {
                ZombieController otherZombie = collider.GetComponent<ZombieController>();
                if (otherZombie != null)
                {
                    otherZombie.TakeDamage(damage / 2);
                }
            }
        }
        
        // Умереть
        Die();
    }
    
    public void Stun(float duration)
    {
        stunTimer = duration;
        rb.velocity = Vector2.zero;
        
        if (animator != null)
            animator.SetTrigger("Stun");
    }
    
    public void SlowDown(float slowMultiplier, float duration)
    {
        StartCoroutine(SlowDownRoutine(slowMultiplier, duration));
    }
    
    private IEnumerator SlowDownRoutine(float slowMultiplier, float duration)
    {
        float originalSpeed = moveSpeed;
        moveSpeed *= slowMultiplier;
        
        // Визуальный эффект заморозки
        if (spriteRenderer != null)
            spriteRenderer.color = Color.blue;
        
        yield return new WaitForSeconds(duration);
        
        moveSpeed = originalSpeed;
        
        if (spriteRenderer != null)
            spriteRenderer.color = stats.color;
    }
    
    private void OnDrawGizmosSelected()
    {
        // Радиус атаки
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stats.attackRange);
        
        // Радиус взрыва (для взрывающихся зомби)
        if (zombieType == ZombieType.Exploder)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, stats.explosionRadius);
        }
    }
}