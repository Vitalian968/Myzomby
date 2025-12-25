// Assets/0_Game/Scripts/UI/UIManager.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    
    [Header("Основные панели")]
    public GameObject mainMenuPanel;
    public GameObject gamePanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject shopPanel;
    public GameObject skillsPanel;
    public GameObject missionsPanel;
    public GameObject achievementsPanel;
    public GameObject optionsPanel;
    
    [Header("Игровые UI элементы")]
    // Статистика игрока
    public Text healthText;
    public Slider healthSlider;
    public Text levelText;
    public Text expText;
    public Slider expSlider;
    public Text coinsText;
    public Text waveText;
    public Text killsText;
    public Text timeText;
    public Text comboText;
    public Text ammoText;
    
    // Оружие
    public Text weaponNameText;
    public Image weaponIcon;
    public GameObject weaponPanel;
    public GameObject[] weaponSlots;
    
    // Миссии
    public Transform missionListContent;
    public GameObject missionItemPrefab;
    
    // Достижения
    public Transform achievementListContent;
    public GameObject achievementItemPrefab;
    
    // Уведомления
    public GameObject notificationPanel;
    public Text notificationText;
    public float notificationDuration = 2f;
    
    [Header("Панель умений")]
    public Transform skillTreeContent;
    public GameObject skillNodePrefab;
    public Text skillPointsText;
    
    [Header("Магазин")]
    public Transform shopContent;
    public GameObject shopItemPrefab;
    public Text playerCoinsText;
    
    [Header("Панель конца игры")]
    public Text gameOverTitle;
    public Text gameOverStats;
    public Text gameOverTime;
    public Text gameOverKills;
    public Text gameOverCoins;
    public Text gameOverWave;
    public Text gameOverCombo;
    
    [Header("Кнопки")]
    public Button resumeButton;
    public Button restartButton;
    public Button menuButton;
    public Button quitButton;
    
    [Header("Эффекты")]
    public Animator screenEffects;
    public ParticleSystem uiParticles;
    public AudioSource uiAudioSource;
    
    // Ссылки
    private GameManager gameManager;
    private PlayerController playerController;
    private WeaponManager weaponManager;
    private SkillManager skillManager;
    private MissionManager missionManager;
    private AchievementManager achievementManager;
    
    // Приватные переменные
    private Dictionary<string, GameObject> activePanels = new Dictionary<string, GameObject>();
    private Queue<string> notificationQueue = new Queue<string>();
    private Coroutine notificationCoroutine;
    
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
        
        InitializeUI();
    }
    
    private void Start()
    {
        FindReferences();
        ShowMainMenu();
    }
    
    private void Update()
    {
        if (gameManager != null && gameManager.gameOver == false)
        {
            UpdateGameUI();
        }
        
        // Горячие клавиши
        HandleHotkeys();
    }
    
    private void InitializeUI()
    {
        // Собрать все панели в словарь
        AddPanel("MainMenu", mainMenuPanel);
        AddPanel("Game", gamePanel);
        AddPanel("Pause", pausePanel);
        AddPanel("GameOver", gameOverPanel);
        AddPanel("Shop", shopPanel);
        AddPanel("Skills", skillsPanel);
        AddPanel("Missions", missionsPanel);
        AddPanel("Achievements", achievementsPanel);
        AddPanel("Options", optionsPanel);
        
        // Настроить кнопки
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);
        
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);
        
        if (menuButton != null)
            menuButton.onClick.AddListener(ReturnToMenu);
        
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
        
        // Скрыть все панели
        HideAllPanels();
    }
    
    private void FindReferences()
    {
        gameManager = FindObjectOfType<GameManager>();
        playerController = FindObjectOfType<PlayerController>();
        weaponManager = FindObjectOfType<WeaponManager>();
        skillManager = FindObjectOfType<SkillManager>();
        missionManager = FindObjectOfType<MissionManager>();
        achievementManager = FindObjectOfType<AchievementManager>();
        
        // Подписаться на события
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnGameOver += OnGameOver;
            gameManager.OnWaveComplete += OnWaveComplete;
        }
        
        if (playerController != null)
        {
            playerController.OnPlayerDamaged += OnPlayerDamaged;
            playerController.OnPlayerHealed += OnPlayerHealed;
            playerController.OnPlayerLevelUp += OnPlayerLevelUp;
            playerController.OnCoinCollected += OnCoinCollected;
        }
        
        if (missionManager != null)
        {
            missionManager.OnMissionCompleted += OnMissionCompleted;
        }
        
        if (achievementManager != null)
        {
            achievementManager.OnAchievementUnlocked += OnAchievementUnlocked;
        }
    }
    
    private void AddPanel(string name, GameObject panel)
    {
        if (panel != null)
        {
            activePanels[name] = panel;
        }
    }
    
    private void HideAllPanels()
    {
        foreach (GameObject panel in activePanels.Values)
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }
    }
    
    public void ShowPanel(string panelName)
    {
        if (activePanels.ContainsKey(panelName))
        {
            HideAllPanels();
            activePanels[panelName].SetActive(true);
            
            // Обновить данные панели
            switch (panelName)
            {
                case "Shop":
                    UpdateShopUI();
                    break;
                case "Skills":
                    UpdateSkillsUI();
                    break;
                case "Missions":
                    UpdateMissionsUI();
                    break;
                case "Achievements":
                    UpdateAchievementsUI();
                    break;
            }
        }
    }
    
    #region Основные экраны
    
    public void ShowMainMenu()
    {
        ShowPanel("MainMenu");
        PlayUISound("menu_open");
    }
    
    public void ShowGameUI()
    {
        ShowPanel("Game");
    }
    
    public void ShowPauseMenu()
    {
        ShowPanel("Pause");
        PlayUISound("pause");
    }
    
    public void ShowGameOverScreen()
    {
        ShowPanel("GameOver");
        UpdateGameOverStats();
        PlayUISound("game_over");
    }
    
    public void ShowShop()
    {
        ShowPanel("Shop");
    }
    
    public void ShowSkills()
    {
        ShowPanel("Skills");
    }
    
    public void ShowMissions()
    {
        ShowPanel("Missions");
    }
    
    public void ShowAchievements()
    {
        ShowPanel("Achievements");
    }
    
    public void ShowOptions()
    {
        ShowPanel("Options");
    }
    
    public void HidePauseMenu()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }
    
    #endregion
    
    #region Обновление игрового UI
    
    private void UpdateGameUI()
    {
        if (playerController != null && playerController.playerStats != null)
        {
            UpdatePlayerStats();
        }
        
        if (weaponManager != null)
        {
            UpdateWeaponDisplay();
        }
        
        if (gameManager != null)
        {
            UpdateGameStats();
        }
    }
    
    public void UpdatePlayerStats()
    {
        if (playerController == null || playerController.playerStats == null) return;
        
        PlayerStats stats = playerController.playerStats;
        
        // Здоровье
        if (healthText != null)
            healthText.text = $"{stats.currentHealth}/{stats.maxHealth}";
        
        if (healthSlider != null)
        {
            healthSlider.maxValue = stats.maxHealth;
            healthSlider.value = stats.currentHealth;
        }
        
        // Уровень и опыт
        if (levelText != null)
            levelText.text = $"Ур. {stats.level}";
        
        if (expText != null)
            expText.text = $"{stats.experience}/{stats.experienceToNextLevel}";
        
        if (expSlider != null)
        {
            expSlider.maxValue = stats.experienceToNextLevel;
            expSlider.value = stats.experience;
        }
        
        // Монеты
        if (coinsText != null)
            coinsText.text = stats.coins.ToString();
        
        // Комбо
        if (comboText != null)
        {
            if (stats.comboCounter > 0)
            {
                comboText.text = $"x{stats.comboCounter}";
                comboText.color = Color.Lerp(Color.yellow, Color.red, stats.comboCounter / 20f);
            }
            else
            {
                comboText.text = "";
            }
        }
    }
    
    public void UpdateWeaponDisplay(WeaponType weaponType = WeaponType.Pistol)
    {
        if (weaponManager == null) return;
        
        WeaponDefinition weapon = weaponManager.GetWeaponDefinition(weaponType);
        
        if (weaponNameText != null && weapon != null)
            weaponNameText.text = weapon.displayName;
        
        if (weaponIcon != null && weapon != null && weapon.weaponIcon != null)
        {
            weaponIcon.sprite = weapon.weaponIcon;
        }
        
        if (ammoText != null && weaponManager != null)
        {
            ammoText.text = $"{weaponManager.currentAmmo}";
        }
    }
    
    public void UpdateGameStats()
    {
        if (gameManager == null) return;
        
        if (waveText != null)
            waveText.text = $"Волна: {gameManager.currentWave}";
        
        if (killsText != null)
            killsText.text = $"Убито: {gameManager.zombiesKilled}";
        
        if (timeText != null)
        {
            int minutes = Mathf.FloorToInt(gameManager.survivalTime / 60);
            int seconds = Mathf.FloorToInt(gameManager.survivalTime % 60);
            timeText.text = $"{minutes:00}:{seconds:00}";
        }
    }
    
    public void UpdateCombo(int combo)
    {
        if (comboText != null)
        {
            if (combo > 0)
            {
                comboText.text = $"x{combo}";
                comboText.gameObject.SetActive(true);
                
                // Анимация
                if (combo % 5 == 0)
                {
                    ShowNotification($"Комбо x{combo}!");
                    PlayUISound("combo");
                }
            }
            else
            {
                comboText.gameObject.SetActive(false);
            }
        }
    }
    
    public void UpdateExperience(int currentExp, int requiredExp)
    {
        if (expSlider != null)
        {
            expSlider.maxValue = requiredExp;
            expSlider.value = currentExp;
        }
        
        if (expText != null)
        {
            expText.text = $"{currentExp}/{requiredExp}";
        }
    }
    
    public void UpdateLevel(int level)
    {
        if (levelText != null)
        {
            levelText.text = $"Ур. {level}";
        }
        
        ShowNotification($"Уровень {level}!");
        PlayUISound("level_up");
    }
    
    public void UpdateCoins(int coins)
    {
        if (coinsText != null)
        {
            coinsText.text = coins.ToString();
        }
        
        // Обновить во всех панелях где есть монеты
        if (playerCoinsText != null)
        {
            playerCoinsText.text = coins.ToString();
        }
    }
    
    public void UpdateWave(int wave)
    {
        if (waveText != null)
        {
            waveText.text = $"Волна: {wave}";
        }
        
        ShowNotification($"Волна {wave}!");
        PlayUISound("wave_complete");
    }
    
    public void UpdateKills(int kills)
    {
        if (killsText != null)
        {
            killsText.text = $"Убито: {kills}";
        }
    }
    
    #endregion
    
    #region Специализированные UI
    
    public void UpdateShopUI()
    {
        if (shopContent == null || shopItemPrefab == null || weaponManager == null) return;
        
        // Очистить контейнер
        foreach (Transform child in shopContent)
        {
            Destroy(child.gameObject);
        }
        
        // Создать элементы магазина
        List<WeaponType> unlockedWeapons = weaponManager.GetUnlockedWeapons();
        
        foreach (WeaponDefinition weapon in weaponManager.weaponDatabase)
        {
            GameObject itemObj = Instantiate(shopItemPrefab, shopContent);
            ShopItemUI shopItem = itemObj.GetComponent<ShopItemUI>();
            
            if (shopItem != null)
            {
                bool isUnlocked = unlockedWeapons.Contains(weapon.type);
                shopItem.Initialize(weapon, isUnlocked, playerController);
            }
        }
        
        // Обновить монеты игрока
        if (playerCoinsText != null && playerController != null)
        {
            playerCoinsText.text = playerController.playerStats.coins.ToString();
        }
    }
    
    public void UpdateSkillsUI()
    {
        if (skillTreeContent == null || skillNodePrefab == null || skillManager == null) return;
        
        // Очистить контейнер
        foreach (Transform child in skillTreeContent)
        {
            Destroy(child.gameObject);
        }
        
        // Создать узлы навыков
        foreach (SkillDefinition skill in skillManager.GetAllSkills())
        {
            GameObject nodeObj = Instantiate(skillNodePrefab, skillTreeContent);
            SkillNodeUI skillNode = nodeObj.GetComponent<SkillNodeUI>();
            
            if (skillNode != null)
            {
                skillNode.Initialize(skill, skillManager);
            }
        }
        
        // Обновить очки навыков
        if (skillPointsText != null && playerController != null)
        {
            // TODO: система очков навыков
            skillPointsText.text = $"Очки: {playerController.playerStats.coins}";
        }
    }
    
    public void UpdateMissionsUI()
    {
        if (missionListContent == null || missionItemPrefab == null || missionManager == null) return;
        
        // Очистить контейнер
        foreach (Transform child in missionListContent)
        {
            Destroy(child.gameObject);
        }
        
        // Создать элементы миссий
        List<Mission> activeMissions = missionManager.GetActiveMissions();
        
        foreach (Mission mission in activeMissions)
        {
            GameObject itemObj = Instantiate(missionItemPrefab, missionListContent);
            MissionItemUI missionItem = itemObj.GetComponent<MissionItemUI>();
            
            if (missionItem != null)
            {
                missionItem.Initialize(mission);
            }
        }
    }
    
    public void UpdateAchievementsUI()
    {
        if (achievementListContent == null || achievementItemPrefab == null || achievementManager == null) return;
        
        // Очистить контейнер
        foreach (Transform child in achievementListContent)
        {
            Destroy(child.gameObject);
        }
        
        // Создать элементы достижений
        List<Achievement> achievements = achievementManager.GetAllAchievements();
        
        foreach (Achievement achievement in achievements)
        {
            GameObject itemObj = Instantiate(achievementItemPrefab, achievementListContent);
            AchievementItemUI achievementItem = itemObj.GetComponent<AchievementItemUI>();
            
            if (achievementItem != null)
            {
                achievementItem.Initialize(achievement);
            }
        }
    }
    
    public void UpdateMissionDisplay(List<Mission> missions)
    {
        // Метод для вызова из MissionManager
        // (можно оптимизировать вместо полного пересоздания)
        UpdateMissionsUI();
    }
    
    public void UpdateAchievementDisplay(AchievementManager manager)
    {
        // Метод для вызова из AchievementManager
        achievementManager = manager;
        UpdateAchievementsUI();
    }
    
    public void UpdateSkillDisplay(SkillDefinition skill)
    {
        // Обновить конкретный навык в UI
        // TODO: найти и обновить существующий узел
    }
    
    #endregion
    
    #region Уведомления и эффекты
    
    public void ShowNotification(string message)
    {
        if (notificationPanel == null || notificationText == null) return;
        
        notificationQueue.Enqueue(message);
        
        if (notificationCoroutine == null)
        {
            notificationCoroutine = StartCoroutine(ShowNotificationsCoroutine());
        }
    }
    
    public void ShowWaveMessage(string message)
    {
        ShowNotification(message);
        
        // Дополнительные эффекты для волн
        if (screenEffects != null)
        {
            screenEffects.Play("WaveStart");
        }
    }
    
    private IEnumerator ShowNotificationsCoroutine()
    {
        while (notificationQueue.Count > 0)
        {
            string message = notificationQueue.Dequeue();
            
            notificationPanel.SetActive(true);
            notificationText.text = message;
            
            // Анимация появления
            notificationPanel.GetComponent<Animator>()?.Play("NotificationShow");
            
            yield return new WaitForSeconds(notificationDuration);
            
            // Анимация исчезновения
            notificationPanel.GetComponent<Animator>()?.Play("NotificationHide");
            yield return new WaitForSeconds(0.5f);
            
            notificationPanel.SetActive(false);
        }
        
        notificationCoroutine = null;
    }
    
    public void ShowAchievementNotification(Achievement achievement)
    {
        string message = $"ДОСТИЖЕНИЕ: {achievement.title}\n{achievement.description}";
        ShowNotification(message);
        
        // Специальные эффекты для достижений
        if (uiParticles != null)
        {
            uiParticles.startColor = achievement.color;
            uiParticles.Play();
        }
        
        PlayUISound("achievement");
    }
    
    public void HideAchievementNotification()
    {
        // Вызывается из AchievementUI
        // TODO: скрыть уведомление
    }
    
    public void PlayUISound(string soundName)
    {
        if (uiAudioSource == null) return;
        
        // TODO: загрузить звук из ресурсов
        // AudioClip clip = Resources.Load<AudioClip>($"UI/{soundName}");
        // if (clip != null) uiAudioSource.PlayOneShot(clip);
    }
    
    public void ShowDamageEffect()
    {
        if (screenEffects != null)
        {
            screenEffects.Play("Damage");
        }
    }
    
    public void ShowHealEffect()
    {
        if (screenEffects != null)
        {
            screenEffects.Play("Heal");
        }
    }
    
    #endregion
    
    #region Панель конца игры
    
    private void UpdateGameOverStats()
    {
        if (gameManager == null) return;
        
        if (gameOverTitle != null)
        {
            gameOverTitle.text = gameManager.zombiesKilled > 100 ? "ВЕЛИКОЛЕПНО!" : "ИГРА ОКОНЧЕНА";
        }
        
        if (gameOverTime != null)
        {
            int minutes = Mathf.FloorToInt(gameManager.survivalTime / 60);
            int seconds = Mathf.FloorToInt(gameManager.survivalTime % 60);
            gameOverTime.text = $"Время: {minutes:00}:{seconds:00}";
        }
        
        if (gameOverKills != null)
            gameOverKills.text = $"Убито: {gameManager.zombiesKilled}";
        
        if (gameOverCoins != null)
            gameOverCoins.text = $"Монет: {gameManager.coinsCollected}";
        
        if (gameOverWave != null)
            gameOverWave.text = $"Волна: {gameManager.currentWave}";
        
        if (gameOverCombo != null)
            gameOverCombo.text = $"Макс. комбо: x{gameManager.maxCombo}";
        
        if (gameOverStats != null)
        {
            int score = CalculateScore();
            gameOverStats.text = $"ОЧКИ: {score}";
            
            // Сохранить рекорд
            int highScore = PlayerPrefs.GetInt("HighScore", 0);
            if (score > highScore)
            {
                gameOverStats.text += "\nНОВЫЙ РЕКОРД!";
                PlayerPrefs.SetInt("HighScore", score);
                PlayerPrefs.Save();
            }
        }
    }
    
    private int CalculateScore()
    {
        if (gameManager == null) return 0;
        
        int score = 0;
        score += gameManager.zombiesKilled * 10;
        score += gameManager.coinsCollected * 5;
        score += Mathf.RoundToInt(gameManager.survivalTime) * 2;
        score += gameManager.currentWave * 50;
        score += gameManager.maxCombo * 20;
        
        return score;
    }
    
    #endregion
    
    #region Обработка ввода
    
    private void HandleHotkeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (gameManager != null && !gameManager.gameOver)
            {
                if (gameManager.isPaused)
                {
                    ResumeGame();
                }
                else
                {
                    PauseGame();
                }
            }
        }
        
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ShowMissions();
        }
        
        if (Input.GetKeyDown(KeyCode.J))
        {
            ShowAchievements();
        }
        
        if (Input.GetKeyDown(KeyCode.K))
        {
            ShowSkills();
        }
        
        if (Input.GetKeyDown(KeyCode.U))
        {
            ShowShop();
        }
    }
    
    public void PauseGame()
    {
        if (gameManager != null)
        {
            gameManager.PauseGame();
            ShowPauseMenu();
        }
    }
    
    public void ResumeGame()
    {
        if (gameManager != null)
        {
            gameManager.ResumeGame();
            HidePauseMenu();
        }
    }
    
    public void RestartGame()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
            PlayUISound("restart");
        }
    }
    
    public void ReturnToMenu()
    {
        if (gameManager != null)
        {
            gameManager.ReturnToMenu();
            PlayUISound("menu_return");
        }
    }
    
    public void QuitGame()
    {
        PlayUISound("quit");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    
    #endregion
    
    #region Обработка событий
    
    private void OnGameStart()
    {
        ShowGameUI();
        UpdateGameUI();
    }
    
    private void OnGameOver()
    {
        ShowGameOverScreen();
    }
    
    private void OnWaveComplete()
    {
        UpdateWave(gameManager.currentWave);
    }
    
    private void OnPlayerDamaged()
    {
        ShowDamageEffect();
        UpdatePlayerStats();
    }
    
    private void OnPlayerHealed()
    {
        ShowHealEffect();
        UpdatePlayerStats();
    }
    
    private void OnPlayerLevelUp()
    {
        UpdateLevel(playerController.playerStats.level);
        UpdatePlayerStats();
    }
    
    private void OnCoinCollected()
    {
        UpdateCoins(playerController.playerStats.coins);
    }
    
    private void OnMissionCompleted(Mission mission)
    {
        ShowNotification($"Миссия завершена: {mission.title}\n+{mission.reward} монет");
        PlayUISound("mission_complete");
    }
    
    private void OnAchievementUnlocked(Achievement achievement)
    {
        ShowAchievementNotification(achievement);
    }
    
    #endregion
    
    private void OnDestroy()
    {
        // Отписаться от событий
        if (gameManager != null)
        {
            gameManager.OnGameStart -= OnGameStart;
            gameManager.OnGameOver -= OnGameOver;
            gameManager.OnWaveComplete -= OnWaveComplete;
        }
        
        if (playerController != null)
        {
            playerController.OnPlayerDamaged -= OnPlayerDamaged;
            playerController.OnPlayerHealed -= OnPlayerHealed;
            playerController.OnPlayerLevelUp -= OnPlayerLevelUp;
            playerController.OnCoinCollected -= OnCoinCollected;
        }
        
        if (missionManager != null)
        {
            missionManager.OnMissionCompleted -= OnMissionCompleted;
        }
        
        if (achievementManager != null)
        {
            achievementManager.OnAchievementUnlocked -= OnAchievementUnlocked;
        }
    }
}

