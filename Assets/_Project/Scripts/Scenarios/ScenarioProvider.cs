using SkillForge.Core;
using System.Linq;
using UnityEngine;

namespace SkillForge.Education
{
    public class ScenarioProvider : MonoBehaviour
    {
        [SerializeField]
        private ScenarioData _defaultScenario;

        [SerializeField] private ScenarioData[] _additionalScenarios;

        public ScenarioData[] GetScenarios()
        {
            return new[] { _defaultScenario }
                .Concat(_additionalScenarios ?? System.Array.Empty<ScenarioData>())
                .Where(scenario => scenario != null && !string.IsNullOrEmpty(scenario.scenarioId))
                .Distinct()
                .ToArray();
        }

        public ScenarioData GetScenario(string scenarioId)
        {
            return GetScenarios().FirstOrDefault(scenario => scenario.scenarioId == scenarioId);
        }
    }
}