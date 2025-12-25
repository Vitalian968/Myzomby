// Assets/0_Game/Scripts/Entities/Environment/EnvironmentObject.cs
using UnityEngine;
using System.Collections;

public enum EnvironmentType
{
    Wall,
    Barrel,
    HealthPack,
    AmmoPack,
    Turret,
    Crate,
    Spawner
}

public class EnvironmentObject : MonoBehaviour
{
    [Header("Основные настройки")]
    public EnvironmentType type = EnvironmentType.Wall;
    public int health = 100;
    public int maxHealth = 100;
    public bool isDestructible = false;
    public bool respawns = false;
    public float respawnTime = 10f;
    
    [Header("Визуальные эффекты")]
    public Sprite[] damageSprites;
    public ParticleSystem destroyEffect;
    public ParticleSystem hitEffect;
    public AudioClip hitSound;
    public AudioClip destroySound;
    
    [Header("Для бочек (взрывных)")]
    public bool explosive = false;
    public float explosionRadius = 3f;
    public int explosionDamage = 50;
    
    [Header("Для турелей")]
    public bool isTurret = false;
    public float turretRange = 10f;
    public float turretFireRate = 1f;
    public GameObject turretProjectile;
    
    [Header("Для аптечек и патронов")]
    public int healAmount = 30;
    public int ammoAmount = 30;
    
    // Компоненты
    private SpriteRenderer spriteRenderer;
    private Collider2D objectCollider;
    private AudioSource audioSource;
    
    // Состояние
    private bool isActive = true;
    private float respawnTimer = 0f;
    private int currentSpriteIndex = 0;
    
    // Для турелей
    private float turretCooldown = 0f;
    private Transform playerTransform;
    
    private void Awake()
    {
        InitializeComponents();
    }
    
    private void Start()
    {
        if (type == EnvironmentType.Turret)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }
        
