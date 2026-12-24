using System;
using UnityEngine;

namespace FirstDay.Career
{
    [Serializable]
    public sealed class CareerProfile
    {
        [Range(0, 100)] public float people;
        [Range(0, 100)] public float technology;
        [Range(0, 100)] public float data;
        [Range(0, 100)] public float creativity;
        [Range(0, 100)] public float nature;
        [Range(0, 100)] public float precision;
        [Range(0, 100)] public float management;

        public void AddResult(SkillVector skills, float performance01, float enjoyment01)
        {
            if (skills == null) return;
            float weight = Mathf.Clamp01(performance01 * 0.7f + enjoyment01 * 0.3f);
            people += skills.people * weight;
            technology += skills.technology * weight;
            data += skills.data * weight;
            creativity += skills.creativity * weight;
            nature += skills.nature * weight;
            precision += skills.precision * weight;
            management += skills.management * weight;
        }
    }
}
