// Assets/0_Game/Scripts/Entities/Zombies/ZombieSpawner.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ZombieSpawner : MonoBehaviour
{
    [Header("Настройки спавна")]
    public GameObject[] zombiePrefabs;
    public Transform[] spawnPoints;
    public float spawnInterval = 2f;
    public int maxZombies = 20;
    public float spawnRadius = 10f;
    
    [Header("Волны")]
    public int currentWave = 1;
    public int zombiesPerWave = 10;
    public int zombiesSpawnedThisWave = 0;
    public bool waveInProgress = false;
    
    [Header("Сложность")]
    public float difficultyMultiplier = 1f;
    public AnimationCurve waveDifficultyCurve;
    
    [Header("Ссылки")]
    public Transform playerTransform;
    private List<GameObject> activeZombies = new List<GameObject>();
    
    private float spawnTimer = 0f;
    private bool isSpawning = false;
    
    private void Start()
    {
        if (playerTransform == null)
        {
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player != null)
                playerTransform = player.transform;
        }
        
        StartWave();
    }
    
    private void Update()
    {
        if (!isSpawning || GameManager.Instance?.gameOver == true)
            return;
        
        spawnTimer += Time.deltaTime;
        
        if (spawnTimer >= spawnInterval && activeZombies.Count < maxZombies)
        {
            SpawnZombie();
            spawnTimer = 0f;
        }
        
        // Очистка мертвых зомби из списка
        for (int i = activeZombies.Count - 1; i >= 0; i--)
        {
            if (activeZombies[i] == null)
            {
                activeZombies.RemoveAt(i);
            }
        }
    }
    
    public void StartSpawning()
    {
        isSpawning = true;
        Debug.Log("Спавн зомби начат");
    }
    
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("Спавн зомби остановлен");
    }
    
    private void SpawnZombie()
    {
        if (zombiePrefabs.Length == 0 || playerTransform == null)
            return;
        
        // Выбор точки спавна
        Vector3 spawnPosition = GetSpawnPosition();
        
        // Выбор типа зомби в зависимости от волны
        GameObject zombiePrefab = ChooseZombiePrefab();
        
        // Создание зомби
        GameObject zombie = Instantiate(zombiePrefab, spawnPosition, Quaternion.identity);
        
        // Настройка зомби
        ZombieController zombieController = zombie.GetComponent<ZombieController>();
        if (zombieController != null)
        {
            zombieController.level = currentWave;
            
            // Масштабирование сложности
            float waveMultiplier = waveDifficultyCurve.Evaluate(currentWave / 10f);
            zombieController.damage = Mathf.RoundToInt(zombieController.damage * waveMultiplier);
            zombieController.currentHealth = Mathf.RoundToInt(zombieController.currentHealth * waveMultiplier);
        }
        
        activeZombies.Add(zombie);
        zombiesSpawnedThisWave++;
        
        // Проверка завершения волны
        if (zombiesSpawnedThisWave >= zombiesPerWave)
        {
            CompleteWave();
        }
    }
    
    private Vector3 GetSpawnPosition()
    {
        if (spawnPoints.Length > 0)
        {
            // Случайная точка из массива
            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            return spawnPoint.position;
        }
        else
        {
            // Случайная позиция вокруг игрока
            Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
            Vector3 spawnPos = playerTransform.position + new Vector3(randomCircle.x, randomCircle.y, 0);
            
            // Проверка, чтобы не спавнить слишком близко к игроку
            if (Vector3.Distance(spawnPos, playerTransform.position) < 5f)
            {
                spawnPos = playerTransform.position + new Vector3(randomCircle.x * 1.5f, randomCircle.y * 1.5f, 0);
            }
            
            return spawnPos;
        }
    }
    
    private GameObject ChooseZombiePrefab()
    {
        // Вероятности появления разных типов зомби
        float[] probabilities = GetZombieProbabilities();
        
        float total = 0f;
        foreach (float prob in probabilities)
        {
            total += prob;
        }
        
        float randomPoint = Random.value * total;
        
        for (int i = 0; i < probabilities.Length; i++)
        {
            if (randomPoint < probabilities[i])
            {
                return zombiePrefabs[i % zombiePrefabs.Length];
            }
            else
            {
                randomPoint -= probabilities[i];
            }
        }
        
        return zombiePrefabs[0]; // Fallback
    }
    
    private float[] GetZombieProbabilities()
    {
        // Вероятности зависят от текущей волны
        float[] probabilities = new float[zombiePrefabs.Length];
        
        // Базовые вероятности
        for (int i = 0; i < probabilities.Length; i++)
        {
            probabilities[i] = 1f;
        }
        
        // Модификаторы по волнам
        if (currentWave >= 3)
        {
            // Появляются быстрые зомби
            // Найти индекс быстрых зомби
            for (int i = 0; i < zombiePrefabs.Length; i++)
            {
                ZombieController zc = zombiePrefabs[i].GetComponent<ZombieController>();
                if (zc != null && zc.zombieType == ZombieType.Fast)
                {
                    probabilities[i] = 0.3f;
                }
            }
        }
        
        if (currentWave >= 5)
        {
            // Появляются танки
            for (int i = 0; i < zombiePrefabs.Length; i++)
            {
                ZombieController zc = zombiePrefabs[i].GetComponent<ZombieController>();
                if (zc != null && zc.zombieType == ZombieType.Tank)
                {
                    probabilities[i] = 0.2f;
                }
            }
        }
        
        if (currentWave >= 10)
        {
            // Появляются боссы
            for (int i = 0; i < zombiePrefabs.Length; i++)
            {
                ZombieController zc = zombiePrefabs[i].GetComponent<ZombieController>();
                if (zc != null && zc.zombieType == ZombieType.Boss)
                {
                    probabilities[i] = 0.1f;
                }
            }
        }
        
        return probabilities;
    }
    
    public void StartWave()
    {
        currentWave = GameManager.Instance?.currentWave ?? 1;
        zombiesPerWave = 10 * currentWave;
        zombiesSpawnedThisWave = 0;
        waveInProgress = true;
        
        Debug.Log($"Начата волна {currentWave}! Зомби для спавна: {zombiesPerWave}");
        
        // Обновить UI
        UIManager.Instance?.UpdateWave(currentWave);
        
        // Сообщить GameManager
        GameManager.Instance?.OnWaveComplete?.Invoke();
    }
    
    private void CompleteWave()
    {
        waveInProgress = false;
        StopSpawning();
        
        Debug.Log($"Волна {currentWave} завершена!");
        
        // Подождать, пока все зомби не будут убиты
        StartCoroutine(WaitForWaveCleanup());
    }
    
    private IEnumerator WaitForWaveCleanup()
    {
        // Ждем, пока не останется зомби
        while (activeZombies.Count > 0)
        {
            yield return new WaitForSeconds(1f);
            
            // Очистка null зомби
            activeZombies.RemoveAll(z => z == null);
        }
        
        yield return new WaitForSeconds(2f); // Пауза между волнами
        
        // Начать следующую волну
        currentWave++;
        StartWave();
        StartSpawning();
    }
    
    public void ForceNextWave()
    {
        // Уничтожить всех зомби
        foreach (GameObject zombie in activeZombies)
        {
            if (zombie != null)
            {
                Destroy(zombie);
            }
        }
        
        activeZombies.Clear();
        CompleteWave();
    }
    
    private void OnDrawGizmos()
    {
        // Отображение точек спавна
        Gizmos.color = Color.red;
        
        if (spawnPoints.Length > 0)
        {
            foreach (Transform point in spawnPoints)
            {
                Gizmos.DrawSphere(point.position, 0.5f);
                Gizmos.DrawWireSphere(point.position, 1f);
            }
        }
        else if (playerTransform != null)
        {
            Gizmos.DrawWireSphere(playerTransform.position, spawnRadius);
        }
    }
}