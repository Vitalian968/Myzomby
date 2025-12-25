// Assets/0_Game/Scripts/Core/SaveSystem.cs
using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

[System.Serializable]
public class GameSaveData
{
    // Статистика игрока
    public int totalCoins = 0;
    public int totalZombiesKilled = 0;
    public float totalPlayTime = 0f;
    public int highScore = 0;
    public int barrelsDestroyed = 0;
    
    // Разблокированное оружие
    public List<string> unlockedWeapons = new List<string>();
    
    // Уровни навыков
    public Dictionary<string, int> skillLevels = new Dictionary<string, int>();
    
    // Прогресс миссий
    public Dictionary<string, bool> completedMissions = new Dictionary<string, bool>();
    public Dictionary<string, int> missionProgress = new Dictionary<string, int>();
    
    // Достижения
    public Dictionary<string, bool> unlockedAchievements = new Dictionary<string, bool>();
    public Dictionary<string, int> achievementProgress = new Dictionary<string, int>();
    
    // Настройки игры
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    public bool showTutorial = true;
    public int graphicsQuality = 2;
    
    // Дата последнего сохранения
    public DateTime lastSaveTime;
    
    // Версия сохранения (для миграции)
    public int saveVersion = 1;
}

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    
    [Header("Настройки сохранения")]
    public string saveFileName = "zombie_survival_save.dat";
    public bool useEncryption = true;
    public string encryptionKey = "Z0mb13Surv!v@l2024";
    
    [Header("Автосохранение")]
    public bool autoSaveEnabled = true;
    public float autoSaveInterval = 60f; // секунды
    
    // Текущие данные
    private GameSaveData currentSaveData;
    private string saveFilePath;
    private float autoSaveTimer = 0f;
    
    // События
    public delegate void SaveEventHandler();
    public event SaveEventHandler OnGameSaved;
    public event SaveEventHandler OnGameLoaded;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeSaveSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        LoadGame();
    }
    
    private void Update()
    {
        if (autoSaveEnabled)
        {
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= autoSaveInterval)
            {
                AutoSave();
                autoSaveTimer = 0f;
            }
        }
    }
    
    private void InitializeSaveSystem()
    {
        // Определить путь сохранения
        saveFilePath = Path.Combine(Application.persistentDataPath, saveFileName);
        
        // Создать начальные данные если нужно
        if (currentSaveData == null)
        {
            currentSaveData = new GameSaveData();
        }
        
        Debug.Log($"Система сохранения инициализирована. Путь: {saveFilePath}");
    }
    
    #region Основные операции
    
    public void SaveGame()
    {
        try
        {
            // Обновить данные перед сохранением
            UpdateSaveData();
            
            // Сериализовать данные
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(saveFilePath, FileMode.Create);
            
            // Шифрование если включено
            if (useEncryption)
            {
                string jsonData = JsonUtility.ToJson(currentSaveData);
                string encryptedData = EncryptDecrypt(jsonData, encryptionKey);
                formatter.Serialize(stream, encryptedData);
            }
            else
            {
                formatter.Serialize(stream, currentSaveData);
            }
            
            stream.Close();
            
            currentSaveData.lastSaveTime = DateTime.Now;
            
            Debug.Log($"Игра сохранена: {saveFilePath}");
            OnGameSaved?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка сохранения игры: {e.Message}");
        }
    }
    
    public void LoadGame()
    {
        try
        {
            if (!File.Exists(saveFilePath))
            {
                Debug.Log("Файл сохранения не найден. Создание нового.");
                CreateNewSave();
                return;
            }
            
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(saveFilePath, FileMode.Open);
            
            object loadedData;
            
            if (useEncryption)
            {
                string encryptedData = (string)formatter.Deserialize(stream);
                string jsonData = EncryptDecrypt(encryptedData, encryptionKey);
                loadedData = JsonUtility.FromJson<GameSaveData>(jsonData);
            }
            else
            {
                loadedData = formatter.Deserialize(stream);
            }
            
            stream.Close();
            
            currentSaveData = (GameSaveData)loadedData;
            
            // Проверка версии сохранения
            CheckSaveVersion();
            
            // Применить загруженные данные
            ApplyLoadedData();
            
            Debug.Log($"Игра загружена. Время последнего сохранения: {currentSaveData.lastSaveTime}");
            OnGameLoaded?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка загрузки игры: {e.Message}");
            CreateNewSave();
        }
    }
    
    public void CreateNewSave()
    {
        currentSaveData = new GameSaveData();
        
        // Стандартное разблокированное оружие
        currentSaveData.unlockedWeapons.Add("Pistol");
        
        // Базовая настройка
        currentSaveData.lastSaveTime = DateTime.Now;
        currentSaveData.saveVersion = 1;
        
        SaveGame();
        Debug.Log("Создано новое сохранение");
    }
    
    public void DeleteSave()
    {
        if (File.Exists(saveFilePath))
        {
            File.Delete(saveFilePath);
            CreateNewSave();
            Debug.Log("Сохранение удалено и создано новое");
        }
    }
    
    private void AutoSave()
    {
        if (autoSaveEnabled)
        {
            SaveGame();
            Debug.Log("Автосохранение выполнено");
        }
    }
    
    #endregion
    
    #region Обновление данных
    
    private void UpdateSaveData()
    {
        if (GameManager.Instance != null)
        {
            // Обновить статистику из GameManager
            currentSaveData.totalCoins = PlayerPrefs.GetInt("TotalCoins", 0) + GameManager.Instance.coinsCollected;
            currentSaveData.totalZombiesKilled = PlayerPrefs.GetInt("TotalKills", 0) + GameManager.Instance.zombiesKilled;
            currentSaveData.totalPlayTime = PlayerPrefs.GetFloat("TotalPlayTime", 0) + GameManager.Instance.survivalTime;
            currentSaveData.barrelsDestroyed = PlayerPrefs.GetInt("BarrelsDestroyed", 0) + GameManager.Instance.barrelsDestroyed;
            
            // Высший счет
            if (GameManager.Instance.zombiesKilled > currentSaveData.highScore)
            {
                currentSaveData.highScore = GameManager.Instance.zombiesKilled;
            }
        }
        
        // Обновить оружие
        if (WeaponManager.Instance != null)
        {
            currentSaveData.unlockedWeapons.Clear();
            foreach (WeaponDefinition weapon in WeaponManager.Instance.weaponDatabase)
            {
                if (weapon.isUnlocked)
                {
                    currentSaveData.unlockedWeapons.Add(weapon.type.ToString());
                }
            }
        }
        
        // Обновить навыки
        if (SkillManager.Instance != null)
        {
            currentSaveData.skillLevels.Clear();
            foreach (SkillDefinition skill in SkillManager.Instance.GetAllSkills())
            {
                currentSaveData.skillLevels[skill.id] = skill.currentLevel;
            }
        }
        
        // Обновить миссии
        if (MissionManager.Instance != null)
        {
            // Сохранить только завершенные миссии
            foreach (Mission mission in MissionManager.Instance.GetAllMissions())
            {
                if (mission.isCompleted)
                {
                    currentSaveData.completedMissions[mission.id] = true;
                    currentSaveData.missionProgress[mission.id] = mission.currentValue;
                }
            }
        }
        
        // Обновить достижения
        if (AchievementManager.Instance != null)
        {
            foreach (Achievement achievement in AchievementManager.Instance.GetAllAchievements())
            {
                if (achievement.isUnlocked)
                {
                    currentSaveData.unlockedAchievements[achievement.id] = true;
                    currentSaveData.achievementProgress[achievement.id] = achievement.currentProgress;
                }
            }
        }
    }
    
    private void ApplyLoadedData()
    {
        // Применить загруженные данные к игровым системам
        
        // Оружие
        if (WeaponManager.Instance != null)
        {
            foreach (string weaponName in currentSaveData.unlockedWeapons)
            {
                if (Enum.TryParse(weaponName, out WeaponType weaponType))
                {
                    WeaponManager.Instance.UnlockWeapon(weaponType);
                }
            }
        }
        
        // Навыки
        if (SkillManager.Instance != null)
        {
            foreach (var skillData in currentSaveData.skillLevels)
            {
                SkillDefinition skill = SkillManager.Instance.GetSkill(skillData.Key);
                if (skill != null)
                {
                    skill.currentLevel = skillData.Value;
                }
            }
        }
        
        // Миссии
        if (MissionManager.Instance != null)
        {
            foreach (var missionData in currentSaveData.completedMissions)
            {
                Mission mission = MissionManager.Instance.GetMission(missionData.Key);
                if (mission != null && missionData.Value)
                {
                    mission.isCompleted = true;
                    mission.currentValue = currentSaveData.missionProgress.ContainsKey(missionData.Key) ? 
                                          currentSaveData.missionProgress[missionData.Key] : mission.targetValue;
                }
            }
        }
        
        // Достижения
        if (AchievementManager.Instance != null)
        {
            foreach (var achievementData in currentSaveData.unlockedAchievements)
            {
                Achievement achievement = AchievementManager.Instance.GetAchievement(achievementData.Key);
                if (achievement != null && achievementData.Value)
                {
                    achievement.isUnlocked = true;
                    achievement.currentProgress = currentSaveData.achievementProgress.ContainsKey(achievementData.Key) ?
                                                 currentSaveData.achievementProgress[achievementData.Key] : achievement.requirement;
                }
            }
        }
        
        // Настройки
        ApplySettings();
    }
    
    #endregion
    
    #region Утилиты
    
    private string EncryptDecrypt(string data, string key)
    {
        // Простое XOR шифрование
        string result = "";
        
        for (int i = 0; i < data.Length; i++)
        {
            result += (char)(data[i] ^ key[i % key.Length]);
        }
        
        return result;
    }
    
    private void CheckSaveVersion()
    {
        if (currentSaveData.saveVersion < 1)
        {
            // Миграция с более старых версий
            MigrateFromVersion(currentSaveData.saveVersion);
            currentSaveData.saveVersion = 1;
        }
    }
    
    private void MigrateFromVersion(int oldVersion)
    {
        Debug.Log($"Миграция сохранения с версии {oldVersion} на версию 1");
        
        // Добавить логику миграции если нужно
    }
    
    #endregion
    
    #region Настройки
    
    public void ApplySettings()
    {
        // Применить настройки звука
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(currentSaveData.musicVolume);
            AudioManager.Instance.SetSFXVolume(currentSaveData.sfxVolume);
        }
        
        // Применить настройки графики
        QualitySettings.SetQualityLevel(currentSaveData.graphicsQuality);
        
        // Сохранить в PlayerPrefs для быстрого доступа
        PlayerPrefs.SetFloat("MusicVolume", currentSaveData.musicVolume);
        PlayerPrefs.SetFloat("SFXVolume", currentSaveData.sfxVolume);
        PlayerPrefs.SetInt("GraphicsQuality", currentSaveData.graphicsQuality);
        PlayerPrefs.SetInt("ShowTutorial", currentSaveData.showTutorial ? 1 : 0);
        PlayerPrefs.Save();
    }
    
    public void UpdateSettings(float musicVol, float sfxVol, int graphicsQual, bool showTut)
    {
        currentSaveData.musicVolume = musicVol;
        currentSaveData.sfxVolume = sfxVol;
        currentSaveData.graphicsQuality = graphicsQual;
        currentSaveData.showTutorial = showTut;
        
        SaveGame();
        ApplySettings();
    }
    
    #endregion
    
    #region Публичные методы
    
    public GameSaveData GetCurrentSaveData()
    {
        return currentSaveData;
    }
    
    public bool HasSaveFile()
    {
        return File.Exists(saveFilePath);
    }
    
    public DateTime GetLastSaveTime()
    {
        return currentSaveData.lastSaveTime;
    }
    
    public int GetTotalCoins()
    {
        return currentSaveData.totalCoins;
    }
    
    public int GetHighScore()
    {
        return currentSaveData.highScore;
    }
    
    public void AddCoins(int amount)
    {
        currentSaveData.totalCoins += amount;
        SaveGame();
    }
    
    public void SetHighScore(int score)
    {
        if (score > currentSaveData.highScore)
        {
            currentSaveData.highScore = score;
            SaveGame();
        }
    }
    
    public void UnlockWeapon(string weaponName)
    {
        if (!currentSaveData.unlockedWeapons.Contains(weaponName))
        {
            currentSaveData.unlockedWeapons.Add(weaponName);
            SaveGame();
        }
    }
    
    public void UnlockAchievement(string achievementId)
    {
        if (!currentSaveData.unlockedAchievements.ContainsKey(achievementId))
        {
            currentSaveData.unlockedAchievements[achievementId] = true;
            SaveGame();
        }
    }
    
    public void CompleteMission(string missionId)
    {
        if (!currentSaveData.completedMissions.ContainsKey(missionId))
        {
            currentSaveData.completedMissions[missionId] = true;
            SaveGame();
        }
    }
    
    #endregion
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveGame();
        }
    }
    
    private void OnApplicationQuit()
    {
        SaveGame();
    }
}

// Статический доступ к системам
public static class WeaponManager
{
    public static WeaponSystem Instance => GameObject.FindObjectOfType<WeaponSystem>();
}

public static class SkillManager
{
    public static SkillManager Instance => GameObject.FindObjectOfType<SkillManager>();
}

public static class MissionManager
{
    public static MissionManager Instance => GameObject.FindObjectOfType<MissionManager>();
}

public static class AchievementManager
{
    public static AchievementManager Instance => GameObject.FindObjectOfType<AchievementManager>();
}

public static class AudioManager
{
    public static AudioManager Instance => GameObject.FindObjectOfType<AudioManager>();
}