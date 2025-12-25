// Assets/0_Game/Scripts/Systems/SkillSystem/SkillManager.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public enum SkillCategory
{
    Combat,
    Survival,
    Utility,
    Special
}

[System.Serializable]
public class SkillDefinition
{
    public string id;
    public string name;
    public SkillCategory category;
    public string description;
    public int maxLevel = 5;
    public int baseCost = 20;
    public int costIncrease = 5;
    public Color iconColor = Color.white;
    public Sprite icon;
    
    // Текущий уровень игрока
    [NonSerialized] public int currentLevel = 0;
    
    public int GetUpgradeCost()
    {
        return baseCost + (currentLevel * costIncrease);
    }
    
    public bool CanUpgrade()
    {
        return currentLevel < maxLevel;
    }
    
    public void ApplyEffect(PlayerStats playerStats)
    {
        // Применение эффекта навыка к статистике игрока
        // Это будет вызвано при каждом улучшении
        switch (id)
        {
            case "damage_boost":
                playerStats.baseDamage = Mathf.RoundToInt(playerStats.baseDamage * 1.1f);
                break;
                
            case "health_boost":
                playerStats.maxHealth = Mathf.RoundToInt(playerStats.maxHealth * 1.1f);
                playerStats.currentHealth = Mathf.RoundToInt(playerStats.currentHealth * 1.1f);
                break;
                
            case "critical_chance":
                playerStats.criticalChance += 0.05f;
                break;
                
            case "fire_rate":
                playerStats.baseFireRate *= 1.08f;
                break;
                
            case "speed_boost":
                playerStats.moveSpeed *= 1.1f;
                break;
                
            case "regen":
                playerStats.healthRegenRate += 0.67f; // +2 HP/3 секунды
                break;
                
            case "armor":
                playerStats.armor += 0.05f;
                break;
                
            case "dodge":
                playerStats.dodgeChance += 0.03f;
                break;
                
            case "luck":
                playerStats.coinLuck += 0.1f;
                break;
                
            case "exp_boost":
                playerStats.expBonus += 0.15f;
                break;
                
            case "ammo_saver":
                playerStats.ammoSaveChance += 0.1f;
                break;
        }
    }
    
    public string GetBonusDescription()
    {
        switch (id)
        {
            case "damage_boost": return $"Урон +{currentLevel * 10}%";
            case "health_boost": return $"Здоровье +{currentLevel * 10}%";
            case "critical_chance": return $"Крит шанс +{currentLevel * 5}%";
            case "fire_rate": return $"Скорострельность +{currentLevel * 8}%";
            case "speed_boost": return $"Скорость +{currentLevel * 10}%";
            case "regen": return $"Регенерация +{currentLevel * 2} HP/3с";
            case "armor": return $"Броня +{currentLevel * 5}%";
            case "dodge": return $"Уклонение +{currentLevel * 3}%";
            case "luck": return $"Удача +{currentLevel * 10}%";
            case "exp_boost": return $"Опыт +{currentLevel * 15}%";
            case "ammo_saver": return $"Экономия патронов +{currentLevel * 10}%";
            case "piercing": return $"Пробивает {currentLevel} врага";
            case "combo_master": return $"Комбо +{currentLevel * 2} сек";
            case "explosion_radius": return $"Радиус взрыва +{currentLevel * 20}%";
            case "chain_lightning": return $"Цепная молния +{currentLevel} цель";
            default: return "";
        }
    }
}

public class SkillManager : MonoBehaviour
{
    [Header("База данных навыков")]
    public List<SkillDefinition> skillDatabase = new List<SkillDefinition>();
    
    [Header("Ссылки")]
    public PlayerController playerController;
    public UIManager uiManager;
    
    [Header("Настройки")]
    public bool autoApplyEffects = true;
    
    private Dictionary<string, SkillDefinition> skillDictionary = new Dictionary<string, SkillDefinition>();
    private Dictionary<SkillCategory, List<SkillDefinition>> skillsByCategory = new Dictionary<SkillCategory, List<SkillDefinition>>();
    
