// Assets/0_Game/Scripts/Systems/WeaponSystem/WeaponSystem.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class WeaponDefinition
{
    public WeaponType type;
    public string displayName;
    public string description;
    public int baseDamage;
    public float baseFireRate; // выстрелов в секунду
    public float bulletSpeed;
    public int unlockCost;
    public bool isUnlocked = false;
    public GameObject bulletPrefab;
    public Sprite weaponIcon;
    public AudioClip shootSound;
    public ParticleSystem muzzleFlash;
    
    // Особые свойства
    public bool isAutomatic = false;
    public int pelletCount = 1; // Для дробовиков
    public float spreadAngle = 0f;
    public bool hasExplosion = false;
    public float explosionRadius = 0f;
    public bool isPiercing = false;
    public int maxPierceCount = 0;
    public bool hasGravity = false;
    public bool returnsToOwner = false;
    public float maxRange = 0f;
    
    // Модификаторы
    public float damageMultiplier = 1f;
    public float fireRateMultiplier = 1f;
    public float bulletSpeedMultiplier = 1f;
}

public class WeaponSystem : MonoBehaviour
{
    [Header("База данных оружия")]
    public List<WeaponDefinition> weaponDatabase = new List<WeaponDefinition>();
    
    [Header("Текущее оружие")]
    public WeaponType currentWeaponType = WeaponType.Pistol;
    public WeaponDefinition currentWeapon;
    public Transform weaponTransform;
    public Transform firePoint;
    
    [Header("Стрельба")]
    public bool canShoot = true;
    public float fireCooldown = 0f;
    public bool isFiring = false;
    public int currentAmmo = 999; // Бесконечные патроны для простоты
    public int maxAmmo = 999;
    
    [Header("Визуальные эффекты")]
    public ParticleSystem shootParticles;
    public Light muzzleLight;
    public Animator weaponAnimator;
    
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip emptySound;
    public AudioClip reloadSound;
    
    [Header("Ссылки")]
    public PlayerController playerController;
    private Dictionary<WeaponType, WeaponDefinition> weaponDictionary = new Dictionary<WeaponType, WeaponDefinition>();
    
    // Для особых типов оружия
    private float specialWeaponTimer = 0f;
    private bool isCharging = false;
    private float chargeTime = 0f;
    
    private void Awake()
    {
        InitializeWeaponDatabase();
        InitializeComponents();
    }
    
    private void Start()
    {
        // Разблокировать стартовое оружие
        UnlockWeapon(WeaponType.Pistol);
        SwitchWeapon(WeaponType.Pistol);
        
        if (playerController == null)
            playerController = GetComponent<PlayerController>();
    }
    
    private void Update()
    {
        UpdateCooldowns();
        HandleInput();
        UpdateWeaponPosition();
        
        // Для оружия с зарядкой
        if (isCharging)
        {
            UpdateCharging();
        }
    }
    
