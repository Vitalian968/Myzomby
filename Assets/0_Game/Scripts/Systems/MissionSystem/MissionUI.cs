// Assets/0_Game/Scripts/Systems/MissionSystem/MissionUI.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MissionUI : MonoBehaviour
{
    [Header("Префабы")]
    public GameObject missionItemPrefab;
    
    [Header("Контейнеры")]
    public Transform activeMissionsContainer;
    public Transform completedMissionsContainer;
    
    [Header("Панели")]
    public GameObject missionsPanel;
    public GameObject missionCompletePanel;
    
    [Header("Текстовые поля")]
    public Text missionCompleteTitle;
    public Text missionCompleteReward;
    public Text totalMissionsText;
    public Text completionPercentageText;
    
    [Header("Прогресс-бары")]
    public Slider totalProgressSlider;
    public Image totalProgressFill;
    
    [Header("Кнопки")]
    public Button toggleButton;
    public Button closeButton;
    
    [Header("Цвета")]
    public Color activeColor = Color.yellow;
    public Color completedColor = Color.green;
    public Color progressFillColor = Color.cyan;
    
    // Ссылки
    private MissionManager missionManager;
    private Dictionary<string, MissionItemUI> missionItems = new Dictionary<string, MissionItemUI>();
    
    private bool isVisible = false;
    
    private void Awake()
    {
        missionManager = FindObjectOfType<MissionManager>();
        
        if (missionManager != null)
        {
            missionManager.OnMissionCompleted += OnMissionCompleted;
            missionManager.OnMissionProgressUpdated += OnMissionProgressUpdated;
        }
    }
    
    private void Start()
    {
        InitializeUI();
        UpdateTotalProgress();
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
        
        // Скрыть панель по умолчанию
        if (missionsPanel != null)
        {
            missionsPanel.SetActive(false);
        }
        
        if (missionCompletePanel != null)
        {
            missionCompletePanel.SetActive(false);
        }
        
        // Обновить отображение миссий
        UpdateMissionsDisplay();
    }
    
    public void ToggleVisibility()
    {
        isVisible = !isVisible;
        
        if (missionsPanel != null)
        {
            missionsPanel.SetActive(isVisible);
        }
        
        if (isVisible)
        {
            UpdateMissionsDisplay();
            UpdateTotalProgress();
        }
    }
    
    public void ShowPanel()
    {
        isVisible = true;
        
        if (missionsPanel != null)
        {
            missionsPanel.SetActive(true);
        }
        
        UpdateMissionsDisplay();
        UpdateTotalProgress();
    }
    
    public void HidePanel()
    {
        isVisible = false;
        
        if (missionsPanel != null)
        {
            missionsPanel.SetActive(false);
        }
    }
    
    private void UpdateMissionsDisplay()
    {
        if (missionManager == null) return;
        
        // Очистить контейнеры
        ClearContainer(activeMissionsContainer);
        ClearContainer(completedMissionsContainer);
        
        missionItems.Clear();
        
        // Активные миссии
        List<Mission> activeMissions = missionManager.GetActiveMissions();
        foreach (Mission mission in activeMissions)
        {
            CreateMissionItem(mission, activeMissionsContainer, false);
        }
        
        // Завершенные миссии
        List<Mission> completedMissions = missionManager.GetCompletedMissions();
        foreach (Mission mission in completedMissions)
        {
            CreateMissionItem(mission, completedMissionsContainer, true);
        }
    }
    
    private void CreateMissionItem(Mission mission, Transform container, bool isCompleted)
    {
        if (missionItemPrefab == null || container == null) return;
        
        GameObject itemObj = Instantiate(missionItemPrefab, container);
        MissionItemUI missionItem = itemObj.GetComponent<MissionItemUI>();
        
        if (missionItem != null)
        {
            missionItem.Initialize(mission, isCompleted);
            missionItems[mission.id] = missionItem;
        }
    }
    
    private void OnMissionCompleted(Mission mission)
    {
        // Показать панель завершения миссии
        ShowMissionCompletePopup(mission);
        
        // Обновить отображение
        UpdateMissionsDisplay();
        UpdateTotalProgress();
        
        // Звук и эффекты
        // TODO: звук завершения миссии
    }
    
    private void OnMissionProgressUpdated(Mission mission)
    {
        // Обновить конкретный элемент миссии
        if (missionItems.ContainsKey(mission.id))
        {
            missionItems[mission.id].UpdateProgress(mission.GetProgress(), mission.GetProgressText());
        }
    }
    
    private void ShowMissionCompletePopup(Mission mission)
    {
        if (missionCompletePanel == null) return;
        
        if (missionCompleteTitle != null)
            missionCompleteTitle.text = $"МИССИЯ ЗАВЕРШЕНА!\n{mission.title}";
        
        if (missionCompleteReward != null)
            missionCompleteReward.text = $"Награда: {mission.reward} монет";
        
        missionCompletePanel.SetActive(true);
        
        // Автоматически скрыть через время
        StartCoroutine(HideMissionCompletePopup());
    }
    
    private System.Collections.IEnumerator HideMissionCompletePopup()
    {
        yield return new WaitForSeconds(3f);
        
        if (missionCompletePanel != null)
        {
            missionCompletePanel.SetActive(false);
        }
    }
    
    private void UpdateTotalProgress()
    {
        if (missionManager == null) return;
        
        int completed = missionManager.GetCompletedMissionCount();
        float percentage = missionManager.GetTotalCompletionPercentage() * 100f;
        
        if (totalMissionsText != null)
        {
            // TODO: получить общее количество миссий
            totalMissionsText.text = $"Завершено: {completed}";
        }
        
        if (completionPercentageText != null)
        {
            completionPercentageText.text = $"{percentage:F1}%";
        }
        
        if (totalProgressSlider != null)
        {
            totalProgressSlider.value = percentage / 100f;
        }
        
        if (totalProgressFill != null)
        {
            totalProgressFill.color = Color.Lerp(Color.red, Color.green, percentage / 100f);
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
    
    public void UpdateMissionDisplay(List<Mission> missions)
    {
        // Метод для вызова из UIManager
        // Можно оптимизировать, чтобы не пересоздавать все элементы
        UpdateMissionsDisplay();
    }
    
    private void OnDestroy()
    {
        if (missionManager != null)
        {
            missionManager.OnMissionCompleted -= OnMissionCompleted;
            missionManager.OnMissionProgressUpdated -= OnMissionProgressUpdated;
        }
    }
}

// Компонент для элемента миссии в UI
public class MissionItemUI : MonoBehaviour
{
    [Header("Компоненты")]
    public Text titleText;
    public Text descriptionText;
    public Text progressText;
    public Slider progressSlider;
    public Image progressFill;
    public Image backgroundImage;
    public GameObject completedBadge;
    public GameObject rewardBadge;
    
    [Header("Цвета")]
    public Color activeColor = Color.yellow;
    public Color completedColor = Color.green;
    
    private Mission mission;
    private bool isCompleted;
    
    public void Initialize(Mission missionData, bool completed)
    {
        mission = missionData;
        isCompleted = completed;
        
        UpdateVisuals();
    }
    
    public void UpdateProgress(float progress, string progressString)
    {
        if (progressSlider != null)
        {
            progressSlider.value = progress;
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
        if (mission == null) return;
        
        // Тексты
        if (titleText != null)
            titleText.text = mission.title;
        
        if (descriptionText != null)
            descriptionText.text = mission.description;
        
        // Прогресс
        UpdateProgress(mission.GetProgress(), mission.GetProgressText());
        
        // Статус
        if (completedBadge != null)
            completedBadge.SetActive(isCompleted);
        
        if (rewardBadge != null)
            rewardBadge.SetActive(isCompleted);
        
        // Цвет фона
        if (backgroundImage != null)
        {
            backgroundImage.color = isCompleted ? completedColor : activeColor;
        }
        
        // Настройка слайдера
        if (progressSlider != null)
        {
            progressSlider.gameObject.SetActive(!isCompleted);
        }
    }
}