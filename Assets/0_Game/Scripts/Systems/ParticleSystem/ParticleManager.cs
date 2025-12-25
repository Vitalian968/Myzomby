// Assets/0_Game/Scripts/Systems/ParticleSystem/ParticleManager.cs
using UnityEngine;
using System.Collections.Generic;

public enum ParticleType
{
    Blood,
    Explosion,
    Smoke,
    Spark,
    Heal,
    LevelUp,
    CoinCollect,
    WeaponTrail,
    MuzzleFlash,
    HitEffect
}

[System.Serializable]
public class ParticlePrefab
{
    public ParticleType type;
    public GameObject prefab;
    public int poolSize = 10;
}

public class ParticleManager : MonoBehaviour
{
    public static ParticleManager Instance { get; private set; }
    
    [Header("Префабы частиц")]
    public ParticlePrefab[] particlePrefabs;
    
    [Header("Настройки")]
    public bool autoCleanup = true;
    public float cleanupInterval = 5f;
    
    // Пул объектов
    private Dictionary<ParticleType, Queue<GameObject>> particlePool = new Dictionary<ParticleType, Queue<GameObject>>();
    private Dictionary<ParticleType, ParticlePrefab> prefabDictionary = new Dictionary<ParticleType, ParticlePrefab>();
    
    // Таймер очистки
    private float cleanupTimer = 0f;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeParticleSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Update()
    {
        if (autoCleanup)
        {
            cleanupTimer += Time.deltaTime;
            if (cleanupTimer >= cleanupInterval)
            {
                CleanupOldParticles();
                cleanupTimer = 0f;
            }
        }
    }
    
    private void InitializeParticleSystem()
    {
        // Инициализировать словарь префабов
        foreach (ParticlePrefab prefab in particlePrefabs)
        {
            prefabDictionary[prefab.type] = prefab;
        }
        
        // Создать пулы для каждого типа частиц
        foreach (ParticleType type in System.Enum.GetValues(typeof(ParticleType)))
        {
            particlePool[type] = new Queue<GameObject>();
            
            if (prefabDictionary.ContainsKey(type))
            {
                ParticlePrefab prefab = prefabDictionary[type];
                
                for (int i = 0; i < prefab.poolSize; i++)
                {
                    GameObject particleObj = CreateParticleObject(type);
                    particlePool[type].Enqueue(particleObj);
                }
            }
        }
        
        Debug.Log($"Система частиц инициализирована. Типов: {particlePool.Count}");
    }
    
    private GameObject CreateParticleObject(ParticleType type)
    {
        if (!prefabDictionary.ContainsKey(type))
        {
            Debug.LogWarning($"Префаб для типа частиц {type} не найден!");
            return new GameObject($"Particle_{type}");
        }
        
        GameObject prefab = prefabDictionary[type].prefab;
        if (prefab == null)
        {
            Debug.LogWarning($"Префаб для типа частиц {type} не назначен!");
            return new GameObject($"Particle_{type}");
        }
        
        GameObject particleObj = Instantiate(prefab, transform);
        particleObj.SetActive(false);
        
        // Добавить компонент для автоуничтожения
        ParticleAutoDestroy autoDestroy = particleObj.AddComponent<ParticleAutoDestroy>();
        autoDestroy.particleType = type;
        
        return particleObj;
    }
    
    #region Создание частиц
    
    public GameObject SpawnParticle(ParticleType type, Vector3 position, Quaternion rotation)
    {
        return SpawnParticle(type, position, rotation, Color.white);
    }
    
    public GameObject SpawnParticle(ParticleType type, Vector3 position, Quaternion rotation, Color color)
    {
        return SpawnParticle(type, position, rotation, color, 1f);
    }
    
    public GameObject SpawnParticle(ParticleType type, Vector3 position, Quaternion rotation, Color color, float size)
    {
        GameObject particle = GetParticleFromPool(type);
        
        if (particle == null)
        {
            Debug.LogWarning($"Не удалось получить частицу типа {type} из пула!");
            return null;
        }
        
        // Настройка позиции и вращения
        particle.transform.position = position;
        particle.transform.rotation = rotation;
        particle.transform.localScale = Vector3.one * size;
        
        // Настройка цвета
        SetParticleColor(particle, color);
        
        // Активировать
        particle.SetActive(true);
        
        // Запустить систему частиц
        ParticleSystem ps = particle.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ps.Play();
        }
        
