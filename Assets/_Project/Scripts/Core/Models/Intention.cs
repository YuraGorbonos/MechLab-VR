namespace SkillForge.Core
{
    public struct Intention
    {
        public const string UseTool = "use_tool";

        public int playerId;
        public string intentType;
        public string targetObject;
        public string tool;
        public string action;
    }
}