using NUnit.Framework;
using SkillForge.Core;
using SkillForge.Validation;
using UnityEngine;

namespace SkillForge.Tests
{
    public class ValidationServiceTests
    {
        private readonly ValidationService _validation = new();
        private ScenarioStep _scannerStep;

        [SetUp]
        public void SetUp()
        {
            _scannerStep = ScriptableObject.CreateInstance<ScenarioStep>();
            _scannerStep.input = StepInput.HeldTool;
            _scannerStep.requiredToolIds = new[] { "diagnostic_scanner" };
            _scannerStep.highlightTargetId = "diag_port";
            _scannerStep.action = "scan";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_scannerStep);
        }

        [Test]
        public void MatchingToolTargetAndActionIsAccepted()
        {
            Assert.AreEqual(ValidationResult.Success, _validation.Validate(_scannerStep.CreateIntention(), _scannerStep));
        }

        [Test]
        public void WrongToolIsRejected()
        {
            var intent = _scannerStep.CreateIntention();
            intent.tool = "wrench";
            Assert.AreEqual(ValidationResult.InvalidTool, _validation.Validate(intent, _scannerStep));
        }

        [Test]
        public void WrongTargetIsRejected()
        {
            var intent = _scannerStep.CreateIntention();
            intent.targetObject = "bolt_caliper_front_left_01";
            Assert.AreEqual(ValidationResult.InvalidTarget, _validation.Validate(intent, _scannerStep));
        }

        [Test]
        public void WrongActionIsRejected()
        {
            var intent = _scannerStep.CreateIntention();
            intent.action = "remove";
            Assert.AreEqual(ValidationResult.InvalidAction, _validation.Validate(intent, _scannerStep));
        }

        [Test]
        public void ToolIntentionOnConfirmedStepIsRejected()
        {
            _scannerStep.input = StepInput.TabletButton;
            Assert.AreEqual(ValidationResult.InvalidAction, _validation.Validate(_scannerStep.CreateIntention(), _scannerStep));
        }

        [Test]
        public void IntentionWithoutActiveStepIsRejected()
        {
            Assert.AreEqual(ValidationResult.StepNotActive, _validation.Validate(new Intention(), null));
        }
    }
}