    // События
    public delegate void SkillEventHandler(string skillId, int newLevel);
    public event SkillEventHandler OnSkillUpgraded;
    
    private void Awake()
    {
        InitializeSkillDatabase();
        LoadSkillLevels();
    }
    
    private void Start()
    {
        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();
        
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();
        
        // Применить начальные эффекты навыков
        if (autoApplyEffects)
        {
            ApplyAllSkillEffects();
        }
    }
    
    private void InitializeSkillDatabase()
    {
        skillDatabase.Clear();
        skillDictionary.Clear();
        skillsByCategory.Clear();
        
        // Инициализация категорий
        foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
        {
            skillsByCategory[category] = new List<SkillDefinition>();
        }
        
        // === БОЕВЫЕ НАВЫКИ ===
        AddSkill(new SkillDefinition
        {
            id = "damage_boost",
            name = "Усиление урона",
            category = SkillCategory.Combat,
            description = "Увеличивает урон оружия на 10% за уровень",
            maxLevel = 5,
            baseCost = 15,
            costIncrease = 5,
            iconColor = Color.red
        });
        
        AddSkill(new SkillDefinition
        {
            id = "critical_chance",
            name = "Критический удар",
            category = SkillCategory.Combat,
            description = "Шанс критического урона +5% за уровень",
            maxLevel = 5,
            baseCost = 20,
            costIncrease = 8,
            iconColor = new Color(0.5f, 0f, 0.5f) // Фиолетовый
        });
        
        AddSkill(new SkillDefinition
        {
            id = "fire_rate",
            name = "Скорострельность",
            category = SkillCategory.Combat,
            description = "Скорость атаки +8% за уровень",
            maxLevel = 5,
            baseCost = 25,
            costIncrease = 10,
            iconColor = new Color(1f, 0.5f, 0f) // Оранжевый
        });
        
        AddSkill(new SkillDefinition
        {
            id = "piercing",
            name = "Пробивание",
            category = SkillCategory.Combat,
            description = "Пули проходят через 1 врага за уровень",
            maxLevel = 3,
            baseCost = 40,
            costIncrease = 20,
            iconColor = Color.cyan
        });
        
        // === НАВЫКИ ВЫЖИВАНИЯ ===
        AddSkill(new SkillDefinition
        {
            id = "health_boost",
            name = "Усиление здоровья",
            category = SkillCategory.Survival,
            description = "Максимальное здоровье +10% за уровень",
            maxLevel = 5,
            baseCost = 20,
            costIncrease = 5,
            iconColor = Color.green
        });
        
        AddSkill(new SkillDefinition
        {
            id = "regen",
            name = "Регенерация",
            category = SkillCategory.Survival,
            description = "Восстановление +2 HP/3с за уровень",
            maxLevel = 5,
            baseCost = 25,
            costIncrease = 10,
            iconColor = new Color(0f, 0.8f, 0.4f) // Бирюзовый
        });
        
        AddSkill(new SkillDefinition
        {
            id = "armor",
            name = "Броня",
            category = SkillCategory.Survival,
            description = "Снижение получаемого урона на 5% за уровень",
            maxLevel = 5,
            baseCost = 30,
            costIncrease = 12,
            iconColor = Color.gray
        });
        
        AddSkill(new SkillDefinition
        {
            id = "dodge",
            name = "Уклонение",
            category = SkillCategory.Survival,
            description = "Шанс уклониться от атаки +3% за уровень",
            maxLevel = 5,
            baseCost = 35,
            costIncrease = 15,
            iconColor = new Color(0.6f, 0.6f, 1f) // Светло-синий
        });
        
        // === ВСПОМОГАТЕЛЬНЫЕ НАВЫКИ ===
        AddSkill(new SkillDefinition
        {
            id = "speed_boost",
            name = "Скорость передвижения",
            category = SkillCategory.Utility,
            description = "Скорость передвижения +10% за уровень",
            maxLevel = 5,
            baseCost = 25,
            costIncrease = 8,
            iconColor = Color.yellow
        });
        
        AddSkill(new SkillDefinition
        {
            id = "luck",
            name = "Удача",
            category = SkillCategory.Utility,
            description = "Шанс найти больше монет +10% за уровень",
            maxLevel = 5,
            baseCost = 20,
            costIncrease = 7,
            iconColor = new Color(1f, 0.84f, 0f) // Золотой
        });
        
        AddSkill(new SkillDefinition
        {
            id = "exp_boost",
            name = "Опыт",
            category = SkillCategory.Utility,
            description = "Получаемый опыт +15% за уровень",
            maxLevel = 5,
            baseCost = 30,
            costIncrease = 12,
            iconColor = new Color(0.4f, 0.8f, 1f) // Голубой
        });
        
        AddSkill(new SkillDefinition
        {
            id = "ammo_saver",
            name = "Экономия патронов",
            category = SkillCategory.Utility,
            description = "Шанс не потратить патрон 10% за уровень",
            maxLevel = 5,
            baseCost = 35,
            costIncrease = 15,
            iconColor = new Color(0.8f, 0.4f, 0.2f) // Коричневый
        });
        
        // === СПЕЦИАЛЬНЫЕ НАВЫКИ ===
        AddSkill(new SkillDefinition
        {
            id = "combo_master",
            name = "Мастер комбо",
            category = SkillCategory.Special,
            description = "Комбо длится на 2 сек дольше за уровень",
            maxLevel = 3,
            baseCost = 50,
            costIncrease = 25,
            iconColor = new Color(1f, 0.4f, 1f) // Розовый
        });
        
        AddSkill(new SkillDefinition
        {
            id = "explosion_radius",
            name = "Радиус взрыва",
            category = SkillCategory.Special,
            description = "Радиус взрывов +20% за уровень",
            maxLevel = 3,
            baseCost = 40,
            costIncrease = 20,
            iconColor = new Color(1f, 0.6f, 0f) // Оранжевый
        });
        
        AddSkill(new SkillDefinition
        {
            id = "chain_lightning",
            name = "Цепная молния",
            category = SkillCategory.Special,
            description = "Молния переходит на +1 цель за уровень",
            maxLevel = 3,
            baseCost = 60,
            costIncrease = 30,
            iconColor = new Color(0f, 0.8f, 1f) // Электрический синий
        });
    }
    