// Дополнительные UI компоненты

[System.Serializable]
public class ShopItemUI : MonoBehaviour
{
    public Text nameText;
    public Text descriptionText;
    public Text priceText;
    public Image iconImage;
    public Button buyButton;
    public GameObject ownedBadge;
    
    private WeaponDefinition weapon;
    private PlayerController player;
    
    public void Initialize(WeaponDefinition weaponData, bool isOwned, PlayerController playerController)
    {
        weapon = weaponData;
        player = playerController;
        
        nameText.text = weaponData.displayName;
        descriptionText.text = weaponData.description;
        priceText.text = isOwned ? "КУПЛЕНО" : $"{weaponData.unlockCost} МОНЕТ";
        iconImage.sprite = weaponData.weaponIcon;
        
        ownedBadge.SetActive(isOwned);
        buyButton.interactable = !isOwned;
        
        buyButton.onClick.AddListener(TryBuyWeapon);
    }
    
    private void TryBuyWeapon()
    {
        if (player != null && weapon != null)
        {
            if (player.TrySpendCoins(weapon.unlockCost))
            {
                // TODO: разблокировать оружие через WeaponManager
                ownedBadge.SetActive(true);
                buyButton.interactable = false;
                priceText.text = "КУПЛЕНО";
                
                UIManager.Instance.PlayUISound("purchase");
            }
            else
            {
                UIManager.Instance.ShowNotification("Недостаточно монет!");
                UIManager.Instance.PlayUISound("error");
            }
        }
    }
}

