using NUnit.Framework;
using SkillForge.Core;
using SkillForge.Education;
using UnityEngine;

namespace SkillForge.Tests
{
    public class TrainingSystemTests
    {
        private ScenarioStep[] _steps;
        private TrainingSystem _training;

        [SetUp]
        public void SetUp()
        {
            _steps = new[] { CreateStep("first"), CreateStep("second") };
            _training = new TrainingSystem();
            _training.Initialize(new ScenarioConfig { scenarioId = "test", steps = _steps });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var step in _steps)
            {
                Object.DestroyImmediate(step);
            }
        }

        [Test]
        public void CompletingEveryStepFinishesTheScenario()
        {
            CompleteCurrentStep();
            CompleteCurrentStep();

            Assert.IsTrue(_training.AllStepsCompleted());
            Assert.IsNull(_training.GetCurrentStep());
        }

        [Test]
        public void RejectedActionLowersTheScoreAndCountsOnItsStep()
        {
            _training.OnActionLogged(new Intention(), false, "InvalidTool");
            CompleteCurrentStep();
            CompleteCurrentStep();

            var report = _training.GenerateReport();

            Assert.AreEqual(90f, report.score);
            Assert.AreEqual("A", report.grade);
            Assert.AreEqual(1, report.errorCount);
            Assert.AreEqual(1, report.stepResults[0].errorCount);
            Assert.AreEqual(0, report.stepResults[1].errorCount);
        }

        [Test]
        public void StoppedSessionScoresOnlyCompletedSteps()
        {
            CompleteCurrentStep();

            var report = _training.GenerateReport();

            Assert.IsFalse(_training.AllStepsCompleted());
            Assert.AreEqual(1, report.completedSteps);
            Assert.AreEqual(50f, report.score);
        }

        private void CompleteCurrentStep()
        {
            _training.OnActionLogged(new Intention(), true, null);
            _training.MarkCurrentStepCompleted();
            _training.AdvanceStep();
        }

        private static ScenarioStep CreateStep(string stepId)
        {
            var step = ScriptableObject.CreateInstance<ScenarioStep>();
            step.stepId = stepId;
            return step;
        }
    }
}
