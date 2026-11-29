using Mirror;
using SkillForge.Core;

// Sent for steps without a scene interaction: the player confirms the step shown, the server knows its effect.
public struct StepConfirmMessage : NetworkMessage
{
    public int stepIndex;
    public StepInput input;
}