    private void InitializeWeaponDatabase()
    {
        weaponDictionary.Clear();
        
        // Пистолет (стартовое)
        WeaponDefinition pistol = new WeaponDefinition
        {
            type = WeaponType.Pistol,
            displayName = "Пистолет",
            description = "Стандартный пистолет. Надежный и простой.",
            baseDamage = 10,
            baseFireRate = 3f,
            bulletSpeed = 20f,
            unlockCost = 0,
            isUnlocked = true,
            shootSound = null, // Будет назначен в инспекторе
            isAutomatic = false
        };
        weaponDatabase.Add(pistol);
        weaponDictionary[WeaponType.Pistol] = pistol;
        
        // Дробовик
        WeaponDefinition shotgun = new WeaponDefinition
        {
            type = WeaponType.Shotgun,
            displayName = "Дробовик",
            description = "Разлетающиеся пули. Эффективен вблизи.",
            baseDamage = 8,
            baseFireRate = 1f,
            bulletSpeed = 15f,
            unlockCost = 50,
            pelletCount = 5,
            spreadAngle = 30f,
            shootSound = null
        };
        weaponDatabase.Add(shotgun);
        weaponDictionary[WeaponType.Shotgun] = shotgun;
        
        // Винтовка
        WeaponDefinition rifle = new WeaponDefinition
        {
            type = WeaponType.Rifle,
            displayName = "Винтовка",
            description = "Высокий урон на средней дистанции.",
            baseDamage = 15,
            baseFireRate = 4f,
            bulletSpeed = 25f,
            unlockCost = 100,
            shootSound = null
        };
        weaponDatabase.Add(rifle);
        weaponDictionary[WeaponType.Rifle] = rifle;
        
        // Миниган
        WeaponDefinition minigun = new WeaponDefinition
        {
            type = WeaponType.Minigun,
            displayName = "Миниган",
            description = "Очень высокая скорострельность.",
            baseDamage = 5,
            baseFireRate = 15f,
            bulletSpeed = 18f,
            unlockCost = 200,
            isAutomatic = true,
            spreadAngle = 5f,
            shootSound = null
        };
        weaponDatabase.Add(minigun);
        weaponDictionary[WeaponType.Minigun] = minigun;
        
        // Ракетница
        WeaponDefinition rocket = new WeaponDefinition
        {
            type = WeaponType.Rocket,
            displayName = "Ракетница",
            description = "Взрывные ракеты. Радиусный урон.",
            baseDamage = 30,
            baseFireRate = 0.7f,
            bulletSpeed = 12f,
            unlockCost = 300,
            hasExplosion = true,
            explosionRadius = 3f,
            hasGravity = true,
            shootSound = null
        };
        weaponDatabase.Add(rocket);
        weaponDictionary[WeaponType.Rocket] = rocket;
        
        // Лазер
        WeaponDefinition laser = new WeaponDefinition
        {
            type = WeaponType.Laser,
            displayName = "Лазерная пушка",
            description = "Пронзает врагов. Не требует перезарядки.",
            baseDamage = 8,
            baseFireRate = 2f,
            bulletSpeed = 999f, // Мгновенный
            unlockCost = 400,
            isPiercing = true,
            maxPierceCount = 3,
            shootSound = null
        };
        weaponDatabase.Add(laser);
        weaponDictionary[WeaponType.Laser] = laser;
        
        // Снайперская винтовка
        WeaponDefinition sniper = new WeaponDefinition
        {
            type = WeaponType.Sniper,
            displayName = "Снайперка",
            description = "Высокий урон на большой дистанции.",
            baseDamage = 50,
            baseFireRate = 0.5f,
            bulletSpeed = 40f,
            unlockCost = 500,
            isPiercing = true,
            maxPierceCount = 2,
            shootSound = null
        };
        weaponDatabase.Add(sniper);
        weaponDictionary[WeaponType.Sniper] = sniper;
        
        // Гранатомет
        WeaponDefinition grenadeLauncher = new WeaponDefinition
        {
            type = WeaponType.Grenade,
            displayName = "Гранатомет",
            description = "Дульная граната с таймером.",
            baseDamage = 25,
            baseFireRate = 0.8f,
            bulletSpeed = 10f,
            unlockCost = 350,
            hasExplosion = true,
            explosionRadius = 5f,
            hasGravity = true,
            maxRange = 300f,
            shootSound = null
        };
        weaponDatabase.Add(grenadeLauncher);
        weaponDictionary[WeaponType.Grenade] = grenadeLauncher;
        
        // Плазменная винтовка
        WeaponDefinition plasma = new WeaponDefinition
        {
            type = WeaponType.Plasma,
            displayName = "Плазма",
            description = "Пульсирующие плазменные сгустки.",
            baseDamage = 18,
            baseFireRate = 3f,
            bulletSpeed = 15f,
            unlockCost = 550,
            shootSound = null
        };
        weaponDatabase.Add(plasma);
        weaponDictionary[WeaponType.Plasma] = plasma;
        
        // Рельсотрон
        WeaponDefinition railgun = new WeaponDefinition
        {
            type = WeaponType.Railgun,
            displayName = "Рельсотрон",
            description = "Пробивает всё на пути.",
            baseDamage = 40,
            baseFireRate = 0.3f,
            bulletSpeed = 50f,
            unlockCost = 800,
            isPiercing = true,
            maxPierceCount = 5,
            shootSound = null
        };
        weaponDatabase.Add(railgun);
        weaponDictionary[WeaponType.Railgun] = railgun;
        
        // Арбалет
        WeaponDefinition crossbow = new WeaponDefinition
        {
            type = WeaponType.Crossbow,
            displayName = "Арбалет",
            description = "Тихая и смертоносная.",
            baseDamage = 35,
            baseFireRate = 1.5f,
            bulletSpeed = 25f,
            unlockCost = 300,
            shootSound = null
        };
        weaponDatabase.Add(crossbow);
        weaponDictionary[WeaponType.Crossbow] = crossbow;
        
        // Бумеранг
        WeaponDefinition boomerang = new WeaponDefinition
        {
            type = WeaponType.Boomerang,
            displayName = "Бумеранг",
            description = "Возвращается к вам.",
            baseDamage = 15,
            baseFireRate = 2f,
            bulletSpeed = 18f,
            unlockCost = 300,
            returnsToOwner = true,
            maxRange = 200f,
            shootSound = null
        };
        weaponDatabase.Add(boomerang);
        weaponDictionary[WeaponType.Boomerang] = boomerang;
        
        // TODO: Добавить остальное оружие
    }
    
