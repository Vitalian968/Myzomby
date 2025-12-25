// GameManager.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    // Игровые системы
    [Header("Системы игры")]
    public PlayerController playerController;
    public ZombieSpawner zombieSpawner;
    public UIManager uiManager;
    public WeaponManager weaponManager;
    public SkillSystem skillSystem;
    public MissionSystem missionSystem;
    public AchievementSystem achievementSystem;
    public CameraController cameraController;
    
    [Header("Настройки игры")]
    public float gameSpeed = 1f;
    public bool isPaused = false;
    public bool gameOver = false;
    
    [Header("Данные игры")]
    public int currentWave = 1;
    public int zombiesKilled = 0;
    public int coinsCollected = 0;
    public float survivalTime = 0f;
    public int maxCombo = 0;
    public int playerLevel = 1;
    
    // Ссылки на префабы
    [Header("Префабы")]
    public GameObject playerPrefab;
    public GameObject zombiePrefab;
    public GameObject coinPrefab;
    public GameObject bulletPrefab;
    public GameObject environmentPrefab;
    
    // События
    public delegate void GameEvent();
    public event GameEvent OnGameStart;
    public event GameEvent OnGameOver;
    public event GameEvent OnWaveComplete;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
        
        InitializeSystems();
    }
    
    private void InitializeSystems()
    {
        Debug.Log("Инициализация игровых систем...");
        
        // Инициализация всех систем
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();
        
        if (skillSystem == null)
            skillSystem = FindObjectOfType<SkillSystem>();
        
        if (missionSystem == null)
            missionSystem = FindObjectOfType<MissionSystem>();
        
        if (achievementSystem == null)
            achievementSystem = FindObjectOfType<AchievementSystem>();
        
        LoadGameData();
    }
    
    private void Start()
    {
        StartGame();
    }
    
    private void Update()
    {
        if (!gameOver && !isPaused)
        {
            survivalTime += Time.deltaTime;
            UpdateGameSystems();
        }
    }
    
    private void StartGame()
    {
        Debug.Log("Игра начинается!");
        gameOver = false;
        currentWave = 1;
        zombiesKilled = 0;
        coinsCollected = 0;
        survivalTime = 0f;
        maxCombo = 0;
        
        // Спавн игрока
        SpawnPlayer();
        
        // Спавн окружения
        SpawnEnvironment();
        
        // Запуск систем
        if (zombieSpawner != null)
            zombieSpawner.StartSpawning();
        
        // Вызов события
        OnGameStart?.Invoke();
        
        // Показать UI
        if (uiManager != null)
            uiManager.ShowGameUI();
    }
    
    private void SpawnPlayer()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Player prefab не назначен!");
            return;
        }
        
        Vector3 spawnPosition = new Vector3(0, 0, 0);
        GameObject playerObj = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
        playerController = playerObj.GetComponent<PlayerController>();
        
        if (playerController == null)
        {
            Debug.LogError("PlayerController не найден на префабе игрока!");
        }
    }
    
    private void SpawnEnvironment()
    {
        // Генерация стен, бочек, аптечек и т.д.
        // (реализация из EnvironmentObject в PyGame)
        Debug.Log("Генерация окружения...");
    }
    
    public void AddCoin(int amount = 1)
    {
        coinsCollected += amount;
        
        // Обновление UI
        if (uiManager != null)
            uiManager.UpdateCoins(coinsCollected);
        
        // Обновление миссий
        if (missionSystem != null)
            missionSystem.UpdateMission(MissionType.Collect, amount);
    }
    
    public void ZombieKilled(ZombieController zombie)
    {
        zombiesKilled++;
        
        // Спавн монеты
        SpawnCoin(zombie.transform.position);
        
        // Обновление UI
        if (uiManager != null)
            uiManager.UpdateKills(zombiesKilled);
        
        // Обновление миссий
        if (missionSystem != null)
            missionSystem.UpdateMission(MissionType.Kill, 1);
        
        // Проверка новой волны
        CheckWaveProgress();
    }
    
    private void SpawnCoin(Vector3 position)
    {
        if (coinPrefab == null)
        {
            Debug.LogWarning("Coin prefab не назначен!");
            return;
        }
        
        Instantiate(coinPrefab, position, Quaternion.identity);
    }
    
    private void CheckWaveProgress()
    {
        int zombiesPerWave = 10 * currentWave;
        if (zombiesKilled >= zombiesPerWave)
        {
            currentWave++;
            OnWaveComplete?.Invoke();
            
            if (uiManager != null)
                uiManager.ShowWaveMessage($"Волна {currentWave}!");
        }
    }
    
    public void GameOver()
    {
        gameOver = true;
        
        // Сохранение данных
        SaveGameData();
        
        // Вызов события
        OnGameOver?.Invoke();
        
        // Показать экран проигрыша
        if (uiManager != null)
            uiManager.ShowGameOverScreen();
    }
    
    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        
        if (uiManager != null)
            uiManager.ShowPauseMenu();
    }
    
    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        
        if (uiManager != null)
            uiManager.HidePauseMenu();
    }
    
    public void RestartGame()
    {
        // Перезагрузка сцены
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
    
    private void UpdateGameSystems()
    {
        // Обновление всех систем каждый кадр
        if (missionSystem != null)
            missionSystem.UpdateSurvivalTime(Time.deltaTime);
        
        if (achievementSystem != null)
            achievementSystem.CheckAchievements();
    }
    
    private void SaveGameData()
    {
        PlayerPrefs.SetInt("TotalCoins", PlayerPrefs.GetInt("TotalCoins", 0) + coinsCollected);
        PlayerPrefs.SetInt("TotalKills", PlayerPrefs.GetInt("TotalKills", 0) + zombiesKilled);
        PlayerPrefs.SetFloat("TotalPlayTime", PlayerPrefs.GetFloat("TotalPlayTime", 0) + survivalTime);
        
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (zombiesKilled > highScore)
        {
            PlayerPrefs.SetInt("HighScore", zombiesKilled);
        }
        
        PlayerPrefs.Save();
        Debug.Log("Игровые данные сохранены");
    }
    
    private void LoadGameData()
    {
        // Загрузка сохраненных данных
        // (реализация из SaveData в PyGame)
        Debug.Log("Загрузка игровых данных...");
    }
    
    private void OnApplicationQuit()
    {
        SaveGameData();
    }
}