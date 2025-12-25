// Assets/0_Game/Scripts/Systems/SkillSystem/SkillData.cs
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "SkillDatabase", menuName = "Game/Skills/Skill Database")]
public class SkillData : ScriptableObject
{
    [System.Serializable]
    public class SkillEntry
    {
        public string id;
        public string name;
        public SkillCategory category;
        [TextArea(2, 3)] public string description;
        public int maxLevel = 5;
        public int baseCost = 20;
        public int costIncrease = 5;
        public Color iconColor = Color.white;
        public Sprite icon;
    }
    
    public List<SkillEntry> skills = new List<SkillEntry>();
    
    public SkillEntry GetSkill(string skillId)
    {
        return skills.Find(s => s.id == skillId);
    }
    
    public List<SkillEntry> GetSkillsByCategory(SkillCategory category)
    {
        return skills.FindAll(s => s.category == category);
    }
}