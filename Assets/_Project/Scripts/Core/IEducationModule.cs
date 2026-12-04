namespace SkillForge.Core
{
    public interface IEducationModule
    {
        int CurrentStepIndex { get; }

        void Initialize(ScenarioConfig config);

        ScenarioStep GetCurrentStep();

        void OnActionLogged(Intention intent, bool success, string errorCode);

        void MarkCurrentStepCompleted();

        void AdvanceStep();

        bool AllStepsCompleted();

        SessionReport GenerateReport();
    }
}