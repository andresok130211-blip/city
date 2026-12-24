using System;
using UnityEngine;

namespace FirstDay.Career
{
    public enum ProfessionCategory
    {
        Medicine, ITEngineering, ConstructionRepair, TransportLogistics,
        ScienceNature, ServiceFood, CreativeMedia, LawSafety,
        FinanceManagement, CraftsProduction
    }

    [Serializable]
    public sealed class SkillVector
    {
        [Range(0, 5)] public int people;
        [Range(0, 5)] public int technology;
        [Range(0, 5)] public int data;
        [Range(0, 5)] public int creativity;
        [Range(0, 5)] public int nature;
        [Range(0, 5)] public int precision;
        [Range(0, 5)] public int management;
    }

    [CreateAssetMenu(menuName = "Профессии/Профессия", fileName = "Profession_")]
    public sealed class ProfessionDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public ProfessionCategory category;
        [TextArea(2, 5)] public string workdayDescription;
        public string workplaceId;
        public string[] taskIds;
        public SkillVector testedSkills = new SkillVector();
        [Min(0)] public int salary;
        [Min(0)] public int experienceReward;
    }
}
