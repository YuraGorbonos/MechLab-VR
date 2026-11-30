using System;

namespace SkillForge.Core
{
    public interface IWorkContext
    {
        event Action OnWorkStateChanged;

        void ApplyAction(Intention intent);

        PartState GetPartState(string partId);

        string[] GetRemovedTargetIds();

        void ResetState();

        string SerializeState();

        void DeserializeState(string json);
    }
}