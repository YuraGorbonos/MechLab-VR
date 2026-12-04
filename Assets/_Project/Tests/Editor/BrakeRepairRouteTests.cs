using System.Linq;
using NUnit.Framework;
using SkillForge.Core;
using SkillForge.Demo;
using UnityEditor;

namespace SkillForge.Tests
{
    public class BrakeRepairRouteTests
    {
        private const string ScenarioPath =
            "Assets/_Project/Data/Scenarios/BrakePadReplacement/BrakePadReplacement.asset";

        [TestCase(BrakeRepairRoute.LoosenBolts)]
        [TestCase(BrakeRepairRoute.RemoveCaliper)]
        [TestCase(BrakeRepairRoute.RemoveBrakePads)]
        [TestCase(BrakeRepairRoute.InstallBrakePads)]
        [TestCase(BrakeRepairRoute.InstallCaliper)]
        [TestCase(BrakeRepairRoute.TightenBolts)]
        public void RouteStepIdExistsInScenario(string stepId)
        {
            var scenario = AssetDatabase.LoadAssetAtPath<ScenarioData>(ScenarioPath);
            Assert.IsNotNull(scenario, ScenarioPath);
            CollectionAssert.Contains(scenario.steps.Select(step => step.stepId).ToArray(), stepId);
        }
    }
}
