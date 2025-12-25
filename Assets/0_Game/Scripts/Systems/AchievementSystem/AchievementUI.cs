// Assets/0_Game/Scripts/Systems/AchievementSystem/AchievementUI.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AchievementUI : MonoBehaviour
{
    [Header("Префабы")]
    public GameObject achievementItemPrefab;
    public GameObject achievementNotificationPrefab;
    
    [Header("Контейнеры")]
    public Transform unlockedContainer;
    public Transform lockedContainer;
    public Transform secretContainer;
    public Transform notificationContainer;
    
    [Header("Панели")]
    public GameObject achievementsPanel;
    public GameObject achievementDetailsPanel;
    
    [Header("Текстовые поля деталей")]
    public Text detailTitleText;
    public Text detailDescriptionText;
    public Text detailProgressText;
    public Text detailRewardText;
    public Text detailDateText;
    
    [Header("Статистика")]
    public Text totalAchievementsText;
    public Text unlockedCountText;
    public Text completionText;
    public Text totalRewardsText;
    
    [Header("Прогресс-бары")]
    public Slider globalProgressSlider;
    public Image globalProgressFill;
    
    [Header("Фильтры")]
    public Dropdown filterDropdown;
    public Toggle showSecretToggle;
    public InputField searchField;
    
    [Header("Кнопки")]
    public Button toggleButton;
    public Button closeButton;
    public Button unlockAllButton; // Для разработки
    
    [Header("Цвета")]
    public Color unlockedColor = Color.green;
    public Color lockedColor = Color.gray;
    public Color secretColor = Color.purple;
    public Color progressFillColor = Color.cyan;
    
    // Ссылки
    private AchievementManager achievementManager;
    private Dictionary<string, AchievementItemUI> achievementItems = new Dictionary<string, AchievementItemUI>();
    private List<Achievement> allAchievements = new List<Achievement>();
    
    // Фильтры
    private AchievementType currentFilter = AchievementType.KillCount;
    private bool showSecrets = false;
    private string searchQuery = "";
    
    private bool isVisible = false;
    
    private void Awake()
    {
        achievementManager = FindObjectOfType<AchievementManager>();
        
        if (achievementManager != null)
        {
            achievementManager.OnAchievementUnlocked += OnAchievementUnlocked;
            achievementManager.OnAchievementProgressUpdated += OnAchievementProgressUpdated;
        }
    }
    
    private void Start()
    {
        InitializeUI();
        UpdateStatistics();
    }
    
    private void InitializeUI()
    {
        // Настройка кнопок
        if (toggleButton != null)
        {
            toggleButton.onClick.AddListener(ToggleVisibility);
        }
        
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(HidePanel);
        }
        
        if (unlockAllButton != null)
        {
            unlockAllButton.onClick.AddListener(UnlockAllAchievements);
            unlockAllButton.gameObject.SetActive(Application.isEditor); // Только в редакторе
        }
        
        // Настройка фильтров
        if (filterDropdown != null)
        {
            filterDropdown.ClearOptions();
            
            List<string> options = new List<string>
            {
                "Все достижения",
                "Убийства",
                "Монеты", 
                "Выживание",
                "Волны",
                "Комбо",
                "Оружие",
                "Разрушение",
                "Специальные",
                "Секретные"
            };
            
            filterDropdown.AddOptions(options);
            filterDropdown.onValueChanged.AddListener(OnFilterChanged);
        }
        
        if (showSecretToggle != null)
        {
            showSecretToggle.onValueChanged.AddListener(OnShowSecretsChanged);
        }
        
        if (searchField != null)
        {
            searchField.onValueChanged.AddListener(OnSearchQueryChanged);
        }
        
        // Скрыть панели по умолчанию
        if (achievementsPanel != null)
        {
            achievementsPanel.SetActive(false);
        }
        
        if (achievementDetailsPanel != null)
        {
            achievementDetailsPanel.SetActive(false);
        }
        
        // Загрузить достижения
        LoadAchievements();
    }
    
    public void ToggleVisibility()
    {
        isVisible = !isVisible;
        
        if (achievementsPanel != null)
        {
            achievementsPanel.SetActive(isVisible);
        }
        
        if (isVisible)
        {
            UpdateAchievementsDisplay();
            UpdateStatistics();
        }
    }
    
    public void ShowPanel()
    {
        isVisible = true;
        
        if (achievementsPanel != null)
        {
            achievementsPanel.SetActive(true);
        }
        
        UpdateAchievementsDisplay();
        UpdateStatistics();
    }
    
    public void HidePanel()
    {
        isVisible = false;
        
        if (achievementsPanel != null)
        {
            achievementsPanel.SetActive(false);
        }
        
        if (achievementDetailsPanel != null)
        {
            achievementDetailsPanel.SetActive(false);
        }
    }
    
    private void LoadAchievements()
    {
        if (achievementManager == null) return;
        
        allAchievements = achievementManager.GetAllAchievements();
        UpdateAchievementsDisplay();
    }
    
    private void UpdateAchievementsDisplay()
    {
        if (achievementManager == null) return;
        
        // Очистить контейнеры
        ClearContainer(unlockedContainer);
        ClearContainer(lockedContainer);
        ClearContainer(secretContainer);
        
        achievementItems.Clear();
        
        // Фильтрация достижений
        List<Achievement> filtered = FilterAchievements(allAchievements);
        
        foreach (Achievement achievement in filtered)
        {
            Transform container = GetContainerForAchievement(achievement);
            CreateAchievementItem(achievement, container);
        }
    }
    
    private List<Achievement> FilterAchievements(List<Achievement> achievements)
    {
        List<Achievement> filtered = new List<Achievement>();
        
        foreach (Achievement achievement in achievements)
        {
            // Поиск
            if (!string.IsNullOrEmpty(searchQuery))
            {
                if (!achievement.title.ToLower().Contains(searchQuery.ToLower()) &&
                    !achievement.description.ToLower().Contains(searchQuery.ToLower()))
                {
                    continue;
                }
            }
            
            // Фильтр по типу
            if (currentFilter != AchievementType.KillCount && // "Все достижения" = KillCount = 0
                achievement.type != currentFilter)
            {
                continue;
            }
            
            // Секретные
            if (achievement.IsSecret() && !showSecrets && !achievement.isUnlocked)
            {
                continue;
            }
            
            filtered.Add(achievement);
        }
        
        return filtered;
    }
    
    private Transform GetContainerForAchievement(Achievement achievement)
    {
        if (achievement.IsSecret())
        {
            return secretContainer;
        }
        else if (achievement.isUnlocked)
        {
            return unlockedContainer;
        }
        else
        {
            return lockedContainer;
        }
    }
    
    private void CreateAchievementItem(Achievement achievement, Transform container)
    {
        if (achievementItemPrefab == null || container == null) return;
        
        GameObject itemObj = Instantiate(achievementItemPrefab, container);
        AchievementItemUI itemUI = itemObj.GetComponent<AchievementItemUI>();
        
        if (itemUI != null)
        {
            itemUI.Initialize(achievement, this);
            achievementItems[achievement.id] = itemUI;
        }
    }
    
    private void OnAchievementUnlocked(Achievement achievement)
    {
        // Показать уведомление
        ShowAchievementNotification(achievement);
        
        // Обновить отображение
        UpdateAchievementsDisplay();
        UpdateStatistics();
        
        // Обновить конкретный элемент
        if (achievementItems.ContainsKey(achievement.id))
        {
            achievementItems[achievement.id].UpdateStatus(true);
        }
    }
    
    private void OnAchievementProgressUpdated(Achievement achievement)
    {
        // Обновить прогресс элемента
        if (achievementItems.ContainsKey(achievement.id))
        {
            achievementItems[achievement.id].UpdateProgress(achievement.GetProgress(), achievement.GetProgressText());
        }
    }
    
    private void ShowAchievementNotification(Achievement achievement)
    {
        if (achievementNotificationPrefab == null || notificationContainer == null) return;
        
        GameObject notificationObj = Instantiate(achievementNotificationPrefab, notificationContainer);
        AchievementNotificationUI notificationUI = notificationObj.GetComponent<AchievementNotificationUI>();
        
        if (notificationUI != null)
        {
            notificationUI.Initialize(achievement);
        }
    }
    
    public void ShowAchievementDetails(Achievement achievement)
    {
        if (achievementDetailsPanel == null) return;
        
        if (detailTitleText != null)
            detailTitleText.text = achievement.title;
        
        if (detailDescriptionText != null)
            detailDescriptionText.text = achievement.description;
        
        if (detailProgressText != null)
            detailProgressText.text = achievement.isUnlocked ? "РАЗБЛОКИРОВАНО" : achievement.GetProgressText();
        
        if (detailRewardText != null)
            detailRewardText.text = $"Награда: {achievement.coinReward} монет";
        
        if (detailDateText != null)
            detailDateText.text = achievement.isUnlocked ? 
                $"Разблокировано: {achievement.unlockDate:dd.MM.yyyy HH:mm}" : 
                "Еще не разблокировано";
        
        achievementDetailsPanel.SetActive(true);
    }
    
    public void HideAchievementDetails()
    {
        if (achievementDetailsPanel != null)
        {
            achievementDetailsPanel.SetActive(false);
        }
    }
    
    private void UpdateStatistics()
    {
        if (achievementManager == null) return;
        
        int total = achievementManager.GetTotalCount();
        int unlocked = achievementManager.GetUnlockedCount();
        float percentage = achievementManager.GetCompletionPercentage();
        int rewards = achievementManager.GetTotalCoinRewards();
        
        if (totalAchievementsText != null)
            totalAchievementsText.text = $"Всего: {total}";
        
        if (unlockedCountText != null)
            unlockedCountText.text = $"Разблокировано: {unlocked}";
        
        if (completionText != null)
            completionText.text = $"{percentage:F1}%";
        
        if (totalRewardsText != null)
            totalRewardsText.text = $"Всего наград: {rewards} монет";
        
        if (globalProgressSlider != null)
        {
            globalProgressSlider.value = percentage / 100f;
        }
        
        if (globalProgressFill != null)
        {
            globalProgressFill.color = Color.Lerp(Color.red, Color.green, percentage / 100f);
        }
    }
    
    private void OnFilterChanged(int index)
    {
        // 0 = Все, 1-8 = типы, 9 = секретные
        if (index == 0)
        {
            currentFilter = AchievementType.KillCount; // Используем как "все"
        }
        else if (index == 9)
        {
            showSecrets = true;
            showSecretToggle.isOn = true;
        }
        else
        {
            currentFilter = (AchievementType)(index - 1);
        }
        
        UpdateAchievementsDisplay();
    }
    
    private void OnShowSecretsChanged(bool value)
    {
        showSecrets = value;
        UpdateAchievementsDisplay();
    }
    
    private void OnSearchQueryChanged(string query)
    {
        searchQuery = query;
        UpdateAchievementsDisplay();
    }
    
    private void UnlockAllAchievements()
    {
        if (achievementManager != null)
        {
            achievementManager.UnlockAllAchievements();
            UpdateAchievementsDisplay();
            UpdateStatistics();
        }
    }
    
    private void ClearContainer(Transform container)
    {
        if (container == null) return;
        
        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }
    }
    
    public void UpdateAchievementDisplay(AchievementManager manager)
    {
        // Метод для вызова из UIManager
        achievementManager = manager;
        LoadAchievements();
        UpdateStatistics();
    }
    
    private void OnDestroy()
    {
        if (achievementManager != null)
        {
            achievementManager.OnAchievementUnlocked -= OnAchievementUnlocked;
            achievementManager.OnAchievementProgressUpdated -= OnAchievementProgressUpdated;
        }
    }
}

