// Assets/0_Game/Scripts/Systems/MissionSystem/MissionData.cs
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MissionDatabase", menuName = "Game/Missions/Mission Database")]
public class MissionData : ScriptableObject
{
    [System.Serializable]
    public class MissionTemplate
    {
        public MissionType type;
        public string id;
        public string title;
        [TextArea(2, 3)] public string description;
        public int targetValue;
        public int rewardCoins;
        public int rewardExp;
        public float timeLimit = 0f; // 0 = нет лимита
        public bool repeatable = false;
        
        [Header("Визуальные настройки")]
        public Sprite icon;
        public Color color = Color.white;
    }
    
    public List<MissionTemplate> missionTemplates = new List<MissionTemplate>();
    
    public MissionTemplate GetTemplate(string missionId)
    {
        return missionTemplates.Find(m => m.id == missionId);
    }
    
    public List<MissionTemplate> GetTemplatesByType(MissionType type)
    {
        return missionTemplates.FindAll(m => m.type == type);
    }
    
    public MissionTemplate GetRandomTemplate()
    {
        if (missionTemplates.Count == 0) return null;
        return missionTemplates[Random.Range(0, missionTemplates.Count)];
    }
    
    public MissionTemplate GetRandomTemplateByType(MissionType type)
    {
        List<MissionTemplate> filtered = GetTemplatesByType(type);
        if (filtered.Count == 0) return null;
        return filtered[Random.Range(0, filtered.Count)];
    }
}