        UpdateVisuals();
    }
    
    private void Update()
    {
        if (!isActive && respawns)
        {
            UpdateRespawnTimer();
        }
        
        if (isActive && isTurret)
        {
            UpdateTurret();
        }
    }
    
    private void InitializeComponents()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        objectCollider = GetComponent<Collider2D>();
        audioSource = GetComponent<AudioSource>();
        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.maxDistance = 20f;
        }
    }
    
    public void TakeDamage(int damage, Vector2 hitDirection)
    {
        if (!isActive || !isDestructible) return;
        
        health -= damage;
        
        // Визуальные эффекты
        PlayHitEffect(hitDirection);
        
        // Обновить спрайт повреждения
        UpdateDamageSprite();
        
        // Звук
        if (hitSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hitSound);
        }
        
        // Проверка уничтожения
        if (health <= 0)
        {
            DestroyObject(hitDirection);
        }
    }
    
    private void PlayHitEffect(Vector2 direction)
    {
        if (hitEffect != null)
        {
            ParticleSystem effect = Instantiate(hitEffect, transform.position, Quaternion.identity);
            effect.transform.up = direction;
            effect.Play();
            Destroy(effect.gameObject, 2f);
        }
    }
    
    private void UpdateDamageSprite()
    {
        if (damageSprites == null || damageSprites.Length == 0) return;
        
        float healthPercentage = (float)health / maxHealth;
        int spriteIndex = Mathf.FloorToInt((1f - healthPercentage) * damageSprites.Length);
        spriteIndex = Mathf.Clamp(spriteIndex, 0, damageSprites.Length - 1);
        
        if (spriteIndex != currentSpriteIndex)
        {
            currentSpriteIndex = spriteIndex;
            spriteRenderer.sprite = damageSprites[spriteIndex];
        }
    }
    
    private void DestroyObject(Vector2 hitDirection)
    {
        isActive = false;
        
        // Отключить коллайдер
        if (objectCollider != null)
        {
            objectCollider.enabled = false;
        }
        
        // Визуальные эффекты
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }
        
        // Эффект разрушения
        if (destroyEffect != null)
        {
            ParticleSystem effect = Instantiate(destroyEffect, transform.position, Quaternion.identity);
            effect.Play();
            Destroy(effect.gameObject, 3f);
        }
        
        // Звук разрушения
        if (destroySound != null && audioSource != null)
        {
            audioSource.PlayOneShot(destroySound);
        }
        
        // Взрыв для бочек
        if (explosive)
        {
            Explode();
        }
        
        // Выдать предмет если нужно
        if (type == EnvironmentType.Crate)
        {
            SpawnLoot();
        }
        
        // Уведомить GameManager
        if (type == EnvironmentType.Barrel)
        {
            GameManager.Instance?.OnBarrelDestroyed();
        }
        
        // Запустить респавн если нужно
        if (respawns)
        {
            respawnTimer = respawnTime;
        }
        else
        {
            // Уничтожить объект
            Destroy(gameObject, 2f);
        }
    }
    
    private void Explode()
    {
        // Найти все объекты в радиусе взрыва
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        
        foreach (Collider2D collider in colliders)
        {
            if (collider.CompareTag("Player"))
            {
                PlayerController player = collider.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(explosionDamage);
                }
            }
            else if (collider.CompareTag("Zombie"))
            {
                ZombieController zombie = collider.GetComponent<ZombieController>();
                if (zombie != null)
                {
                    zombie.TakeDamage(explosionDamage);
                }
            }
            else if (collider.CompareTag("Environment"))
            {
                EnvironmentObject envObj = collider.GetComponent<EnvironmentObject>();
                if (envObj != null && envObj != this)
                {
                    Vector2 direction = (collider.transform.position - transform.position).normalized;
                    envObj.TakeDamage(explosionDamage / 2, direction);
                }
            }
        }
        
        // Эффект взрыва
        GameObject explosion = new GameObject("ExplosionEffect");
        explosion.transform.position = transform.position;
        
        // TODO: добавить визуальные эффекты взрыва
    }
    
    private void SpawnLoot()
    {
        // Случайный дроп из ящика
        float random = Random.value;
        
        if (random < 0.4f) // 40% шанс на здоровье
        {
            SpawnHealthPack();
        }
        else if (random < 0.7f) // 30% шанс на патроны
        {
            SpawnAmmoPack();
        }
        else if (random < 0.9f) // 20% шанс на монеты
        {
            SpawnCoins(Random.Range(3, 8));
        }
        // 10% шанс ничего
    }
    
    private void SpawnHealthPack()
    {
        GameObject healthObj = new GameObject("HealthPack");
        healthObj.transform.position = transform.position + Vector3.up * 0.5f;
        healthObj.tag = "HealthPack";
        
        SpriteRenderer sr = healthObj.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Sprites/HealthPack");
        sr.sortingOrder = 10;
        
        CircleCollider2D collider = healthObj.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.5f;
        
        // Автоуничтожение через время
        Destroy(healthObj, 30f);
    }
    
    private void SpawnAmmoPack()
    {
        GameObject ammoObj = new GameObject("AmmoPack");
        ammoObj.transform.position = transform.position + Vector3.up * 0.5f;
        ammoObj.tag = "AmmoPack";
        
        SpriteRenderer sr = ammoObj.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Sprites/AmmoPack");
        sr.sortingOrder = 10;
        
        CircleCollider2D collider = ammoObj.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.5f;
        
        Destroy(ammoObj, 30f);
    }
    
    private void SpawnCoins(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            Vector3 offset = Random.insideUnitCircle * 1f;
            GameObject coinObj = new GameObject($"Coin_{i}");
            coinObj.transform.position = transform.position + offset;
            coinObj.tag = "Coin";
            
            CoinController coin = coinObj.AddComponent<CoinController>();
            coin.value = 1;
            
            SpriteRenderer sr = coinObj.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("Sprites/Coin");
            sr.sortingOrder = 10;
            
            CircleCollider2D collider = coinObj.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.3f;
        }
    }
    
    private void UpdateRespawnTimer()
    {
        respawnTimer -= Time.deltaTime;
        
        if (respawnTimer <= 0f)
        {
            Respawn();
        }
    }
    
    private void Respawn()
    {
        isActive = true;
        health = maxHealth;
        currentSpriteIndex = 0;
        
        if (objectCollider != null)
        {
            objectCollider.enabled = true;
        }
        
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            UpdateVisuals();
        }
        
        // Эффект респавна
        ParticleSystem respawnEffect = Instantiate(hitEffect, transform.position, Quaternion.identity);
        respawnEffect.startColor = Color.green;
        respawnEffect.Play();
        Destroy(respawnEffect.gameObject, 2f);
    }
    
    private void UpdateTurret()
    {
        if (playerTransform == null || turretProjectile == null) return;
        
        turretCooldown -= Time.deltaTime;
        
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        
        if (distance <= turretRange && turretCooldown <= 0f)
        {
            // Стрельба в игрока
            Vector2 direction = (playerTransform.position - transform.position).normalized;
            ShootTurret(direction);
            turretCooldown = 1f / turretFireRate;
        }
    }
    
    private void ShootTurret(Vector2 direction)
    {
        GameObject projectile = Instantiate(turretProjectile, transform.position, Quaternion.identity);
        projectile.transform.up = direction;
        
        BulletController bullet = projectile.GetComponent<BulletController>();
        if (bullet != null)
        {
            bullet.damage = 15;
            bullet.speed = 10f;
        }
        
        // Эффекты стрельбы
        if (hitEffect != null)
        {
            ParticleSystem effect = Instantiate(hitEffect, transform.position, Quaternion.identity);
            effect.transform.up = direction;
            effect.Play();
            Destroy(effect.gameObject, 1f);
        }
        
        // Звук
        if (hitSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hitSound);
        }
    }
    
    private void UpdateVisuals()
    {
        // Установить спрайт в зависимости от типа
        if (spriteRenderer != null)
        {
            string spritePath = GetSpritePath();
            Sprite sprite = Resources.Load<Sprite>(spritePath);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
        }
        
        // Установить цвет в зависимости от типа
        Color objectColor = GetColorByType();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = objectColor;
        }
    }
    
    private string GetSpritePath()
    {
        return type switch
        {
            EnvironmentType.Wall => "Sprites/Wall",
            EnvironmentType.Barrel => "Sprites/Barrel",
            EnvironmentType.HealthPack => "Sprites/HealthPack",
            EnvironmentType.AmmoPack => "Sprites/AmmoPack",
            EnvironmentType.Turret => "Sprites/Turret",
            EnvironmentType.Crate => "Sprites/Crate",
            _ => "Sprites/Default"
        };
    }
    
    private Color GetColorByType()
    {
        return type switch
        {
            EnvironmentType.Wall => Color.gray,
            EnvironmentType.Barrel => new Color(0.6f, 0.3f, 0f),
            EnvironmentType.HealthPack => Color.red,
            EnvironmentType.AmmoPack => Color.yellow,
            EnvironmentType.Turret => Color.blue,
            EnvironmentType.Crate => new Color(0.5f, 0.35f, 0.2f),
            _ => Color.white
        };
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive) return;
        
        // Взаимодействие с игроком
        if (other.CompareTag("Player"))
        {
            switch (type)
            {
                case EnvironmentType.HealthPack:
                    PlayerController player = other.GetComponent<PlayerController>();
                    if (player != null)
                    {
                        player.Heal(healAmount);
                        Destroy(gameObject);
                    }
                    break;
                    
                case EnvironmentType.AmmoPack:
                    WeaponManager weaponManager = other.GetComponent<WeaponManager>();
                    if (weaponManager != null)
                    {
                        weaponManager.AddAmmo(ammoAmount);
                        Destroy(gameObject);
                    }
                    break;
            }
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        // Радиус взрыва для бочек
        if (explosive)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
        
        // Радиус атаки для турелей
        if (isTurret)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, turretRange);
        }
    }
}