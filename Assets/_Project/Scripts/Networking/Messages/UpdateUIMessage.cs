using Mirror;
using SkillForge.Core;

public struct UpdateUIMessage : NetworkMessage
{
    public string instruction;
    public string stepId;
    public int stepIndex;
    public StepInput input;
    public string hint;
    public string buttonLabel;
    public string targetId;
    public string[] removedTargetIds;
}
