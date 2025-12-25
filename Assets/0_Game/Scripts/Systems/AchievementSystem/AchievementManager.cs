// Assets/0_Game/Scripts/Systems/AchievementSystem/AchievementManager.cs
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public enum AchievementType
{
    KillCount,
    CoinCollection,
    SurvivalTime,
    WaveProgress,
    ComboMaster,
    WeaponMaster,
    Destruction,
    Special,
    Secret
}

[System.Serializable]
public class Achievement
{
    public string id;
    public string title;
    public string description;
    public AchievementType type;
    public int requirement;
    public int currentProgress;
    public bool isUnlocked;
    public bool isHidden;
    public DateTime unlockDate;
    public Sprite icon;
    public Color color = Color.white;
    
    // Награды
    public int coinReward;
    public string specialReward; // например, разблокировка скина
    
    public Achievement(string achievementId, string achievementTitle, string achievementDesc,
                      AchievementType achievementType, int requiredValue, bool hidden = false)
    {
        id = achievementId;
        title = achievementTitle;
        description = achievementDesc;
        type = achievementType;
        requirement = requiredValue;
        currentProgress = 0;
        isUnlocked = false;
        isHidden = hidden;
        coinReward = CalculateReward(requiredValue);
    }
    
    private int CalculateReward(int requirement)
    {
        // Награда зависит от сложности достижения
        return Mathf.RoundToInt(requirement * 0.5f) + 50;
    }
    
    public void UpdateProgress(int amount)
    {
        if (isUnlocked) return;
        
        currentProgress = Mathf.Min(requirement, currentProgress + amount);
        
        if (currentProgress >= requirement)
        {
            Unlock();
        }
    }
    
    public void Unlock()
    {
        isUnlocked = true;
        currentProgress = requirement;
        unlockDate = DateTime.Now;
        
        Debug.Log($"Достижение разблокировано: {title}");
    }
    
    public float GetProgress()
    {
        return (float)currentProgress / requirement;
    }
    
    public string GetProgressText()
    {
        return $"{currentProgress}/{requirement}";
    }
    
    public bool IsSecret()
    {
        return isHidden && !isUnlocked;
    }
}

public class AchievementManager : MonoBehaviour
{
    [Header("Настройки")]
    public bool showNotifications = true;
    public float notificationDuration = 3f;
    
    [Header("Ссылки")]
    public PlayerController playerController;
    public GameManager gameManager;
    public UIManager uiManager;
    
    // База данных достижений
    private Dictionary<string, Achievement> achievements = new Dictionary<string, Achievement>();
    private List<Achievement> unlockedAchievements = new List<Achievement>();
    private List<Achievement> lockedAchievements = new List<Achievement>();
    
    // Очередь уведомлений
    private Queue<Achievement> notificationQueue = new Queue<Achievement>();
    private bool isShowingNotification = false;
    
    // Статистика
    private int totalAchievements = 0;
    private int unlockedCount = 0;
    
    // События
    public delegate void AchievementEventHandler(Achievement achievement);
    public event AchievementEventHandler OnAchievementUnlocked;
    public event AchievementEventHandler OnAchievementProgressUpdated;
    
    private void Awake()
    {
        InitializeAchievements();
        LoadAchievementProgress();
    }
    
    private void Start()
    {
        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();
        
        if (gameManager == null)
            gameManager = FindObjectOfType<GameManager>();
        
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();
        
        // Подписаться на события игры
        SubscribeToGameEvents();
    }
    
    private void Update()
    {
        // Обработка очереди уведомлений
        if (showNotifications && notificationQueue.Count > 0 && !isShowingNotification)
        {
            StartCoroutine(ShowAchievementNotification(notificationQueue.Dequeue()));
        }
    }
    