// Компонент для элемента достижения в UI
public class AchievementItemUI : MonoBehaviour
{
    [Header("Компоненты")]
    public Image iconImage;
    public Image backgroundImage;
    public Text titleText;
    public Text descriptionText;
    public Text progressText;
    public Slider progressSlider;
    public Image progressFill;
    public GameObject unlockedBadge;
    public GameObject secretBadge;
    public GameObject newBadge;
    public Button detailButton;
    
    [Header("Цвета")]
    public Color unlockedColor = Color.green;
    public Color lockedColor = Color.gray;
    public Color secretColor = Color.purple;
    
    private Achievement achievement;
    private AchievementUI achievementUI;
    private bool isNew = false;
    
    public void Initialize(Achievement achievementData, AchievementUI ui)
    {
        achievement = achievementData;
        achievementUI = ui;
        isNew = false; // TODO: определять новизну
        
        UpdateVisuals();
        
        if (detailButton != null)
        {
            detailButton.onClick.AddListener(ShowDetails);
        }
    }
    
    public void UpdateStatus(bool unlocked)
    {
        UpdateVisuals();
        
        if (newBadge != null)
        {
            newBadge.SetActive(isNew);
        }
    }
    
    public void UpdateProgress(float progress, string progressString)
    {
        if (progressSlider != null)
        {
            progressSlider.value = progress;
            progressSlider.gameObject.SetActive(!achievement.isUnlocked);
        }
        
        if (progressText != null)
        {
            progressText.text = progressString;
        }
        
        if (progressFill != null)
        {
            progressFill.color = Color.Lerp(Color.red, Color.green, progress);
        }
    }
    
