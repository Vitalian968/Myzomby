// Assets/0_Game/Scripts/Systems/MissionSystem/MissionManager.cs
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public enum MissionType
{
    KillZombies,
    CollectCoins,
    ReachCombo,
    SurviveTime,
    CompleteWave,
    DestroyBarrels,
    UseWeapons,
    NoDamage
}

[System.Serializable]
public class Mission
{
    public MissionType type;
    public string id;
    public string title;
    public string description;
    public int targetValue;
    public int currentValue;
    public int reward;
    public bool isCompleted;
    public bool isActive;
    
    // Для миссий с таймером
    public float timeLimit = 0f;
    public float elapsedTime = 0f;
    
    public Mission(MissionType missionType, string missionId, string missionTitle, 
                   string missionDesc, int target, int missionReward)
    {
        type = missionType;
        id = missionId;
        title = missionTitle;
        description = missionDesc;
        targetValue = target;
        currentValue = 0;
        reward = missionReward;
        isCompleted = false;
        isActive = true;
    }
    
    public void UpdateProgress(int amount)
    {
        if (!isActive || isCompleted) return;
        
        currentValue = Mathf.Min(targetValue, currentValue + amount);
        
        if (currentValue >= targetValue)
        {
            Complete();
        }
    }
    
    public void UpdateTime(float deltaTime)
    {
        if (!isActive || isCompleted || timeLimit <= 0) return;
        
        elapsedTime += deltaTime;
        currentValue = Mathf.Min(targetValue, Mathf.RoundToInt(elapsedTime));
        
        if (elapsedTime >= timeLimit)
        {
            Complete();
        }
    }
    
    public void Complete()
    {
        isCompleted = true;
        isActive = false;
        currentValue = targetValue;
        
        Debug.Log($"Миссия завершена: {title}");
    }
    
    public float GetProgress()
    {
        return (float)currentValue / targetValue;
    }
    
    public string GetProgressText()
    {
        switch (type)
        {
            case MissionType.SurviveTime:
                return $"{currentValue}/{targetValue} секунд";
            default:
                return $"{currentValue}/{targetValue}";
        }
    }
}

public class MissionManager : MonoBehaviour
{
    [Header("Настройки миссий")]
    public int activeMissionsLimit = 3;
    public float missionCheckInterval = 1f;
    
    [Header("Награды")]
    public int baseCoinReward = 25;
    public int baseExpReward = 50;
    
    [Header("Ссылки")]
    public PlayerController playerController;
    public GameManager gameManager;
    public UIManager uiManager;
    
    // База данных миссий
    private List<Mission> allMissions = new List<Mission>();
    private List<Mission> activeMissions = new List<Mission>();
    private List<Mission> completedMissions = new List<Mission>();
    
    // Таймеры
    private float checkTimer = 0f;
    
    // События
    public delegate void MissionEventHandler(Mission mission);
    public event MissionEventHandler OnMissionCompleted;
    public event MissionEventHandler OnMissionProgressUpdated;
    
    private void Awake()
    {
        InitializeMissionDatabase();
    }
    
