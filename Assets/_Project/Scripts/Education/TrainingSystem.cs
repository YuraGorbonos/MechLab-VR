using System.Collections.Generic;
using System.Linq;
using SkillForge.Core;
using UnityEngine;

namespace SkillForge.Education
{
    public class TrainingSystem : IEducationModule
    {
        private const float ErrorPenalty = 10f;

        public int CurrentStepIndex => _currentStepIndex;

        private ScenarioConfig _config;
        private int _currentStepIndex;
        private readonly HashSet<string> _completedSteps;
        private readonly List<ActionLogEntry> _actionLog;
        private float _startTime;

        public TrainingSystem()
        {
            _completedSteps = new HashSet<string>();
            _actionLog = new List<ActionLogEntry>();
            _currentStepIndex = 0;
            _startTime = Time.time;
        }

        public void Initialize(ScenarioConfig config)
        {
            _config = config;
            _currentStepIndex = 0;
            _completedSteps.Clear();
            _actionLog.Clear();
            _startTime = Time.time;
        }

        public ScenarioStep GetCurrentStep()
        {
            if (_config == null || _config.steps == null || _config.steps.Length == 0)
            {
                return null;
            }

            if (_currentStepIndex >= _config.steps.Length)
            {
                return null;
            }

            return _config.steps[_currentStepIndex];
        }

        public void OnActionLogged(Intention intent, bool success, string errorCode)
        {
            var currentStep = GetCurrentStep();

            var logEntry = new ActionLogEntry
                           {
                               timestamp = Time.time - _startTime,
                               playerId = intent.playerId,
                               intentType = intent.intentType,
                               targetObject = intent.targetObject,
                               stepId = currentStep?.stepId,
                               success = success,
                               errorCode = errorCode
                           };

            _actionLog.Add(logEntry);
            Debug.Log($"[ActionLogger] Player {intent.playerId} | {intent.intentType} -> {intent.targetObject} | {(success ? "OK" : errorCode)}");
        }

        public void MarkCurrentStepCompleted()
        {
            var currentStep = GetCurrentStep();
            if (currentStep != null)
            {
                _completedSteps.Add(currentStep.stepId);
            }
        }

        public void AdvanceStep()
        {
            if (_config == null || _config.steps == null)
            {
                return;
            }

            _currentStepIndex++;
        }

        public bool AllStepsCompleted()
        {
            if (_config == null || _config.steps == null)
            {
                return false;
            }

            foreach (var step in _config.steps)
            {
                if (!step.isOptional && !_completedSteps.Contains(step.stepId))
                {
                    return false;
                }
            }

            return true;
        }

        public SessionReport GenerateReport()
        {
            var errorCount = _actionLog.Count(e => !e.success);
            var stepCount = _config?.steps?.Length ?? 0;
            var completedShare = stepCount > 0 ? (float)_completedSteps.Count / stepCount : 0f;
            var score = Mathf.Max(0f, 100f * completedShare - ErrorPenalty * errorCount);
            var grade = score >= 90f ? "A" : score >= 75f ? "B" : score >= 60f ? "C" : score >= 40f ? "D" : "F";

            var stepResults = new List<StepResult>();

            if (_config?.steps != null)
            {
                foreach (var step in _config.steps)
                {
                    var completed = _completedSteps.Contains(step.stepId);
                    var stepErrors = _actionLog.Count(e => e.stepId == step.stepId && !e.success);

                    stepResults.Add(new StepResult
                                    {
                                        stepId = step.stepId,
                                        instruction = step.instruction,
                                        completed = completed,
                                        errorCount = stepErrors
                                    });
                }
            }

            var report = new SessionReport
                         {
                             scenarioId = _config?.scenarioId ?? string.Empty,
                             mode = _config?.mode ?? SessionMode.Training,
                             durationSeconds = Time.time - _startTime,
                             totalSteps = stepCount,
                             completedSteps = _completedSteps.Count,
                             actionLog = new List<ActionLogEntry>(_actionLog),
                             stepResults = stepResults,
                             score = score,
                             grade = grade
                         };

            return report;
        }
    }
}