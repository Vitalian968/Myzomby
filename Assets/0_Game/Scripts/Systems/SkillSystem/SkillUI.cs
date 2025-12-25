// Assets/0_Game/Scripts/Systems/SkillSystem/SkillUI.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SkillUI : MonoBehaviour
{
    [Header("Префабы")]
    public GameObject skillButtonPrefab;
    public GameObject skillCategoryButtonPrefab;
    
    [Header("Контейнеры")]
    public Transform skillsContainer;
    public Transform categoriesContainer;
    public ScrollRect scrollRect;
    
    [Header("Текстовые поля")]
    public Text skillNameText;
    public Text skillDescriptionText;
    public Text skillLevelText;
    public Text skillCostText;
    public Text playerCoinsText;
    public Text totalSkillsText;
    
    [Header("Кнопки")]
    public Button upgradeButton;
    public Button resetButton;
    
    [Header("Цвета")]
    public Color availableColor = Color.green;
    public Color unavailableColor = Color.red;
    public Color maxLevelColor = Color.blue;
    
    // Ссылки
    private SkillManager skillManager;
    private PlayerController playerController;
    
    // Текущий выбранный навык
    private SkillDefinition selectedSkill;
    private Dictionary<string, SkillButton> skillButtons = new Dictionary<string, SkillButton>();
    
    private void Awake()
    {
        skillManager = FindObjectOfType<SkillManager>();
        playerController = FindObjectOfType<PlayerController>();
        
        if (skillManager != null)
        {
            skillManager.OnSkillUpgraded += OnSkillUpgraded;
        }
    }
    
    private void Start()
    {
        InitializeUI();
        UpdatePlayerInfo();
    }
    
    private void OnEnable()
    {
        UpdateUI();
    }
    
    private void InitializeUI()
    {
        // Очистить контейнеры
        ClearContainer(skillsContainer);
        ClearContainer(categoriesContainer);
        
        // Создать кнопки категорий
        CreateCategoryButtons();
        
        // Создать кнопки навыков
        CreateSkillButtons();
        
        // Настроить кнопки
        if (upgradeButton != null)
        {
            upgradeButton.onClick.AddListener(UpgradeSelectedSkill);
        }
        
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetAllSkills);
        }
    }
    
    private void CreateCategoryButtons()
    {
        if (skillCategoryButtonPrefab == null || categoriesContainer == null)
            return;
        
        string[] categoryNames = { "Все", "Боевые", "Выживание", "Вспомогательные", "Специальные" };
        
        for (int i = 0; i < categoryNames.Length; i++)
        {
            GameObject buttonObj = Instantiate(skillCategoryButtonPrefab, categoriesContainer);
            Button button = buttonObj.GetComponent<Button>();
            Text buttonText = buttonObj.GetComponentInChildren<Text>();
            
            if (buttonText != null)
            {
                buttonText.text = categoryNames[i];
            }
            
            int categoryIndex = i - 1; // -1 для "Все"
            button.onClick.AddListener(() => FilterSkillsByCategory(categoryIndex));
        }
    }
    
    private void CreateSkillButtons()
    {
        if (skillButtonPrefab == null || skillsContainer == null || skillManager == null)
            return;
        
        List<SkillDefinition> allSkills = skillManager.GetAllSkills();
        
        foreach (SkillDefinition skill in allSkills)
        {
            GameObject buttonObj = Instantiate(skillButtonPrefab, skillsContainer);
            SkillButton skillButton = buttonObj.GetComponent<SkillButton>();
            
            if (skillButton != null)
            {
                skillButton.Initialize(skill, this);
                skillButtons[skill.id] = skillButton;
            }
        }
    }
    
    public void SelectSkill(SkillDefinition skill)
    {
        selectedSkill = skill;
        UpdateSkillInfo();
    }
    
    private void UpdateSkillInfo()
    {
        if (selectedSkill == null)
        {
            ClearSkillInfo();
            return;
        }
        
        if (skillNameText != null)
            skillNameText.text = selectedSkill.name;
        
        if (skillDescriptionText != null)
            skillDescriptionText.text = selectedSkill.description;
        
        if (skillLevelText != null)
            skillLevelText.text = $"Уровень: {selectedSkill.currentLevel}/{selectedSkill.maxLevel}";
        
        if (skillCostText != null)
        {
            int cost = selectedSkill.GetUpgradeCost();
            skillCostText.text = $"Стоимость: {cost} монет";
            
            // Цвет стоимости
            if (selectedSkill.currentLevel >= selectedSkill.maxLevel)
            {
                skillCostText.text = "МАКСИМАЛЬНЫЙ УРОВЕНЬ";
                skillCostText.color = maxLevelColor;
            }
            else if (playerController != null && playerController.playerStats.coins >= cost)
            {
                skillCostText.color = availableColor;
            }
            else
            {
                skillCostText.color = unavailableColor;
            }
        }
        
        // Обновить кнопку улучшения
        if (upgradeButton != null)
        {
            bool canUpgrade = selectedSkill.CanUpgrade() && 
                             playerController != null && 
                             playerController.playerStats.coins >= selectedSkill.GetUpgradeCost();
            
            upgradeButton.interactable = canUpgrade;
            upgradeButton.GetComponentInChildren<Text>().text = canUpgrade ? "УЛУЧШИТЬ" : "НЕДОСТУПНО";
        }
    }
    
    private void ClearSkillInfo()
    {
        if (skillNameText != null) skillNameText.text = "Выберите навык";
        if (skillDescriptionText != null) skillDescriptionText.text = "";
        if (skillLevelText != null) skillLevelText.text = "";
        if (skillCostText != null) skillCostText.text = "";
        
        if (upgradeButton != null)
        {
            upgradeButton.interactable = false;
            upgradeButton.GetComponentInChildren<Text>().text = "ВЫБЕРИТЕ НАВЫК";
        }
    }
    
    private void UpdatePlayerInfo()
    {
        if (playerController != null && playerController.playerStats != null)
        {
            if (playerCoinsText != null)
                playerCoinsText.text = $"Монеты: {playerController.playerStats.coins}";
        }
        
        if (skillManager != null)
        {
            if (totalSkillsText != null)
            {
                int total = skillManager.GetTotalSkillPoints();
                int max = skillManager.GetTotalPossibleSkillPoints();
                totalSkillsText.text = $"Навыки: {total}/{max}";
            }
        }
    }
    
    public void UpgradeSelectedSkill()
    {
        if (selectedSkill == null || skillManager == null)
            return;
        
        if (skillManager.UpgradeSkill(selectedSkill.id))
        {
            UpdateUI();
            UpdatePlayerInfo();
        }
    }
    
    public void ResetAllSkills()
    {
        if (skillManager != null)
        {
            skillManager.ResetAllSkills();
            UpdateUI();
            UpdatePlayerInfo();
        }
    }
    
    private void FilterSkillsByCategory(int categoryIndex)
    {
        // -1 = все навыки
        // 0+ = конкретная категория
        
        foreach (SkillButton skillButton in skillButtons.Values)
        {
            bool shouldShow = categoryIndex == -1 || 
                             (int)skillButton.Skill.category == categoryIndex;
            
            skillButton.gameObject.SetActive(shouldShow);
        }
        
        // Прокрутить в начало
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }
    
    private void OnSkillUpgraded(string skillId, int newLevel)
    {
        // Обновить кнопку навыка
        if (skillButtons.ContainsKey(skillId))
        {
            skillButtons[skillId].UpdateLevel(newLevel);
        }
        
        // Обновить информацию, если это выбранный навык
        if (selectedSkill != null && selectedSkill.id == skillId)
        {
            UpdateSkillInfo();
        }
    }
    
    private void UpdateUI()
    {
        UpdateSkillInfo();
        UpdatePlayerInfo();
        
        // Обновить все кнопки навыков
        foreach (SkillButton skillButton in skillButtons.Values)
        {
            skillButton.UpdateVisuals();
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
    
    private void OnDestroy()
    {
        if (skillManager != null)
        {
            skillManager.OnSkillUpgraded -= OnSkillUpgraded;
        }
    }
}

// Компонент для кнопки навыка
public class SkillButton : MonoBehaviour
{
    [Header("Компоненты")]
    public Image iconImage;
    public Text nameText;
    public Text levelText;
    public Text costText;
    public Button button;
    
    [Header("Цвета")]
    public Color availableColor = Color.green;
    public Color unavailableColor = Color.red;
    public Color maxLevelColor = Color.blue;
    
    public SkillDefinition Skill { get; private set; }
    private SkillUI skillUI;
    
    public void Initialize(SkillDefinition skill, SkillUI ui)
    {
        Skill = skill;
        skillUI = ui;
        
        // Настройка внешнего вида
        if (iconImage != null && skill.icon != null)
        {
            iconImage.sprite = skill.icon;
            iconImage.color = skill.iconColor;
        }
        
        if (nameText != null)
            nameText.text = skill.name;
        
        // Настройка кнопки
        if (button != null)
        {
            button.onClick.AddListener(OnClick);
        }
        
        UpdateVisuals();
    }
    
    public void UpdateLevel(int newLevel)
    {
        if (Skill != null)
        {
            Skill.currentLevel = newLevel;
            UpdateVisuals();
        }
    }
    
    public void UpdateVisuals()
    {
        if (Skill == null) return;
        
        if (levelText != null)
            levelText.text = $"{Skill.currentLevel}/{Skill.maxLevel}";
        
        if (costText != null)
        {
            if (Skill.currentLevel >= Skill.maxLevel)
            {
                costText.text = "MAX";
                costText.color = maxLevelColor;
            }
            else
            {
                costText.text = Skill.GetUpgradeCost().ToString();
                
                // Проверить, может ли игрок улучшить
                if (skillUI != null)
                {
                    PlayerController player = skillUI.GetComponentInParent<PlayerController>();
                    if (player != null && player.playerStats != null)
                    {
                        bool canAfford = player.playerStats.coins >= Skill.GetUpgradeCost();
                        costText.color = canAfford ? availableColor : unavailableColor;
                    }
                }
            }
        }
        
        // Визуальная обратная связь для максимального уровня
        if (Skill.currentLevel >= Skill.maxLevel)
        {
            // TODO: эффект свечения
        }
    }
    
    private void OnClick()
    {
        if (skillUI != null)
        {
            skillUI.SelectSkill(Skill);
        }
    }
}