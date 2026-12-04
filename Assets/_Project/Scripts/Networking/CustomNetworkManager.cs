using System;
using Mirror;
using SkillForge.Core;
using UnityEngine;
using Zenject;

namespace SkillForge.Networking
{
    public class CustomNetworkManager : NetworkManager
    {
        public event Action<int> OnPlayerJoined;

        public event Action<int> OnPlayerLeft;

        [Inject]
        private GameManager _gameManager;

        public override void OnStartServer()
        {
            base.OnStartServer();

            NetworkServer.RegisterHandler<IntentionMessage>(OnServerReceiveIntention);
            NetworkServer.RegisterHandler<StepConfirmMessage>(OnServerReceiveStepConfirm);
            NetworkServer.RegisterHandler<EndSessionMessage>(OnServerReceiveEndSession);
        }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            base.OnServerAddPlayer(conn);

            int playerId = conn.connectionId;

            if (_gameManager != null && _gameManager.IsSessionActive)
            {
                conn.Send(new GameNetworkMessage { type = GameMessageType.SessionState, payload = "1" });
                _gameManager.SendCurrentStep(conn);
            }

            Debug.Log($"[CustomNetworkManager] Player {playerId} connected.");
            OnPlayerJoined?.Invoke(playerId);
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            int playerId = conn.connectionId;

            Debug.Log($"[CustomNetworkManager] Player {playerId} disconnected.");
            OnPlayerLeft?.Invoke(playerId);

            base.OnServerDisconnect(conn);
        }

        [Server]
        public bool StartSession(SessionConfig config)
        {
            if (_gameManager == null)
            {
                Debug.LogError("[CustomNetworkManager] GameManager not found.");
                return false;
            }

            return _gameManager.StartSession(config);
        }

        private void OnServerReceiveIntention(NetworkConnectionToClient conn, IntentionMessage msg)
        {
            if (_gameManager == null) return;

            msg.intention.playerId = conn.connectionId;
            _gameManager.ProcessIntention(conn, msg.intention);
        }

        private void OnServerReceiveStepConfirm(NetworkConnectionToClient conn, StepConfirmMessage msg)
        {
            if (_gameManager == null) return;

            _gameManager.ProcessStepConfirm(conn, msg.stepIndex, msg.input);
        }

        private void OnServerReceiveEndSession(NetworkConnectionToClient conn, EndSessionMessage msg)
        {
            if (_gameManager == null) return;

            _gameManager.RequestEndSession();
        }
    }
}