    private void InitializeAchievements()
    {
        achievements.Clear();
        
        // === ДОСТИЖЕНИЯ НА УБИЙСТВА ===
        AddAchievement(new Achievement(
            "first_blood",
            "Первый кровь",
            "Убить первого зомби",
            AchievementType.KillCount,
            1
        ));
        
        AddAchievement(new Achievement(
            "zombie_slayer",
            "Убийца зомби",
            "Убить 100 зомби",
            AchievementType.KillCount,
            100
        ));
        
        AddAchievement(new Achievement(
            "zombie_genocide",
            "Геноцид зомби",
            "Убить 1000 зомби",
            AchievementType.KillCount,
            1000
        ));
        
        AddAchievement(new Achievement(
            "boss_slayer",
            "Охотник на боссов",
            "Убить 10 босс-зомби",
            AchievementType.KillCount,
            10
        ));
        
        // === ДОСТИЖЕНИЯ НА МОНЕТЫ ===
        AddAchievement(new Achievement(
            "first_coin",
            "Первая монета",
            "Собрать первую монету",
            AchievementType.CoinCollection,
            1
        ));
        
        AddAchievement(new Achievement(
            "coin_collector",
            "Коллекционер монет",
            "Собрать 500 монет",
            AchievementType.CoinCollection,
            500
        ));
        
        AddAchievement(new Achievement(
            "rich_master",
            "Богатый мастер",
            "Собрать 5000 монет",
            AchievementType.CoinCollection,
            5000
        ));
        
        // === ДОСТИЖЕНИЯ НА ВЫЖИВАНИЕ ===
        AddAchievement(new Achievement(
            "survivor",
            "Выживший",
            "Выжить 5 минут",
            AchievementType.SurvivalTime,
            300 // 5 минут в секундах
        ));
        
        AddAchievement(new Achievement(
            "immortal",
            "Бессмертный",
            "Выжить 30 минут",
            AchievementType.SurvivalTime,
            1800 // 30 минут
        ));
        
        AddAchievement(new Achievement(
            "untouchable",
            "Неприкасаемый",
            "Пройти волну без получения урона",
            AchievementType.SurvivalTime,
            1,
            true // Секретное
        ));
        
        // === ДОСТИЖЕНИЯ НА ВОЛНЫ ===
        AddAchievement(new Achievement(
            "wave_master",
            "Мастер волн",
            "Достичь 10 волны",
            AchievementType.WaveProgress,
            10
        ));
        
        AddAchievement(new Achievement(
            "wave_legend",
            "Легенда волн",
            "Достичь 25 волны",
            AchievementType.WaveProgress,
            25
        ));
        
        AddAchievement(new Achievement(
            "apocalypse_survivor",
            "Выживший апокалипсиса",
            "Достичь 50 волны",
            AchievementType.WaveProgress,
            50
        ));
        
        // === ДОСТИЖЕНИЯ НА КОМБО ===
        AddAchievement(new Achievement(
            "combo_beginner",
            "Начинающий комбинатор",
            "Достичь комбо x10",
            AchievementType.ComboMaster,
            10
        ));
        
        AddAchievement(new Achievement(
            "combo_master",
            "Мастер комбо",
            "Достичь комбо x25",
            AchievementType.ComboMaster,
            25
        ));
        
        AddAchievement(new Achievement(
            "combo_god",
            "Бог комбо",
            "Достичь комбо x50",
            AchievementType.ComboMaster,
            50
        ));
        
        // === ДОСТИЖЕНИЯ НА ОРУЖИЕ ===
        AddAchievement(new Achievement(
            "weapon_collector",
            "Коллекционер оружия",
            "Разблокировать 5 видов оружия",
            AchievementType.WeaponMaster,
            5
        ));
        
        AddAchievement(new Achievement(
            "arsenal_master",
            "Мастер арсенала",
            "Разблокировать все виды оружия",
            AchievementType.WeaponMaster,
            20,
            true // Секретное
        ));
        
        AddAchievement(new Achievement(
            "versatile_fighter",
            "Разносторонний боец",
            "Использовать 10 разных видов оружия",
            AchievementType.WeaponMaster,
            10
        ));
        
        // === ДОСТИЖЕНИЯ НА РАЗРУШЕНИЕ ===
        AddAchievement(new Achievement(
            "destroyer",
            "Разрушитель",
            "Уничтожить 50 бочек",
            AchievementType.Destruction,
            50
        ));
        
        AddAchievement(new Achievement(
            "demolition_expert",
            "Эксперт по разрушениям",
            "Уничтожить 200 бочек",
            AchievementType.Destruction,
            200
        ));
        
        // === СПЕЦИАЛЬНЫЕ ДОСТИЖЕНИЯ ===
        AddAchievement(new Achievement(
            "speedrunner",
            "Спидранер",
            "Пройти 10 волну менее чем за 10 минут",
            AchievementType.Special,
            1,
            true
        ));
        
        AddAchievement(new Achievement(
            "pacifist",
            "Пацифист",
            "Пройти волну не убив ни одного зомби",
            AchievementType.Special,
            1,
            true
        ));
        
        AddAchievement(new Achievement(
            "bullet_hell",
            "Ад пуль",
            "Выпустить 1000 пуль за одну волну",
            AchievementType.Special,
            1000,
            true
        ));
        
        AddAchievement(new Achievement(
            "environmentalist",
            "Эколог",
            "Не разрушить ни одной бочки за всю игру",
            AchievementType.Special,
            1,
            true
        ));
        
        AddAchievement(new Achievement(
            "perfectionist",
            "Перфекционист",
            "Завершить все миссии в игре",
            AchievementType.Special,
            1,
            true
        ));
        
        // Обновить статистику
        totalAchievements = achievements.Count;
        UpdateAchievementLists();
    }
    
    private void AddAchievement(Achievement achievement)
    {
        achievements[achievement.id] = achievement;
    }
    