    private void InitializeComponents()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        
        if (weaponTransform == null)
        {
            GameObject weaponObj = new GameObject("Weapon");
            weaponObj.transform.SetParent(transform);
            weaponTransform = weaponObj.transform;
            weaponTransform.localPosition = new Vector3(0.3f, 0f, 0f);
        }
        
        if (firePoint == null)
        {
            GameObject firePointObj = new GameObject("FirePoint");
            firePointObj.transform.SetParent(weaponTransform);
            firePoint = firePointObj.transform;
            firePoint.localPosition = new Vector3(0f, 0.5f, 0f);
        }
    }
    
    private void UpdateCooldowns()
    {
        if (fireCooldown > 0)
        {
            fireCooldown -= Time.deltaTime;
        }
        
        if (specialWeaponTimer > 0)
        {
            specialWeaponTimer -= Time.deltaTime;
        }
    }
    
    private void HandleInput()
    {
        // Автоматическая стрельба
        if (currentWeapon != null && currentWeapon.isAutomatic)
        {
            if (Input.GetMouseButton(0) && canShoot && fireCooldown <= 0)
            {
                Shoot();
            }
        }
        // Одиночные выстрелы
        else
        {
            if (Input.GetMouseButtonDown(0) && canShoot && fireCooldown <= 0)
            {
                Shoot();
            }
        }
        
        // Зажим для зарядки (для рельсотрона и т.д.)
        if (currentWeaponType == WeaponType.Railgun || currentWeaponType == WeaponType.Sniper)
        {
            if (Input.GetMouseButtonDown(0))
            {
                StartCharging();
            }
            
            if (Input.GetMouseButtonUp(0) && isCharging)
            {
                ReleaseCharge();
            }
        }
        
        // Переключение оружия
        HandleWeaponSwitching();
        
        // Перезарядка
        if (Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }
    }
    
    public void Shoot()
    {
        if (currentWeapon == null || !canShoot || fireCooldown > 0 || currentAmmo <= 0)
        {
            // Звук пустого оружия
            if (currentAmmo <= 0 && audioSource != null && emptySound != null)
            {
                audioSource.PlayOneShot(emptySound);
            }
            return;
        }
        
        // Проверка экономии патронов (навык)
        if (playerController != null)
        {
            float ammoSaveChance = playerController.GetSkillBonus("ammo_saver") * 0.1f;
            if (Random.value < ammoSaveChance)
            {
                // Экономим патрон
                PlayMuzzleEffects();
                return;
            }
        }
        
        // Уменьшить патроны
        currentAmmo--;
        
        // Создать пули в зависимости от типа оружия
        switch (currentWeaponType)
        {
            case WeaponType.Shotgun:
                ShootShotgun();
                break;
                
            case WeaponType.Minigun:
                ShootMinigun();
                break;
                
            case WeaponType.Laser:
                ShootLaser();
                break;
                
            case WeaponType.Rocket:
            case WeaponType.Grenade:
                ShootProjectile();
                break;
                
            case WeaponType.Flamethrower:
                ShootFlamethrower();
                break;
                
            case WeaponType.Tesla:
                ShootTesla();
                break;
                
            default:
                ShootStandard();
                break;
        }
        
        // Эффекты
        PlayMuzzleEffects();
        
        // Звук
        if (audioSource != null && currentWeapon.shootSound != null)
        {
            audioSource.PlayOneShot(currentWeapon.shootSound);
        }
        
        // КД стрельбы
        float fireRateMultiplier = 1f;
        if (playerController != null)
        {
            fireRateMultiplier = Mathf.Max(0.3f, 1f + playerController.GetSkillBonus("fire_rate") * 0.08f);
        }
        
        fireCooldown = 1f / (currentWeapon.baseFireRate * fireRateMultiplier * currentWeapon.fireRateMultiplier);
        
        // Анимация
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger("Shoot");
        }
        
        // Отдача
        ApplyRecoil();
        
        Debug.Log($"Выстрел: {currentWeapon.displayName}. Патронов: {currentAmmo}/{maxAmmo}");
    }
    
    private void ShootStandard()
    {
        if (currentWeapon.bulletPrefab == null || firePoint == null)
            return;
        
        GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, firePoint.position, firePoint.rotation);
        SetupBullet(bulletObj);
    }
    
    private void ShootShotgun()
    {
        if (currentWeapon.bulletPrefab == null || firePoint == null)
            return;
        
        for (int i = 0; i < currentWeapon.pelletCount; i++)
        {
            // Случайный разброс
            float spread = Random.Range(-currentWeapon.spreadAngle, currentWeapon.spreadAngle);
            Quaternion rotation = firePoint.rotation * Quaternion.Euler(0, 0, spread);
            
            GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, firePoint.position, rotation);
            SetupBullet(bulletObj);
            
            // Уменьшенный урон для дроби
            BulletController bullet = bulletObj.GetComponent<BulletController>();
            if (bullet != null)
            {
                bullet.damage = Mathf.RoundToInt(bullet.damage * 0.7f);
            }
        }
    }
    
    private void ShootMinigun()
    {
        if (currentWeapon.bulletPrefab == null || firePoint == null)
            return;
        
        // Случайный разброс для минигана
        float spread = Random.Range(-currentWeapon.spreadAngle, currentWeapon.spreadAngle);
        Quaternion rotation = firePoint.rotation * Quaternion.Euler(0, 0, spread);
        
        GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, firePoint.position, rotation);
        SetupBullet(bulletObj);
    }
    
    private void ShootProjectile()
    {
        if (currentWeapon.bulletPrefab == null || firePoint == null)
            return;
        
        GameObject projectile = Instantiate(currentWeapon.bulletPrefab, firePoint.position, firePoint.rotation);
        SetupBullet(projectile);
    }
    
    private void ShootLaser()
    {
        // Создать лазерный луч
        GameObject laserObj = new GameObject("LaserBeam");
        laserObj.transform.position = firePoint.position;
        laserObj.transform.rotation = firePoint.rotation;
        
        LaserBeam laser = laserObj.AddComponent<LaserBeam>();
        laser.range = 20f;
        laser.damagePerTick = currentWeapon.baseDamage;
        
        // Настройка визуальных эффектов
        // TODO: добавить LineRenderer и частицы
    }
    
    private void ShootFlamethrower()
    {
        // Создать частицы огнемета
        if (shootParticles != null)
        {
            shootParticles.Play();
        }
        
        // Периодический урон впереди
        StartCoroutine(FlamethrowerDamage());
    }
    
    private IEnumerator FlamethrowerDamage()
    {
        float duration = 0.5f;
        float tickRate = 0.1f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            // Найти зомби впереди
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                firePoint.position + firePoint.up * 2f,
                new Vector2(2f, 4f),
                firePoint.rotation.eulerAngles.z
            );
            
            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Zombie"))
                {
                    ZombieController zombie = hit.GetComponent<ZombieController>();
                    if (zombie != null)
                    {
                        zombie.TakeDamage(currentWeapon.baseDamage / 3);
                        zombie.SlowDown(0.7f, 1f); // Замедление от огня
                    }
                }
            }
            
            elapsed += tickRate;
            yield return new WaitForSeconds(tickRate);
        }
    }
    
    private void ShootTesla()
    {
        // Найти ближайших зомби
        ZombieController[] zombies = FindObjectsOfType<ZombieController>();
        List<Transform> targets = new List<Transform>();
        
        targets.Add(transform); // Начинаем с себя
        
        // Добавить до maxTargets ближайших зомби
        int maxTargets = 3;
        if (playerController != null)
        {
            maxTargets += playerController.GetSkillBonus("chain_lightning");
        }
        
        foreach (ZombieController zombie in zombies)
        {
            if (zombie.isAlive && Vector3.Distance(transform.position, zombie.transform.position) < 10f)
            {
                targets.Add(zombie.transform);
                if (targets.Count >= maxTargets + 1) // +1 для игрока
                    break;
            }
        }
        
        // Создать цепную молнию
        if (targets.Count > 1)
        {
            GameObject teslaObj = new GameObject("TeslaArc");
            TeslaArc tesla = teslaObj.AddComponent<TeslaArc>();
            tesla.Initialize(targets.ToArray());
        }
    }
    
    private void SetupBullet(GameObject bulletObj)
    {
        BulletController bullet = bulletObj.GetComponent<BulletController>();
        if (bullet != null)
        {
            // Базовый урон
            int baseDamage = currentWeapon.baseDamage;
            
            // Учет навыков игрока
            if (playerController != null)
            {
                float damageMultiplier = 1f + playerController.GetSkillBonus("damage_boost") * 0.1f;
                float critChance = playerController.GetSkillBonus("critical_chance") * 0.05f;
                
                baseDamage = Mathf.RoundToInt(baseDamage * damageMultiplier);
                bullet.isCritical = Random.value < critChance;
                
                // Пробивание
                int pierceCount = playerController.GetSkillBonus("piercing");
                if (pierceCount > 0)
                {
                    bullet.canPierce = true;
                    bullet.maxPierceCount = Mathf.Max(bullet.maxPierceCount, pierceCount);
                }
            }
            
            bullet.damage = baseDamage;
            bullet.speed = currentWeapon.bulletSpeed * currentWeapon.bulletSpeedMultiplier;
            bullet.bulletType = (BulletType)currentWeapon.type;
            
            // Особые свойства
            if (currentWeapon.hasExplosion)
            {
                bullet.explosionRadius = currentWeapon.explosionRadius;
                
                // Учет навыка радиуса взрыва
                if (playerController != null)
                {
                    float explosionBonus = playerController.GetSkillBonus("explosion_radius") * 0.2f;
                    bullet.explosionRadius *= (1f + explosionBonus);
                }
            }
            
            if (currentWeapon.hasGravity)
            {
                bullet.hasGravity = true;
            }
            
            if (currentWeapon.returnsToOwner)
            {
                bullet.returnsToOwner = true;
                bullet.maxDistance = currentWeapon.maxRange;
            }
            
            bullet.SetOwner(gameObject);
        }
    }
    
    private void PlayMuzzleEffects()
    {
        // Вспышка
        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            StartCoroutine(DisableMuzzleLight());
        }
        
        // Частицы
        if (shootParticles != null)
        {
            shootParticles.Play();
        }
        
        // Muzzle flash из оружия
        if (currentWeapon.muzzleFlash != null)
        {
            currentWeapon.muzzleFlash.Play();
        }
    }
    
    private IEnumerator DisableMuzzleLight()
    {
        yield return new WaitForSeconds(0.05f);
        if (muzzleLight != null)
            muzzleLight.enabled = false;
    }
    
    private void ApplyRecoil()
    {
        // Отдача для оружия
        if (weaponTransform != null)
        {
            StartCoroutine(RecoilAnimation());
        }
        
        // Отдача для камеры
        CameraController camera = Camera.main.GetComponent<CameraController>();
        if (camera != null)
        {
            camera.ApplyShake(0.1f, 0.1f);
        }
    }
    
    private IEnumerator RecoilAnimation()
    {
        Vector3 originalPos = weaponTransform.localPosition;
        Vector3 recoilPos = originalPos - new Vector3(0.1f, 0f, 0f);
        
        // Отдача назад
        float elapsed = 0f;
        float duration = 0.05f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            weaponTransform.localPosition = Vector3.Lerp(originalPos, recoilPos, elapsed / duration);
            yield return null;
        }
        
        // Возврат
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            weaponTransform.localPosition = Vector3.Lerp(recoilPos, originalPos, elapsed / duration);
            yield return null;
        }
        
        weaponTransform.localPosition = originalPos;
    }
    
    private void HandleWeaponSwitching()
    {
        // Цифровые клавиши
        if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchWeapon(WeaponType.Pistol);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchWeapon(WeaponType.Shotgun);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchWeapon(WeaponType.Rifle);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SwitchWeapon(WeaponType.Minigun);
        if (Input.GetKeyDown(KeyCode.Alpha5)) SwitchWeapon(WeaponType.Rocket);
        if (Input.GetKeyDown(KeyCode.Alpha6)) SwitchWeapon(WeaponType.Laser);
        if (Input.GetKeyDown(KeyCode.Alpha7)) SwitchWeapon(WeaponType.Sniper);
        if (Input.GetKeyDown(KeyCode.Alpha8)) SwitchWeapon(WeaponType.Grenade);
        if (Input.GetKeyDown(KeyCode.Alpha9)) SwitchWeapon(WeaponType.Plasma);
        if (Input.GetKeyDown(KeyCode.Alpha0)) SwitchWeapon(WeaponType.Railgun);
        
        // Колесо мыши
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            List<WeaponType> unlockedWeapons = GetUnlockedWeapons();
            int currentIndex = unlockedWeapons.IndexOf(currentWeaponType);
            
            if (scroll > 0) // Вверх
            {
                currentIndex = (currentIndex - 1 + unlockedWeapons.Count) % unlockedWeapons.Count;
            }
            else // Вниз
            {
                currentIndex = (currentIndex + 1) % unlockedWeapons.Count;
            }
            
            SwitchWeapon(unlockedWeapons[currentIndex]);
        }
        
        // Q/E для быстрого переключения
        if (Input.GetKeyDown(KeyCode.Q))
        {
            // Переключить на предыдущее оружие
            List<WeaponType> unlockedWeapons = GetUnlockedWeapons();
            int currentIndex = unlockedWeapons.IndexOf(currentWeaponType);
            int prevIndex = (currentIndex - 1 + unlockedWeapons.Count) % unlockedWeapons.Count;
            SwitchWeapon(unlockedWeapons[prevIndex]);
        }
        
        if (Input.GetKeyDown(KeyCode.E))
        {
            // Переключить на следующее оружие
            List<WeaponType> unlockedWeapons = GetUnlockedWeapons();
            int currentIndex = unlockedWeapons.IndexOf(currentWeaponType);
            int nextIndex = (currentIndex + 1) % unlockedWeapons.Count;
            SwitchWeapon(unlockedWeapons[nextIndex]);
        }
    }
    
    public void SwitchWeapon(WeaponType newWeaponType)
    {
        if (!weaponDictionary.ContainsKey(newWeaponType))
        {
            Debug.LogWarning($"Оружие {newWeaponType} не найдено в базе данных!");
            return;
        }
        
        WeaponDefinition newWeapon = weaponDictionary[newWeaponType];
        
        if (!newWeapon.isUnlocked)
        {
            Debug.Log($"Оружие {newWeapon.displayName} не разблокировано!");
            return;
        }
        
        // Сохранить предыдущее оружие
        WeaponType previousWeapon = currentWeaponType;
        
        // Переключить
        currentWeaponType = newWeaponType;
        currentWeapon = newWeapon;
        
        // Обновить UI
        UIManager.Instance?.UpdateWeaponDisplay(newWeaponType);
        
        // Звук переключения
        if (audioSource != null)
        {
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.Play();
        }
        
        // Анимация переключения
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger("Switch");
        }
        
        // Сбросить КД
        fireCooldown = 0f;
        
        Debug.Log($"Переключено на: {newWeapon.displayName}");
    }
    
    private void UpdateWeaponPosition()
    {
        if (weaponTransform == null || Camera.main == null)
            return;
        
        // Поворот оружия к курсору
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = mousePos - transform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        
        weaponTransform.rotation = Quaternion.Euler(0, 0, angle);
        
        // Переворот спрайта при стрельбе влево
        if (direction.x < 0)
        {
            weaponTransform.localScale = new Vector3(1f, -1f, 1f);
            if (firePoint != null)
                firePoint.localPosition = new Vector3(0f, -0.5f, 0f);
        }
        else
        {
            weaponTransform.localScale = Vector3.one;
            if (firePoint != null)
                firePoint.localPosition = new Vector3(0f, 0.5f, 0f);
        }
    }
    
    private void StartCharging()
    {
        isCharging = true;
        chargeTime = 0f;
        
        // Визуальные эффекты зарядки
        Debug.Log("Начата зарядка...");
    }
    
    private void UpdateCharging()
    {
        chargeTime += Time.deltaTime;
        
        // Визуальная обратная связь
        // TODO: индикатор зарядки на UI
        
        // Максимальное время зарядки
        float maxChargeTime = 2f;
        if (chargeTime >= maxChargeTime)
        {
            ReleaseCharge();
        }
    }
    
    private void ReleaseCharge()
    {
        if (!isCharging)
            return;
        
        isCharging = false;
        
        // Урон зависит от времени зарядки
        float chargeMultiplier = Mathf.Clamp(chargeTime, 1f, 3f);
        int chargedDamage = Mathf.RoundToInt(currentWeapon.baseDamage * chargeMultiplier);
        
        // Создать заряженный выстрел
        GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, firePoint.position, firePoint.rotation);
        BulletController bullet = bulletObj.GetComponent<BulletController>();
        if (bullet != null)
        {
            bullet.damage = chargedDamage;
            bullet.isCritical = true;
            bullet.speed = currentWeapon.bulletSpeed * 1.5f;
        }
        
        // Эффекты
        PlayMuzzleEffects();
        
        // Сброс
        fireCooldown = 1f / currentWeapon.baseFireRate;
        chargeTime = 0f;
        
        Debug.Log($"Заряженный выстрел! Урон: {chargedDamage} (x{chargeMultiplier:F1})");
    }
    
    public void Reload()
    {
        if (currentAmmo >= maxAmmo)
            return;
        
        // Анимация перезарядки
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger("Reload");
        }
        
        // Звук перезарядки
        if (audioSource != null && reloadSound != null)
        {
            audioSource.PlayOneShot(reloadSound);
        }
        
        // Запретить стрельбу во время перезарядки
        canShoot = false;
        StartCoroutine(ReloadRoutine());
    }
    
    private IEnumerator ReloadRoutine()
    {
        // Время перезарядки зависит от оружия
        float reloadTime = 1.5f;
        if (currentWeaponType == WeaponType.Shotgun)
            reloadTime = 2f;
        if (currentWeaponType == WeaponType.Sniper)
            reloadTime = 2.5f;
        
        yield return new WaitForSeconds(reloadTime);
        
        // Полная перезарядка
        currentAmmo = maxAmmo;
        canShoot = true;
        
        Debug.Log($"Перезаряжено! Патронов: {currentAmmo}/{maxAmmo}");
    }
    
    public bool UnlockWeapon(WeaponType weaponType)
    {
        if (weaponDictionary.ContainsKey(weaponType))
        {
            WeaponDefinition weapon = weaponDictionary[weaponType];
            
            if (!weapon.isUnlocked)
            {
                weapon.isUnlocked = true;
                
                // Сохранить в PlayerPrefs
                PlayerPrefs.SetInt($"Weapon_{weaponType}_Unlocked", 1);
                PlayerPrefs.Save();
                
                Debug.Log($"Оружие разблокировано: {weapon.displayName}");
                return true;
            }
        }
        
        return false;
    }
    
    public bool BuyWeapon(WeaponType weaponType, PlayerController player)
    {
        if (weaponDictionary.ContainsKey(weaponType) && player != null)
        {
            WeaponDefinition weapon = weaponDictionary[weaponType];
            
            if (!weapon.isUnlocked && player.coins >= weapon.unlockCost)
            {
                player.coins -= weapon.unlockCost;
                weapon.isUnlocked = true;
                
                // Сохранить
                PlayerPrefs.SetInt($"Weapon_{weaponType}_Unlocked", 1);
                PlayerPrefs.Save();
                
                Debug.Log($"Куплено оружие: {weapon.displayName} за {weapon.unlockCost} монет");
                return true;
            }
        }
        
        return false;
    }
    
    public List<WeaponType> GetUnlockedWeapons()
    {
        List<WeaponType> unlocked = new List<WeaponType>();
        
        foreach (WeaponDefinition weapon in weaponDatabase)
        {
            if (weapon.isUnlocked)
            {
                unlocked.Add(weapon.type);
            }
        }
        
        return unlocked;
    }
    
    public WeaponDefinition GetWeaponDefinition(WeaponType weaponType)
    {
        if (weaponDictionary.ContainsKey(weaponType))
            return weaponDictionary[weaponType];
        
        return null;
    }
    
    public void UpgradeWeapon(WeaponType weaponType, float damageMultiplier, float fireRateMultiplier)
    {
        if (weaponDictionary.ContainsKey(weaponType))
        {
            WeaponDefinition weapon = weaponDictionary[weaponType];
            weapon.damageMultiplier *= damageMultiplier;
            weapon.fireRateMultiplier *= fireRateMultiplier;
            
            Debug.Log($"Оружие улучшено: {weapon.displayName} Урон: x{weapon.damageMultiplier:F2} Скорость: x{weapon.fireRateMultiplier:F2}");
        }
    }
    
    public void AddAmmo(int amount)
    {
        currentAmmo = Mathf.Min(maxAmmo, currentAmmo + amount);
        Debug.Log($"Добавлено {amount} патронов. Всего: {currentAmmo}");
    }
}