    private void AddSkill(SkillDefinition skill)
    {
        skillDatabase.Add(skill);
        skillDictionary[skill.id] = skill;
        skillsByCategory[skill.category].Add(skill);
    }
    
    public bool UpgradeSkill(string skillId)
    {
        if (!skillDictionary.ContainsKey(skillId))
        {
            Debug.LogWarning($"Навык {skillId} не найден!");
            return false;
        }
        
        SkillDefinition skill = skillDictionary[skillId];
        
        // Проверка возможности улучшения
        if (!skill.CanUpgrade())
        {
            Debug.Log($"Навык {skill.name} уже максимального уровня!");
            return false;
        }
        
        // Проверка монет
        int cost = skill.GetUpgradeCost();
        if (playerController == null || !playerController.TrySpendCoins(cost))
        {
            Debug.Log($"Недостаточно монет для улучшения {skill.name}! Нужно: {cost}");
            return false;
        }
        
        // Улучшить навык
        skill.currentLevel++;
        
        // Применить эффект
        if (playerController.playerStats != null)
        {
            skill.ApplyEffect(playerController.playerStats);
        }
        
        // Сохранить
        SaveSkillLevel(skillId, skill.currentLevel);
        
        // Событие
        OnSkillUpgraded?.Invoke(skillId, skill.currentLevel);
        
        // Обновить UI
        if (uiManager != null)
        {
            uiManager.UpdateSkillDisplay(skill);
        }
        
        Debug.Log($"Навык улучшен: {skill.name} Уровень: {skill.currentLevel}/{skill.maxLevel}");
        return true;
    }
    
    public int GetSkillLevel(string skillId)
    {
        if (skillDictionary.ContainsKey(skillId))
            return skillDictionary[skillId].currentLevel;
        return 0;
    }
    
    public SkillDefinition GetSkill(string skillId)
    {
        if (skillDictionary.ContainsKey(skillId))
            return skillDictionary[skillId];
        return null;
    }
    