    private void SubscribeToGameEvents()
    {
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnGameOver += OnGameOver;
            gameManager.OnWaveComplete += OnWaveComplete;
        }
        
        if (playerController != null)
        {
            playerController.OnPlayerDamaged += OnPlayerDamaged;
            playerController.OnCoinCollected += OnCoinCollected;
        }
    }
    
    public void UpdateAchievement(string achievementId, int amount = 1)
    {
        if (!achievements.ContainsKey(achievementId)) return;
        
        Achievement achievement = achievements[achievementId];
        
        if (achievement.isUnlocked) return;
        
        int oldProgress = achievement.currentProgress;
        achievement.UpdateProgress(amount);
        
        // Событие обновления прогресса
        if (achievement.currentProgress != oldProgress)
        {
            OnAchievementProgressUpdated?.Invoke(achievement);
        }
        
        // Если достижение разблокировано
        if (achievement.isUnlocked && !unlockedAchievements.Contains(achievement))
        {
            unlockedAchievements.Add(achievement);
            lockedAchievements.Remove(achievement);
            unlockedCount++;
            
            // Выдать награду
            GiveAchievementReward(achievement);
            
            // Добавить в очередь уведомлений
            if (showNotifications)
            {
                notificationQueue.Enqueue(achievement);
            }
            
            // Событие
            OnAchievementUnlocked?.Invoke(achievement);
            
            // Сохранить
            SaveAchievementProgress(achievement.id);
            
            // Обновить UI
            UpdateAchievementUI();
        }
    }
    
    private void GiveAchievementReward(Achievement achievement)
    {
        if (playerController != null)
        {
            // Монеты
            if (achievement.coinReward > 0)
            {
                playerController.AddCoin(achievement.coinReward);
                Debug.Log($"Награда за достижение: {achievement.coinReward} монет");
            }
            
            // Специальные награды
            if (!string.IsNullOrEmpty(achievement.specialReward))
            {
                ApplySpecialReward(achievement.specialReward);
            }
        }
    }
    
    private void ApplySpecialReward(string reward)
    {
        // Обработка специальных наград
        switch (reward)
        {
            case "unlock_skin":
                // TODO: разблокировать скин
                break;
            case "unlock_weapon":
                // TODO: разблокировать оружие
                break;
            case "unlock_ability":
                // TODO: разблокировать способность
                break;
        }
    }
    
    public void CheckAllAchievements()
    {
        // Проверить все достижения на основе текущей статистики игры
        if (gameManager == null) return;
        
        // Убийства
        UpdateAchievement("first_blood", gameManager.zombiesKilled > 0 ? 1 : 0);
        UpdateAchievement("zombie_slayer", gameManager.zombiesKilled);
        UpdateAchievement("zombie_genocide", gameManager.zombiesKilled);
        
        // Волны
        UpdateAchievement("wave_master", gameManager.currentWave);
        UpdateAchievement("wave_legend", gameManager.currentWave);
        
        // Время выживания
        UpdateAchievement("survivor", Mathf.RoundToInt(gameManager.survivalTime));
        
        // Комбо
        UpdateAchievement("combo_beginner", gameManager.maxCombo);
        UpdateAchievement("combo_master", gameManager.maxCombo);
        
        // Монеты
        // (через события OnCoinCollected)
        
        // Оружие
        if (playerController != null)
        {
            // TODO: проверка оружия
        }
    }
    
    private void UpdateAchievementLists()
    {
        unlockedAchievements.Clear();
        lockedAchievements.Clear();
        
        foreach (Achievement achievement in achievements.Values)
        {
            if (achievement.isUnlocked)
            {
                unlockedAchievements.Add(achievement);
            }
            else
            {
                lockedAchievements.Add(achievement);
            }
        }
        
        unlockedCount = unlockedAchievements.Count;
    }
    
    private void UpdateAchievementUI()
    {
        if (uiManager != null)
        {
            uiManager.UpdateAchievementDisplay(this);
        }
    }
    
    private IEnumerator ShowAchievementNotification(Achievement achievement)
    {
        if (achievement == null) yield break;
        
        isShowingNotification = true;
        
        // Показать уведомление через UI
        if (uiManager != null)
        {
            uiManager.ShowAchievementNotification(achievement);
        }
        
        // Звук разблокировки
        // TODO: AudioManager.PlaySound("achievement_unlock");
        
        yield return new WaitForSeconds(notificationDuration);
        
        // Скрыть уведомление
        if (uiManager != null)
        {
            uiManager.HideAchievementNotification();
        }
        
        isShowingNotification = false;
    }
    
    // Методы для событий игры
    private void OnGameStart()
    {
        // Сбросить прогресс временных достижений
        // (те, что проверяются за одну сессию)
    }
    
    private void OnGameOver()
    {
        // Проверить достижения на конец игры
        CheckAllAchievements();
        
        // Сохранить прогресс
        SaveAllAchievements();
    }
    
    private void OnWaveComplete()
    {
        // Проверить достижения на волны
        UpdateAchievement("wave_master", gameManager.currentWave);
        UpdateAchievement("wave_legend", gameManager.currentWave);
        
        // Секретное: пройти волну без урона
        if (playerController != null && playerController.playerStats != null)
        {
            // TODO: проверка получения урона на волне
        }
    }
    
    private void OnPlayerDamaged()
    {
        // Сбросить прогресс достижения "Неприкасаемый" для текущей волны
    }
    
    private void OnCoinCollected()
    {
        UpdateAchievement("first_coin", 1);
        UpdateAchievement("coin_collector", 1);
        UpdateAchievement("rich_master", 1);
    }
    
    // Публичные методы
    public Achievement GetAchievement(string achievementId)
    {
        if (achievements.ContainsKey(achievementId))
            return achievements[achievementId];
        return null;
    }
    
    public List<Achievement> GetUnlockedAchievements()
    {
        return new List<Achievement>(unlockedAchievements);
    }
    
    public List<Achievement> GetLockedAchievements()
    {
        return new List<Achievement>(lockedAchievements);
    }
    
    public List<Achievement> GetAllAchievements()
    {
        return new List<Achievement>(achievements.Values);
    }
    
    public List<Achievement> GetAchievementsByType(AchievementType type)
    {
        return achievements.Values.Where(a => a.type == type).ToList();
    }
    
    public int GetUnlockedCount()
    {
        return unlockedCount;
    }
    
    public int GetTotalCount()
    {
        return totalAchievements;
    }
    
    public float GetCompletionPercentage()
    {
        if (totalAchievements == 0) return 0f;
        return (float)unlockedCount / totalAchievements * 100f;
    }
    
    public int GetTotalCoinRewards()
    {
        int total = 0;
        foreach (Achievement achievement in unlockedAchievements)
        {
            total += achievement.coinReward;
        }
        return total;
    }
    
    public void UnlockAllAchievements()
    {
        foreach (Achievement achievement in achievements.Values)
        {
            if (!achievement.isUnlocked)
            {
                achievement.Unlock();
                unlockedAchievements.Add(achievement);
                lockedAchievements.Remove(achievement);
                
                GiveAchievementReward(achievement);
            }
        }
        
        unlockedCount = unlockedAchievements.Count;
        SaveAllAchievements();
        UpdateAchievementUI();
        
        Debug.Log("Все достижения разблокированы (читер!)");
    }
    
    public void ResetAllAchievements()
    {
        foreach (Achievement achievement in achievements.Values)
        {
            achievement.currentProgress = 0;
            achievement.isUnlocked = false;
            
            PlayerPrefs.DeleteKey($"Achievement_{achievement.id}_Unlocked");
            PlayerPrefs.DeleteKey($"Achievement_{achievement.id}_Progress");
        }
        
        UpdateAchievementLists();
        SaveAllAchievements();
        
        Debug.Log("Все достижения сброшены");
    }
    
    private void LoadAchievementProgress()
    {
        foreach (Achievement achievement in achievements.Values)
        {
            // Загрузить статус
            int unlocked = PlayerPrefs.GetInt($"Achievement_{achievement.id}_Unlocked", 0);
            achievement.isUnlocked = unlocked == 1;
            
            // Загрузить прогресс
            achievement.currentProgress = PlayerPrefs.GetInt($"Achievement_{achievement.id}_Progress", 0);
            
            if (achievement.isUnlocked)
            {
                unlockedAchievements.Add(achievement);
                achievement.currentProgress = achievement.requirement;
            }
            else
            {
                lockedAchievements.Add(achievement);
            }
        }
        
        unlockedCount = unlockedAchievements.Count;
        
        Debug.Log($"Загружены достижения: {unlockedCount}/{totalAchievements} разблокировано");
    }
    
    private void SaveAchievementProgress(string achievementId)
    {
        if (!achievements.ContainsKey(achievementId)) return;
        
        Achievement achievement = achievements[achievementId];
        
        PlayerPrefs.SetInt($"Achievement_{achievement.id}_Unlocked", achievement.isUnlocked ? 1 : 0);
        PlayerPrefs.SetInt($"Achievement_{achievement.id}_Progress", achievement.currentProgress);
        PlayerPrefs.Save();
    }
    
    private void SaveAllAchievements()
    {
        foreach (Achievement achievement in achievements.Values)
        {
            SaveAchievementProgress(achievement.id);
        }
        
        Debug.Log("Все достижения сохранены");
    }
    
    private void OnApplicationQuit()
    {
        SaveAllAchievements();
    }
}