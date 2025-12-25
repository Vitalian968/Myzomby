// Assets/0_Game/Scripts/Entities/Bullets/BulletController.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum BulletType
{
    Pistol,
    Shotgun,
    Rifle,
    Minigun,
    Rocket,
    Laser,
    Sniper,
    Grenade,
    Plasma,
    Railgun,
    Crossbow,
    Boomerang,
    Flamethrower,
    Tesla,
    Zombie // Пули зомби
}

public class BulletController : MonoBehaviour
{
    [Header("Основные настройки")]
    public BulletType bulletType = BulletType.Pistol;
    public int damage = 10;
    public float speed = 15f;
    public float lifetime = 3f;
    public bool isCritical = false;
    public bool canPierce = false;
    public int maxPierceCount = 1;
    
    [Header("Визуальные эффекты")]
    public float trailWidth = 0.1f;
    public Color trailColor = Color.yellow;
    public GameObject hitEffect;
    public GameObject explosionEffect;
    
    [Header("Компоненты")]
    public Rigidbody2D rb;
    public TrailRenderer trailRenderer;
    public SpriteRenderer spriteRenderer;
    public Collider2D bulletCollider;
    
    [Header("Ссылки")]
    public GameObject owner; // Кто выпустил пулю
    private PlayerController playerOwner;
    private ZombieController zombieOwner;
    
    [Header("Для особых типов")]
    public float explosionRadius = 0f;
    public bool hasGravity = false;
    public float gravityScale = 0.15f;
    public bool returnsToOwner = false;
    public float maxDistance = 400f;
    public bool isReturning = false;
    public float pulseSpeed = 0f;
    
    // Приватные переменные
    private float distanceTraveled = 0f;
    private Vector3 startPosition;
    private int currentPierceCount = 0;
    private List<GameObject> piercedTargets = new List<GameObject>();
    private float pulseTimer = 0f;
    private float rotationSpeed = 0f;
    
    private void Awake()
    {
        InitializeComponents();
        startPosition = transform.position;
    }
    
    private void Start()
    {
        SetupBullet();
        
        // Автоуничтожение через время
        if (lifetime > 0)
            Destroy(gameObject, lifetime);
    }
    
    private void Update()
    {
        UpdateMovement();
        UpdateSpecialEffects();
        
        // Проверка дистанции (для бумерангов и т.д.)
        if (maxDistance > 0)
        {
            distanceTraveled = Vector3.Distance(startPosition, transform.position);
            if (distanceTraveled >= maxDistance && !isReturning && returnsToOwner)
            {
                StartReturn();
            }
        }
        
        // Для пуль с вращением
        if (rotationSpeed != 0)
        {
            transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
        }
    }
    
    private void InitializeComponents()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        
        if (trailRenderer == null)
            trailRenderer = GetComponent<TrailRenderer>();
        
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        
        if (bulletCollider == null)
            bulletCollider = GetComponent<Collider2D>();
        