        return particle;
    }
    
    public void SpawnParticles(ParticleType type, Vector3 position, int count, Color color, float spread = 0.5f)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = Random.insideUnitSphere * spread;
            Quaternion rotation = Quaternion.Euler(
                Random.Range(0f, 360f),
                Random.Range(0f, 360f),
                Random.Range(0f, 360f)
            );
            
            SpawnParticle(type, position + offset, rotation, color, Random.Range(0.8f, 1.2f));
        }
    }
    
    #endregion
    
    #region Управление пулом
    
    private GameObject GetParticleFromPool(ParticleType type)
    {
        if (!particlePool.ContainsKey(type))
        {
            Debug.LogWarning($"Пул для типа частиц {type} не существует!");
            return null;
        }
        
        Queue<GameObject> pool = particlePool[type];
        
        // Если в пуле нет объектов, создать новый
        if (pool.Count == 0)
        {
            GameObject newParticle = CreateParticleObject(type);
            return newParticle;
        }
        
        GameObject particle = pool.Dequeue();
        
        // Если объект был уничтожен, создать новый
        if (particle == null)
        {
            particle = CreateParticleObject(type);
        }
        
        return particle;
    }
    
    public void ReturnToPool(ParticleType type, GameObject particle)
    {
        if (particle == null || !particlePool.ContainsKey(type)) return;
        
        // Деактивировать
        particle.SetActive(false);
        
        // Сбросить трансформ
        particle.transform.SetParent(transform);
        particle.transform.localPosition = Vector3.zero;
        particle.transform.localRotation = Quaternion.identity;
        particle.transform.localScale = Vector3.one;
        
        // Вернуть в пул
        particlePool[type].Enqueue(particle);
    }
    
    #endregion
    
    #region Специальные эффекты
    
    public void SpawnBloodEffect(Vector3 position, Vector3 direction, int amount = 10)
    {
        Color bloodColor = new Color(0.6f, 0f, 0f);
        
        for (int i = 0; i < amount; i++)
        {
            Vector3 offset = Random.insideUnitSphere * 0.3f;
            Quaternion rotation = Quaternion.LookRotation(direction + Random.insideUnitSphere * 0.3f);
            
            SpawnParticle(ParticleType.Blood, position + offset, rotation, bloodColor, Random.Range(0.5f, 1.5f));
        }
        
        // Дополнительные частицы
        SpawnParticle(ParticleType.Smoke, position, Quaternion.identity, new Color(0.3f, 0f, 0f), 0.8f);
    }
    
    public void SpawnExplosionEffect(Vector3 position, float size = 1f, Color color = default)
    {
        if (color == default) color = new Color(1f, 0.5f, 0f);
        
        // Основной взрыв
        SpawnParticle(ParticleType.Explosion, position, Quaternion.identity, color, size);
        
        // Искры
        SpawnParticles(ParticleType.Spark, position, 15, Color.yellow, size * 0.5f);
        
        // Дым
        SpawnParticles(ParticleType.Smoke, position, 8, Color.gray, size * 0.8f);
        
        // Кольцо ударной волны
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Quaternion rotation = Quaternion.LookRotation(direction);
            
            SpawnParticle(ParticleType.Smoke, position, rotation, new Color(1f, 0.8f, 0.2f), size * 0.3f);
        }
    }
    
    public void SpawnHealEffect(Vector3 position)
    {
        SpawnParticle(ParticleType.Heal, position, Quaternion.identity, Color.green, 1f);
        
        // Свечение
        for (int i = 0; i < 8; i++)
        {
            Vector3 offset = Random.onUnitSphere * 0.5f;
            SpawnParticle(ParticleType.Spark, position + offset, Quaternion.identity, 
                         new Color(0f, 1f, 0.5f), Random.Range(0.3f, 0.6f));
        }
    }
    
    public void SpawnLevelUpEffect(Vector3 position)
    {
        Color[] rainbowColors = {
            Color.red, new Color(1f, 0.5f, 0f), Color.yellow, Color.green,
            Color.cyan, Color.blue, new Color(0.5f, 0f, 1f)
        };
        
        // Кольцо частиц
        for (int i = 0; i < 24; i++)
        {
            float angle = i * 15f;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 spawnPos = position + direction * 1.5f;
            
            Color particleColor = rainbowColors[i % rainbowColors.Length];
            SpawnParticle(ParticleType.Spark, spawnPos, Quaternion.identity, particleColor, 0.4f);
        }
        
        // Центральная вспышка
        SpawnParticle(ParticleType.Explosion, position, Quaternion.identity, Color.white, 2f);
    }
    
    public void SpawnWeaponTrail(Vector3 startPos, Vector3 endPos, Color color, float width = 0.1f)
    {
        Vector3 direction = (endPos - startPos).normalized;
        float distance = Vector3.Distance(startPos, endPos);
        
        // Создать линию из частиц
        int particlesCount = Mathf.CeilToInt(distance * 2f);
        
        for (int i = 0; i < particlesCount; i++)
        {
            float t = (float)i / particlesCount;
            Vector3 spawnPos = Vector3.Lerp(startPos, endPos, t);
            Vector3 offset = Random.insideUnitSphere * width * 0.5f;
            
            Quaternion rotation = Quaternion.LookRotation(direction + Random.insideUnitSphere * 0.1f);
            
            SpawnParticle(ParticleType.WeaponTrail, spawnPos + offset, rotation, color, Random.Range(0.5f, 1f));
        }
    }
    
    public void SpawnHitEffect(Vector3 position, Vector3 normal, Color color = default)
    {
        if (color == default) color = Color.white;
        
        Quaternion rotation = Quaternion.LookRotation(normal);
        SpawnParticle(ParticleType.HitEffect, position, rotation, color, 1f);
        
        // Искры
        for (int i = 0; i < 5; i++)
        {
            Vector3 sparkDir = Vector3.Reflect(Random.onUnitSphere, normal);
            Quaternion sparkRot = Quaternion.LookRotation(sparkDir);
            
            SpawnParticle(ParticleType.Spark, position, sparkRot, color, Random.Range(0.3f, 0.6f));
        }
    }
    
    #endregion
    
    #region Утилиты
    
    private void SetParticleColor(GameObject particle, Color color)
    {
        ParticleSystem ps = particle.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = color;
        }
        
        // Также попытаться изменить цвет у всех дочерних систем частиц
        ParticleSystem[] childSystems = particle.GetComponentsInChildren<ParticleSystem>();
        foreach (ParticleSystem childPs in childSystems)
        {
            ParticleSystem.MainModule childMain = childPs.main;
            childMain.startColor = Color.Lerp(childMain.startColor.color, color, 0.5f);
        }
    }
    
    private void CleanupOldParticles()
    {
        // Очистка старых частиц (те, что далеко от камеры)
        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;
        
        float cleanupDistance = 50f;
        
        foreach (Transform child in transform)
        {
            if (child.gameObject.activeSelf)
            {
                float distance = Vector3.Distance(child.position, mainCamera.transform.position);
                if (distance > cleanupDistance)
                {
                    ParticleAutoDestroy autoDestroy = child.GetComponent<ParticleAutoDestroy>();
                    if (autoDestroy != null)
                    {
                        autoDestroy.ReturnToPool();
                    }
                }
            }
        }
    }
    
    public void ClearAllParticles()
    {
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
        
        // Переинициализировать пул
        foreach (ParticleType type in particlePool.Keys)
        {
            particlePool[type].Clear();
        }
        
        InitializeParticleSystem();
    }
    
    #endregion
    
    #region Статические методы для удобства
    
    public static void Spawn(ParticleType type, Vector3 position)
    {
        Instance?.SpawnParticle(type, position, Quaternion.identity);
    }
    
    public static void Spawn(ParticleType type, Vector3 position, Color color)
    {
        Instance?.SpawnParticle(type, position, Quaternion.identity, color);
    }
    
    public static void SpawnExplosion(Vector3 position, float size = 1f)
    {
        Instance?.SpawnExplosionEffect(position, size);
    }
    
    public static void SpawnBlood(Vector3 position, Vector3 direction)
    {
        Instance?.SpawnBloodEffect(position, direction);
    }
    
    #endregion
}

// Компонент для автоуничтожения частиц
public class ParticleAutoDestroy : MonoBehaviour
{
    public ParticleType particleType;
    public float lifetime = 2f;
    
    private float timer = 0f;
    private bool isPlaying = false;
    
    private void OnEnable()
    {
        timer = 0f;
        isPlaying = true;
    }
    
    private void Update()
    {
        if (!isPlaying) return;
        
        timer += Time.deltaTime;
        
        // Проверить, закончилась ли система частиц
        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps != null && !ps.IsAlive())
        {
            ReturnToPool();
            return;
        }
        
        // Или истекло время жизни
        if (timer >= lifetime)
        {
            ReturnToPool();
        }
    }
    
    public void ReturnToPool()
    {
        if (!isPlaying) return;
        
        isPlaying = false;
        
        if (ParticleManager.Instance != null)
        {
            ParticleManager.Instance.ReturnToPool(particleType, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}