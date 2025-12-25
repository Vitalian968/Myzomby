// Assets/0_Game/Scripts/Entities/Player/PlayerStats.cs
using UnityEngine;

[System.Serializable]
public class PlayerStats
{
    [Header("Основные характеристики")]
    public int level = 1;
    public int experience = 0;
    public int experienceToNextLevel = 100;
    public int coins = 100;
    
    [Header("Здоровье")]
    public int maxHealth = 100;
    public int currentHealth = 100;
    public float healthRegenRate = 0f; // HP в секунду
    
    [Header("Боевые характеристики")]
    public int baseDamage = 10;
    public float baseFireRate = 3f; // выстрелов в секунду
    public float moveSpeed = 5f;
    public float criticalChance = 0f; // 0-1
    public float criticalMultiplier = 2f;
    
    [Header("Защита")]
    public float armor = 0f; // 0-1 (процент уменьшения урона)
    public float dodgeChance = 0f; // 0-1
    
    [Header("Бонусы")]
    public float coinLuck = 0f; // Множитель монет
    public float expBonus = 0f; // Множитель опыта
    public float ammoSaveChance = 0f; // 0-1
    
    [Header("Комбо")]
    public int comboCounter = 0;
    public float comboTimer = 0f;
    public int maxCombo = 0;
    
    // Конструктор
    public PlayerStats()
    {
        Reset();
    }
    
    public void Reset()
    {
        level = 1;
        experience = 0;
        experienceToNextLevel = 100;
        coins = 100;
        
        maxHealth = 100;
        currentHealth = maxHealth;
        
        baseDamage = 10;
        baseFireRate = 3f;
        moveSpeed = 5f;
        criticalChance = 0f;
        criticalMultiplier = 2f;
        
        armor = 0f;
        dodgeChance = 0f;
        
        coinLuck = 0f;
        expBonus = 0f;
        ammoSaveChance = 0f;
        
        comboCounter = 0;
        comboTimer = 0f;
        maxCombo = 0;
    }
    
    public void LevelUp()
    {
        level++;
        experience -= experienceToNextLevel;
        experienceToNextLevel = Mathf.RoundToInt(experienceToNextLevel * 1.4f);
        
        // Увеличение характеристик при повышении уровня
        maxHealth += 15;
        currentHealth = maxHealth;
        baseDamage += 2;
        
        Debug.Log($"Уровень повышен! Текущий уровень: {level}");
    }
    
    public void AddExperience(int amount)
    {
        int actualExp = Mathf.RoundToInt(amount * (1f + expBonus));
        experience += actualExp;
        
        while (experience >= experienceToNextLevel)
        {
            LevelUp();
        }
    }
    
    public void AddCombo()
    {
        comboCounter++;
        comboTimer = 5f; // Сбрасываем таймер комбо
        maxCombo = Mathf.Max(maxCombo, comboCounter);
    }
    
    public void UpdateComboTimer(float deltaTime)
    {
        if (comboTimer > 0)
        {
            comboTimer -= deltaTime;
            if (comboTimer <= 0)
            {
                comboCounter = 0;
            }
        }
    }
    
    public int CalculateDamage(bool isCritical = false)
    {
        float damage = baseDamage;
        
        if (isCritical)
        {
            damage *= criticalMultiplier;
        }
        
        return Mathf.RoundToInt(damage);
    }
    
    public int CalculateIncomingDamage(int incomingDamage)
    {
        // Учет брони
        float damageReduction = 1f - Mathf.Clamp01(armor);
        int reducedDamage = Mathf.RoundToInt(incomingDamage * damageReduction);
        
        // Проверка уклонения
        if (Random.value < dodgeChance)
        {
            return 0; // Полное уклонение
        }
        
        return reducedDamage;
    }
    
    public void TakeDamage(int damage)
    {
        int actualDamage = CalculateIncomingDamage(damage);
        currentHealth -= actualDamage;
        currentHealth = Mathf.Max(0, currentHealth);
        
        // Сброс комбо при получении урона
        if (actualDamage > 0)
        {
            comboCounter = 0;
            comboTimer = 0f;
        }
    }
    
    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }
    
    public void Regenerate(float deltaTime)
    {
        if (healthRegenRate > 0 && currentHealth < maxHealth)
        {
            float regenAmount = healthRegenRate * deltaTime;
            currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.RoundToInt(regenAmount));
        }
    }
    
    public void AddCoin(int baseAmount = 1)
    {
        int actualAmount = Mathf.RoundToInt(baseAmount * (1f + coinLuck));
        
        // Шанс дополнительной монеты
        if (Random.value < coinLuck)
        {
            actualAmount++;
        }
        
        coins += actualAmount;
    }
    
    public bool TrySpendCoins(int amount)
    {
        if (coins >= amount)
        {
            coins -= amount;
            return true;
        }
        return false;
    }
    
    public bool ShouldSaveAmmo()
    {
        return Random.value < ammoSaveChance;
    }
    
    public float GetFireRate()
    {
        return baseFireRate;
    }
    
    public float GetMoveSpeed()
    {
        return moveSpeed;
    }
}