        // Определяем владельца
        if (owner != null)
        {
            playerOwner = owner.GetComponent<PlayerController>();
            zombieOwner = owner.GetComponent<ZombieController>();
        }
    }
    
    private void SetupBullet()
    {
        // Настройка в зависимости от типа
        switch (bulletType)
        {
            case BulletType.Pistol:
                spriteRenderer.color = Color.yellow;
                break;
                
            case BulletType.Shotgun:
                spriteRenderer.color = new Color(1f, 0.65f, 0f); // Оранжевый
                break;
                
            case BulletType.Rifle:
                spriteRenderer.color = Color.red;
                speed = 20f;
                break;
                
            case BulletType.Minigun:
                spriteRenderer.color = Color.magenta;
                break;
                
            case BulletType.Rocket:
                spriteRenderer.color = new Color(1f, 0.5f, 0f);
                explosionRadius = 3f;
                hasGravity = true;
                break;
                
            case BulletType.Sniper:
                spriteRenderer.color = new Color(0.8f, 0.8f, 1f);
                speed = 30f;
                canPierce = true;
                maxPierceCount = 3;
                break;
                
            case BulletType.Grenade:
                spriteRenderer.color = new Color(0.6f, 0.3f, 0f);
                explosionRadius = 5f;
                hasGravity = true;
                speed = 12f;
                break;
                
            case BulletType.Plasma:
                spriteRenderer.color = new Color(0f, 1f, 0.4f);
                pulseSpeed = 3f;
                break;
                
            case BulletType.Railgun:
                spriteRenderer.color = new Color(0.4f, 0.4f, 1f);
                canPierce = true;
                maxPierceCount = 5;
                speed = 40f;
                break;
                
            case BulletType.Crossbow:
                spriteRenderer.color = new Color(0.6f, 0.3f, 0f);
                rotationSpeed = 0f; // Стрела не вращается
                break;
                
            case BulletType.Boomerang:
                spriteRenderer.color = new Color(1f, 0.65f, 0f);
                returnsToOwner = true;
                maxDistance = 200f;
                rotationSpeed = 720f; // Быстрое вращение
                break;
                
            case BulletType.Zombie:
                spriteRenderer.color = new Color(0f, 0.5f, 0f);
                break;
        }
        
        // Критический удар
        if (isCritical)
        {
            spriteRenderer.color = Color.magenta;
            damage *= 2;
            
            // Эффект свечения
            if (trailRenderer != null)
            {
                trailRenderer.startColor = Color.magenta;
                trailRenderer.endColor = new Color(1f, 0f, 1f, 0f);
            }
        }
        
        // Настройка Trail Renderer
        if (trailRenderer != null)
        {
            trailRenderer.startColor = spriteRenderer.color;
            trailRenderer.endColor = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, 0f);
            trailRenderer.startWidth = trailWidth;
            trailRenderer.endWidth = 0f;
            
            // Для лазера и рельсотрона
            if (bulletType == BulletType.Laser || bulletType == BulletType.Railgun)
            {
                trailRenderer.time = 0.5f;
            }
        }
        
        // Гравитация
        if (hasGravity && rb != null)
        {
            rb.gravityScale = gravityScale;
        }
    }
    
    private void UpdateMovement()
    {
        if (rb != null)
        {
            if (isReturning && owner != null)
            {
                // Возвращение к владельцу
                Vector2 direction = (owner.transform.position - transform.position).normalized;
                rb.velocity = direction * speed * 1.5f;
                
                // Уничтожить, если близко к владельцу
                if (Vector2.Distance(transform.position, owner.transform.position) < 1f)
                {
                    Destroy(gameObject);
                }
            }
            else
            {
                // Обычное движение
                rb.velocity = transform.up * speed;
            }
        }
    }
    
    private void UpdateSpecialEffects()
    {
        // Пульсация плазмы
        if (pulseSpeed > 0)
        {
            pulseTimer += Time.deltaTime * pulseSpeed;
            float pulse = Mathf.Sin(pulseTimer) * 0.2f + 1f;
            transform.localScale = Vector3.one * pulse;
        }
        
        // Изменение размера гранаты
        if (bulletType == BulletType.Grenade)
        {
            float progress = distanceTraveled / (maxDistance > 0 ? maxDistance : 100f);
            float size = 0.6f + Mathf.Sin(progress * Mathf.PI) * 0.3f;
            transform.localScale = new Vector3(size, size, 1f);
        }
    }
    
    private void StartReturn()
    {
        isReturning = true;
        canPierce = true; // При возвращении может пробивать
        maxPierceCount = 999; // Много раз
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Не взаимодействуем с владельцем
        if (owner != null && other.gameObject == owner)
            return;
        
        // Взаимодействие с зомби
        if (other.CompareTag("Zombie"))
        {
            HandleZombieHit(other);
        }
        // Взаимодействие с игроком (пули зомби)
        else if (other.CompareTag("Player") && bulletType == BulletType.Zombie)
        {
            HandlePlayerHit(other);
        }
        // Взаимодействие с окружением
        else if (other.CompareTag("Wall") || other.CompareTag("Barrel"))
        {
            HandleEnvironmentHit(other);
        }
    }
    
    private void HandleZombieHit(Collider2D zombieCollider)
    {
        ZombieController zombie = zombieCollider.GetComponent<ZombieController>();
        if (zombie != null && !piercedTargets.Contains(zombieCollider.gameObject))
        {
            // Нанести урон
            zombie.TakeDamage(damage);
            
            // Эффект попадания
            SpawnHitEffect(zombieCollider.transform.position);
            
            // Добавить комбо игроку
            if (playerOwner != null)
            {
                playerOwner.AddCombo();
            }
            
            // Пробивание
            if (canPierce)
            {
                currentPierceCount++;
                piercedTargets.Add(zombieCollider.gameObject);
                
                if (currentPierceCount >= maxPierceCount)
                {
                    DestroyBullet();
                }
            }
            else
            {
                DestroyBullet();
            }
        }
    }
    
    private void HandlePlayerHit(Collider2D playerCollider)
    {
        PlayerController player = playerCollider.GetComponent<PlayerController>();
        if (player != null)
        {
            player.TakeDamage(damage);
            SpawnHitEffect(playerCollider.transform.position);
            DestroyBullet();
        }
    }
    
    private void HandleEnvironmentHit(Collider2D environmentCollider)
    {
        // Эффект попадания в стену/бочку
        SpawnHitEffect(environmentCollider.ClosestPoint(transform.position));
        
        // Проверка на взрывчатые бочки
        if (environmentCollider.CompareTag("Barrel"))
        {
            BarrelController barrel = environmentCollider.GetComponent<BarrelController>();
            if (barrel != null)
            {
                barrel.TakeDamage(damage);
            }
        }
        
        // Ракеты и гранаты взрываются
        if (bulletType == BulletType.Rocket || bulletType == BulletType.Grenade)
        {
            Explode();
        }
        else
        {
            DestroyBullet();
        }
    }
    
    private void SpawnHitEffect(Vector3 position)
    {
        if (hitEffect != null)
        {
            GameObject effect = Instantiate(hitEffect, position, Quaternion.identity);
            Destroy(effect, 1f);
        }
        
        // Частицы
        ParticleSystem particles = GetComponentInChildren<ParticleSystem>();
        if (particles != null)
        {
            particles.transform.parent = null;
            particles.Stop();
            Destroy(particles.gameObject, 2f);
        }
    }
    
    public void Explode()
    {
        // Эффект взрыва
        if (explosionEffect != null)
        {
            GameObject explosion = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            Destroy(explosion, 2f);
        }
        
        // Найти все цели в радиусе взрыва
        if (explosionRadius > 0)
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
            
            foreach (Collider2D collider in colliders)
            {
                if (collider.CompareTag("Zombie"))
                {
                    ZombieController zombie = collider.GetComponent<ZombieController>();
                    if (zombie != null)
                    {
                        // Урон уменьшается с расстоянием
                        float distance = Vector2.Distance(transform.position, collider.transform.position);
                        float damageMultiplier = 1f - (distance / explosionRadius);
                        int explosionDamage = Mathf.RoundToInt(damage * damageMultiplier * 0.7f);
                        
                        zombie.TakeDamage(explosionDamage);
                    }
                }
                else if (collider.CompareTag("Barrel"))
                {
                    BarrelController barrel = collider.GetComponent<BarrelController>();
                    if (barrel != null)
                    {
                        barrel.TakeDamage(damage / 2);
                    }
                }
            }
        }
        
        DestroyBullet();
    }
    
    private void DestroyBullet()
    {
        // Отсоединить trail renderer
        if (trailRenderer != null)
        {
            trailRenderer.transform.parent = null;
            trailRenderer.autodestruct = true;
        }
        
        Destroy(gameObject);
    }
    
    public void SetOwner(GameObject newOwner)
    {
        owner = newOwner;
        playerOwner = newOwner.GetComponent<PlayerController>();
        zombieOwner = newOwner.GetComponent<ZombieController>();
    }
    
    private void OnDrawGizmosSelected()
    {
        if (explosionRadius > 0)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}