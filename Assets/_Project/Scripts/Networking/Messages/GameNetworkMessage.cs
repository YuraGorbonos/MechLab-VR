using Mirror;

namespace SkillForge.Networking
{
    public enum GameMessageType
    {
        SessionState,
        Error,
        Report
    }

    public struct GameNetworkMessage : NetworkMessage
    {
        public GameMessageType type;
        public string payload;
    }
}
