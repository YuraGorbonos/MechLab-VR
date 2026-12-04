namespace SkillForge.Core
{
    public interface IWorkContext
    {
        void ApplyAction(Intention intent);

        string[] GetRemovedTargetIds();

        void ResetState();
    }
}