    public List<SkillDefinition> GetSkillsByCategory(SkillCategory category)
    {
        if (skillsByCategory.ContainsKey(category))
            return skillsByCategory[category];
        return new List<SkillDefinition>();
    }
    
    public List<SkillDefinition> GetAllSkills()
    {
        return new List<SkillDefinition>(skillDatabase);
    }
    
    public int GetTotalSkillPoints()
    {
        int total = 0;
        foreach (SkillDefinition skill in skillDatabase)
        {
            total += skill.currentLevel;
        }
        return total;
    }
    
    public int GetTotalPossibleSkillPoints()
    {
        int total = 0;
        foreach (SkillDefinition skill in skillDatabase)
        {
            total += skill.maxLevel;
        }
        return total;
    }
    
    private void ApplyAllSkillEffects()
    {
        if (playerController == null || playerController.playerStats == null)
            return;
        
        // Временно сохраняем базовые характеристики
        PlayerStats baseStats = new PlayerStats();
        playerController.playerStats.Reset();
        
        // Применяем все улучшенные навыки
        foreach (SkillDefinition skill in skillDatabase)
        {
            for (int i = 0; i < skill.currentLevel; i++)
            {
                skill.ApplyEffect(playerController.playerStats);
            }
        }
        
        Debug.Log($"Применены эффекты всех навыков. Всего очков навыков: {GetTotalSkillPoints()}");
    }
    
    private void LoadSkillLevels()
    {
        foreach (SkillDefinition skill in skillDatabase)
        {
            skill.currentLevel = PlayerPrefs.GetInt($"Skill_{skill.id}_Level", 0);
        }
        
        Debug.Log("Уровни навыков загружены");
    }
    
    private void SaveSkillLevel(string skillId, int level)
    {
        PlayerPrefs.SetInt($"Skill_{skillId}_Level", level);
        PlayerPrefs.Save();
    }
    
    public void ResetAllSkills()
    {
        foreach (SkillDefinition skill in skillDatabase)
        {
            skill.currentLevel = 0;
            PlayerPrefs.DeleteKey($"Skill_{skill.id}_Level");
        }
        
        PlayerPrefs.Save();
        
        if (autoApplyEffects)
        {
            ApplyAllSkillEffects();
        }
        
        Debug.Log("Все навыки сброшены");
    }
    
    // Методы для проверки бонусов
    public float GetDamageMultiplier()
    {
        int level = GetSkillLevel("damage_boost");
        return 1f + (level * 0.1f);
    }
    
    public float GetCriticalChance()
    {
        int level = GetSkillLevel("critical_chance");
        return level * 0.05f;
    }
    
    public float GetFireRateMultiplier()
    {
        int level = GetSkillLevel("fire_rate");
        return Mathf.Max(0.3f, 1f + (level * 0.08f));
    }
    
    public int GetPierceCount()
    {
        return GetSkillLevel("piercing");
    }
    
    public float GetSpeedMultiplier()
    {
        int level = GetSkillLevel("speed_boost");
        return 1f + (level * 0.1f);
    }
    
    public float GetExplosionRadiusMultiplier()
    {
        int level = GetSkillLevel("explosion_radius");
        return 1f + (level * 0.2f);
    }
    
    public int GetChainLightningTargets()
    {
        return 1 + GetSkillLevel("chain_lightning");
    }
    
    public float GetComboDurationBonus()
    {
        return GetSkillLevel("combo_master") * 2f;
    }
    
    public Dictionary<string, string> GetActiveBonuses()
    {
        Dictionary<string, string> bonuses = new Dictionary<string, string>();
        
        foreach (SkillDefinition skill in skillDatabase)
        {
            if (skill.currentLevel > 0)
            {
                bonuses[skill.name] = skill.GetBonusDescription();
            }
        }
        
        return bonuses;
    }
    
    private void OnApplicationQuit()
    {
        // Автосохранение
        foreach (SkillDefinition skill in skillDatabase)
        {
            SaveSkillLevel(skill.id, skill.currentLevel);
        }
    }
}