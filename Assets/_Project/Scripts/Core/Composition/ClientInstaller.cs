using SkillForge.UI;
using SkillForge.VR;
using Zenject;

namespace SkillForge.Core
{
    public class ClientInstaller : MonoInstaller
    {
        // TODO: assign in Inspector
        public SessionEndScreen sessionEndScreen;
        public PlayerController playerController;
        public DebugClientUI debugClientUI;

        public override void InstallBindings()
        {
            if (sessionEndScreen != null)
            {
                Container.Bind<SessionEndScreen>().FromInstance(sessionEndScreen).AsSingle();
            }

            if (playerController != null)
            {
                Container.Bind<PlayerController>().FromInstance(playerController).AsSingle();
            }

            if (debugClientUI != null)
            {
                Container.Bind<DebugClientUI>().FromInstance(debugClientUI).AsSingle();
            }
        }
    }
}