// Assets/0_Game/Scripts/Systems/AchievementSystem/AchievementData.cs
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "AchievementDatabase", menuName = "Game/Achievements/Achievement Database")]
public class AchievementData : ScriptableObject
{
    [System.Serializable]
    public class AchievementTemplate
    {
        public string id;
        public string title;
        [TextArea(2, 3)] public string description;
        public AchievementType type;
        public int requirement;
        public bool isHidden = false;
        
        [Header("Награды")]
        public int coinReward = 50;
        public string specialReward = "";
        
        [Header("Визуальные настройки")]
        public Sprite icon;
        public Color color = Color.white;
        public Sprite unlockedIcon;
    }
    
    public List<AchievementTemplate> achievementTemplates = new List<AchievementTemplate>();
    
    public AchievementTemplate GetTemplate(string achievementId)
    {
        return achievementTemplates.Find(a => a.id == achievementId);
    }
    
    public List<AchievementTemplate> GetTemplatesByType(AchievementType type)
    {
        return achievementTemplates.FindAll(a => a.type == type);
    }
    
    public List<AchievementTemplate> GetSecretAchievements()
    {
        return achievementTemplates.FindAll(a => a.isHidden);
    }
    
    public int GetTotalCoinRewards()
    {
        int total = 0;
        foreach (AchievementTemplate template in achievementTemplates)
        {
            total += template.coinReward;
        }
        return total;
    }
}