[System.Serializable]
public class SkillNodeUI : MonoBehaviour
{
    public Text nameText;
    public Text descriptionText;
    public Text levelText;
    public Text costText;
    public Image iconImage;
    public Button upgradeButton;
    public GameObject maxLevelBadge;
    
    private SkillDefinition skill;
    private SkillManager skillManager;
    
    public void Initialize(SkillDefinition skillData, SkillManager manager)
    {
        skill = skillData;
        skillManager = manager;
        
        nameText.text = skillData.name;
        descriptionText.text = skillData.description;
        iconImage.color = skillData.iconColor;
        
        UpdateVisuals();
        
        upgradeButton.onClick.AddListener(TryUpgradeSkill);
    }
    
    private void UpdateVisuals()
    {
        levelText.text = $"{skill.currentLevel}/{skill.maxLevel}";
        costText.text = skill.CanUpgrade() ? $"{skill.GetUpgradeCost()} МОНЕТ" : "МАКС";
        
        maxLevelBadge.SetActive(!skill.CanUpgrade());
        upgradeButton.interactable = skill.CanUpgrade();
    }
    
    private void TryUpgradeSkill()
    {
        if (skillManager != null)
        {
            if (skillManager.UpgradeSkill(skill.id))
            {
                UpdateVisuals();
                UIManager.Instance.PlayUISound("skill_upgrade");
            }
        }
    }
}