    private void Start()
    {
        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();
        
        if (gameManager == null)
            gameManager = FindObjectOfType<GameManager>();
        
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();
        
        // Начать с генерации активных миссий
        GenerateActiveMissions();
        
        // Подписаться на события
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnGameOver += OnGameOver;
        }
    }
    
    private void Update()
    {
        if (gameManager?.gameOver == true) return;
        
        // Периодическая проверка миссий
        checkTimer += Time.deltaTime;
        if (checkTimer >= missionCheckInterval)
        {
            CheckTimeBasedMissions();
            checkTimer = 0f;
        }
        
        // Обновление миссий с таймером
        UpdateTimeBasedMissions(Time.deltaTime);
    }
    
    private void InitializeMissionDatabase()
    {
        allMissions.Clear();
        
        // === МИССИИ НА УБИЙСТВО ===
        allMissions.Add(new Mission(
            MissionType.KillZombies,
            "kill_10_zombies",
            "Новичок-охотник",
            "Убить 10 зомби",
            10, 25
        ));
        
        allMissions.Add(new Mission(
            MissionType.KillZombies,
            "kill_50_zombies", 
            "Опытный охотник",
            "Убить 50 зомби",
            50, 100
        ));
        
        allMissions.Add(new Mission(
            MissionType.KillZombies,
            "kill_100_zombies",
            "Мастер-охотник", 
            "Убить 100 зомби",
            100, 250
        ));
        
        allMissions.Add(new Mission(
            MissionType.KillZombies,
            "kill_boss_zombie",
            "Охотник на боссов",
            "Убить босс-зомби",
            1, 150
        ));
        
        // === МИССИИ НА СБОР МОНЕТ ===
        allMissions.Add(new Mission(
            MissionType.CollectCoins,
            "collect_50_coins",
            "Начинающий коллекционер",
            "Собрать 50 монет",
            50, 30
        ));
        
        allMissions.Add(new Mission(
            MissionType.CollectCoins,
            "collect_200_coins",
            "Богатый коллекционер",
            "Собрать 200 монет", 
            200, 120
        ));
        
        allMissions.Add(new Mission(
            MissionType.CollectCoins,
            "collect_500_coins",
            "Король коллекционеров",
            "Собрать 500 монет",
            500, 300
        ));
        
        // === МИССИИ НА КОМБО ===
        allMissions.Add(new Mission(
            MissionType.ReachCombo,
            "combo_5",
            "Цепная реакция",
            "Достичь комбо x5",
            5, 40
        ));
        
        allMissions.Add(new Mission(
            MissionType.ReachCombo,
            "combo_10",
            "Неудержимый",
            "Достичь комбо x10",
            10, 80
        ));
        
        allMissions.Add(new Mission(
            MissionType.ReachCombo, 
            "combo_20",
            "Бог комбо",
            "Достичь комбо x20",
            20, 150
        ));
        
        // === МИССИИ НА ВЫЖИВАНИЕ ===
        allMissions.Add(new Mission(
            MissionType.SurviveTime,
            "survive_60",
            "Выжить минуту",
            "Выжить 60 секунд",
            60, 50
        ));
        
        allMissions.Add(new Mission(
            MissionType.SurviveTime,
            "survive_300",
            "Выжить 5 минут",
            "Выжить 300 секунд",
            300, 200
        ));
        
        allMissions.Add(new Mission(
            MissionType.SurviveTime,
            "survive_600",
            "Неуязвимый",
            "Выжить 10 минут",
            600, 400
        ));
        
        // === МИССИИ НА ВОЛНЫ ===
        allMissions.Add(new Mission(
            MissionType.CompleteWave,
            "wave_5",
            "Ветеран волн",
            "Достичь 5 волны",
            5, 100
        ));
        
        allMissions.Add(new Mission(
            MissionType.CompleteWave,
            "wave_10",
            "Мастер волн",
            "Достичь 10 волны",
            10, 250
        ));
        
        allMissions.Add(new Mission(
            MissionType.CompleteWave,
            "wave_20",
            "Легенда волн",
            "Достичь 20 волны",
            20, 500
        ));
        
        // === МИССИИ НА РАЗРУШЕНИЕ ===
        allMissions.Add(new Mission(
            MissionType.DestroyBarrels,
            "destroy_10_barrels",
            "Разрушитель",
            "Уничтожить 10 бочек",
            10, 75
        ));
        
        allMissions.Add(new Mission(
            MissionType.DestroyBarrels,
            "destroy_25_barrels",
            "Вандал",
            "Уничтожить 25 бочек",
            25, 180
        ));
        
        // === МИССИИ НА ОРУЖИЕ ===
        allMissions.Add(new Mission(
            MissionType.UseWeapons,
            "use_3_weapons",
            "Разнообразие",
            "Использовать 3 вида оружия",
            3, 60
        ));
        
        allMissions.Add(new Mission(
            MissionType.UseWeapons,
            "use_6_weapons", 
            "Арсенал",
            "Использовать 6 видов оружия",
            6, 150
        ));
        
        // === МИССИИ НА БЕЗ УРОНА ===
        allMissions.Add(new Mission(
            MissionType.NoDamage,
            "no_damage_wave",
            "Неприкасаемый",
            "Пройти волну без урона",
            1, 100
        ));
        
        // Загрузить прогресс
        LoadMissionProgress();
    }
    
    private void GenerateActiveMissions()
    {
        activeMissions.Clear();
        
        // Получить незавершенные миссии
        List<Mission> availableMissions = new List<Mission>();
        foreach (Mission mission in allMissions)
        {
            if (!mission.isCompleted && !activeMissions.Contains(mission))
            {
                availableMissions.Add(mission);
            }
        }
        
        // Выбрать случайные миссии
        int missionsToSelect = Mathf.Min(activeMissionsLimit, availableMissions.Count);
        
        for (int i = 0; i < missionsToSelect; i++)
        {
            if (availableMissions.Count == 0) break;
            
            int randomIndex = UnityEngine.Random.Range(0, availableMissions.Count);
            Mission selectedMission = availableMissions[randomIndex];
            
            selectedMission.isActive = true;
            activeMissions.Add(selectedMission);
            availableMissions.RemoveAt(randomIndex);
            
            Debug.Log($"Активная миссия: {selectedMission.title}");
        }
        
        // Обновить UI
        UpdateMissionUI();
    }
    
    public void UpdateMission(MissionType type, int amount = 1)
    {
        bool anyCompleted = false;
        
        foreach (Mission mission in activeMissions)
        {
            if (mission.type == type && !mission.isCompleted)
            {
                mission.UpdateProgress(amount);
                
                // Событие обновления прогресса
                OnMissionProgressUpdated?.Invoke(mission);
                
                if (mission.isCompleted)
                {
                    CompleteMission(mission);
                    anyCompleted = true;
                }
            }
        }
        
        if (anyCompleted)
        {
            CheckAndReplaceCompletedMissions();
        }
        
        UpdateMissionUI();
    }
    
    private void CheckTimeBasedMissions()
    {
        // Проверка миссий на выживание
        UpdateMission(MissionType.SurviveTime, 1);
        
        // Проверка других периодических условий
        // (например, без урона в течение времени)
    }
    
    private void UpdateTimeBasedMissions(float deltaTime)
    {
        foreach (Mission mission in activeMissions)
        {
            if (mission.timeLimit > 0)
            {
                mission.UpdateTime(deltaTime);
            }
        }
    }
    
    private void CompleteMission(Mission mission)
    {
        // Выдать награду
        GiveReward(mission);
        
        // Добавить в завершенные
        completedMissions.Add(mission);
        activeMissions.Remove(mission);
        
        // Сохранить прогресс
        SaveMissionProgress(mission.id);
        
        // Событие
        OnMissionCompleted?.Invoke(mission);
        
        Debug.Log($"Миссия завершена: {mission.title}. Награда: {mission.reward} монет");
    }
    
    private void GiveReward(Mission mission)
    {
        if (playerController != null)
        {
            // Монеты
            playerController.AddCoin(mission.reward);
            
            // Опыт
            int expReward = Mathf.RoundToInt(mission.reward * 2f);
            playerController.AddExperience(expReward);
            
            // Эффекты
            // TODO: визуальные эффекты награды
        }
    }
    
    private void CheckAndReplaceCompletedMissions()
    {
        // Проверить, нужно ли добавить новые миссии
        if (activeMissions.Count < activeMissionsLimit)
        {
            GenerateActiveMissions();
        }
    }
    
    public bool IsMissionActive(MissionType type)
    {
        foreach (Mission mission in activeMissions)
        {
            if (mission.type == type && !mission.isCompleted)
            {
                return true;
            }
        }
        return false;
    }
    
    public Mission GetMission(string missionId)
    {
        foreach (Mission mission in allMissions)
        {
            if (mission.id == missionId)
            {
                return mission;
            }
        }
        return null;
    }
    
    public List<Mission> GetActiveMissions()
    {
        return new List<Mission>(activeMissions);
    }
    
    public List<Mission> GetCompletedMissions()
    {
        return new List<Mission>(completedMissions);
    }
    
    public int GetCompletedMissionCount()
    {
        return completedMissions.Count;
    }
    
    public float GetTotalCompletionPercentage()
    {
        if (allMissions.Count == 0) return 0f;
        
        int completed = 0;
        foreach (Mission mission in allMissions)
        {
            if (mission.isCompleted)
            {
                completed++;
            }
        }
        
        return (float)completed / allMissions.Count;
    }
    
    private void UpdateMissionUI()
    {
        if (uiManager != null)
        {
            uiManager.UpdateMissionDisplay(activeMissions);
        }
    }
    
    public void ForceCompleteMission(string missionId)
    {
        Mission mission = GetMission(missionId);
        if (mission != null && !mission.isCompleted)
        {
            mission.Complete();
            CompleteMission(mission);
        }
    }
    
    public void ResetAllMissions()
    {
        foreach (Mission mission in allMissions)
        {
            mission.currentValue = 0;
            mission.isCompleted = false;
            mission.isActive = false;
            mission.elapsedTime = 0f;
            
            PlayerPrefs.DeleteKey($"Mission_{mission.id}_Completed");
            PlayerPrefs.DeleteKey($"Mission_{mission.id}_Progress");
        }
        
        activeMissions.Clear();
        completedMissions.Clear();
        
        GenerateActiveMissions();
        
        Debug.Log("Все миссии сброшены");
    }
    
    private void LoadMissionProgress()
    {
        foreach (Mission mission in allMissions)
        {
            // Загрузить статус завершения
            int completed = PlayerPrefs.GetInt($"Mission_{mission.id}_Completed", 0);
            mission.isCompleted = completed == 1;
            
            // Загрузить прогресс
            mission.currentValue = PlayerPrefs.GetInt($"Mission_{mission.id}_Progress", 0);
            
            if (mission.isCompleted)
            {
                completedMissions.Add(mission);
                mission.currentValue = mission.targetValue;
            }
        }
        
        Debug.Log("Прогресс миссий загружен");
    }
    
    private void SaveMissionProgress(string missionId)
    {
        Mission mission = GetMission(missionId);
        if (mission != null)
        {
            PlayerPrefs.SetInt($"Mission_{mission.id}_Completed", mission.isCompleted ? 1 : 0);
            PlayerPrefs.SetInt($"Mission_{mission.id}_Progress", mission.currentValue);
            PlayerPrefs.Save();
        }
    }
    
    private void OnGameStart()
    {
        // Активировать миссии при начале игры
        GenerateActiveMissions();
    }
    
    private void OnGameOver()
    {
        // Проверить миссии на выживание
        if (gameManager != null)
        {
            UpdateMission(MissionType.SurviveTime, Mathf.RoundToInt(gameManager.survivalTime));
        }
    }
    
    // Методы для внешних систем
    public void OnZombieKilled(ZombieController zombie)
    {
        UpdateMission(MissionType.KillZombies);
        
        // Отдельная миссия на боссов
        if (zombie.zombieType == ZombieType.Boss)
        {
            UpdateMission(MissionType.KillZombies, 1); // Для миссии на босса
        }
    }
    
    public void OnCoinCollected()
    {
        UpdateMission(MissionType.CollectCoins);
    }
    
    public void OnComboReached(int combo)
    {
        // Проверить все миссии на комбо
        foreach (Mission mission in activeMissions)
        {
            if (mission.type == MissionType.ReachCombo && combo >= mission.targetValue)
            {
                mission.UpdateProgress(mission.targetValue);
            }
        }
    }
    
    public void OnWaveCompleted(int wave)
    {
        UpdateMission(MissionType.CompleteWave);
    }
    
    public void OnBarrelDestroyed()
    {
        UpdateMission(MissionType.DestroyBarrels);
    }
    
    public void OnWeaponUsed(WeaponType weaponType)
    {
        UpdateMission(MissionType.UseWeapons);
    }
    
    public void OnNoDamageWave()
    {
        UpdateMission(MissionType.NoDamage);
    }
    
    private void OnApplicationQuit()
    {
        // Сохранить прогресс всех активных миссий
        foreach (Mission mission in activeMissions)
        {
            SaveMissionProgress(mission.id);
        }
    }
}