    private void UpdateVisuals()
    {
        if (achievement == null) return;
        
        // Тексты
        if (titleText != null)
            titleText.text = achievement.title;
        
        if (descriptionText != null)
            descriptionText.text = achievement.description;
        
        // Иконка
        if (iconImage != null)
        {
            iconImage.sprite = achievement.icon;
            iconImage.color = achievement.isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.7f);
        }
        
        // Прогресс
        UpdateProgress(achievement.GetProgress(), achievement.GetProgressText());
        
        // Статус
        if (unlockedBadge != null)
            unlockedBadge.SetActive(achievement.isUnlocked);
        
        if (secretBadge != null)
            secretBadge.SetActive(achievement.IsSecret());
        
        // Фон
        if (backgroundImage != null)
        {
            if (achievement.IsSecret())
            {
                backgroundImage.color = secretColor;
            }
            else if (achievement.isUnlocked)
            {
                backgroundImage.color = unlockedColor;
            }
            else
            {
                backgroundImage.color = lockedColor;
            }
        }
    }
    
    private void ShowDetails()
    {
        if (achievementUI != null)
        {
            achievementUI.ShowAchievementDetails(achievement);
        }
    }
}

// Компонент для уведомления о достижении
public class AchievementNotificationUI : MonoBehaviour
{
    [Header("Компоненты")]
    public Text titleText;
    public Text descriptionText;
    public Image iconImage;
    public Animator animator;
    
    [Header("Настройки")]
    public float displayTime = 3f;
    public string showAnimation = "Show";
    public string hideAnimation = "Hide";
    
    private float timer = 0f;
    
    public void Initialize(Achievement achievement)
    {
        if (titleText != null)
            titleText.text = achievement.title;
        
        if (descriptionText != null)
            descriptionText.text = achievement.description;
        
        if (iconImage != null && achievement.icon != null)
        {
            iconImage.sprite = achievement.icon;
        }
        
        // Анимация показа
        if (animator != null && !string.IsNullOrEmpty(showAnimation))
        {
            animator.Play(showAnimation);
        }
        
        // Автоматическое скрытие
        Destroy(gameObject, displayTime + 1f); // +1 для анимации
    }
    
    private void Update()
    {
        timer += Time.deltaTime;
        
        if (timer >= displayTime && animator != null && !string.IsNullOrEmpty(hideAnimation))
        {
            animator.Play(hideAnimation);
        }
    }
}