[System.Serializable]
public class MissionItemUI : MonoBehaviour
{
    public Text titleText;
    public Text descriptionText;
    public Text progressText;
    public Slider progressSlider;
    
    private Mission mission;
    
    public void Initialize(Mission missionData)
    {
        mission = missionData;
        
        titleText.text = missionData.title;
        descriptionText.text = missionData.description;
        
        UpdateProgress();
    }
    
    public void UpdateProgress()
    {
        if (mission == null) return;
        
        progressText.text = mission.GetProgressText();
        progressSlider.value = mission.GetProgress();
    }
}

[System.Serializable]
public class AchievementItemUI : MonoBehaviour
{
    public Text titleText;
    public Text descriptionText;
    public Text progressText;
    public Image iconImage;
    public GameObject unlockedBadge;
    public GameObject secretBadge;
    
    private Achievement achievement;
    
    public void Initialize(Achievement achievementData)
    {
        achievement = achievementData;
        
        titleText.text = achievementData.title;
        descriptionText.text = achievementData.description;
        iconImage.sprite = achievementData.icon;
        
        UpdateStatus();
    }
    
    public void UpdateStatus()
    {
        if (achievement == null) return;
        
        progressText.text = achievement.isUnlocked ? "РАЗБЛОКИРОВАНО" : achievement.GetProgressText();
        unlockedBadge.SetActive(achievement.isUnlocked);
        secretBadge.SetActive(achievement.IsSecret());
        
        if (achievement.isUnlocked)
        {
            iconImage.color = Color.white;
        }
        else
        {
            iconImage.color = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        }
    }
}