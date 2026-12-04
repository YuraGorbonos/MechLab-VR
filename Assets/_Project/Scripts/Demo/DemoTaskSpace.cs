using System;
using System.Linq;
using Mirror;
using SkillForge.Core;
using SkillForge.Networking;
using SkillForge.VR;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.InputSystem.Controls;


namespace SkillForge.Demo
{
    public class DemoTaskSpace : MonoBehaviour
    {
        [Serializable]
        private class TargetView
        {
            public string targetId;
            public Transform guide;
            public Transform installationGuide;
            public GameObject[] visuals;
        }

        [SerializeField] private TargetView[] _targets;
        [SerializeField] private ToolInteractionHandler _handTool;
        [SerializeField] private XRSocketInteractor _scannerDock;
        [SerializeField] private InteractableObject _scannerPort;
        [SerializeField] private Material _pointerMaterial;
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private Button _stepButton;
        [SerializeField] private Text _stepButtonLabel;
        [SerializeField] private Text _title;
        [SerializeField] private Text _hint;
        [SerializeField] private BrakeRepairRoute _brakeRoute;

        public event Action FinishRequested;
        public event Action<UpdateUIMessage> StepUpdated;
        public event Action<GameNetworkMessage> GameMessageReceived;

        private UpdateUIMessage _step;
        private bool _toolIntentionSent;
        private bool _canFinish;
        private XRGrabInteractable _handGrab;
        private StepPointer _pointer;

        private void Start()
        {
            _pointer = new StepPointer(_pointerMaterial, _outlineMaterial);
            if (_handTool != null) _handGrab = _handTool.GetComponent<XRGrabInteractable>();
            _scannerDock.socketActive = false;
            _scannerDock.hoverEntered.AddListener(OnScannerDockHovered);
            _scannerDock.selectEntered.AddListener(OnScannerDocked);
            if (_brakeRoute != null) _brakeRoute.Confirmed += ConfirmBrakeRoute;
            _stepButton.onClick.AddListener(OnStepButtonClicked);
            NetworkClient.RegisterHandler<UpdateUIMessage>(OnStep);
            NetworkClient.RegisterHandler<GameNetworkMessage>(OnGame);
            SetTitle("Ожидание запуска занятия");
        }

        private void OnDestroy()
        {
            if (_brakeRoute != null) _brakeRoute.Confirmed -= ConfirmBrakeRoute;
            if (_stepButton != null) _stepButton.onClick.RemoveListener(OnStepButtonClicked);
            if (_scannerDock != null)
            {
                _scannerDock.hoverEntered.RemoveListener(OnScannerDockHovered);
                _scannerDock.selectEntered.RemoveListener(OnScannerDocked);
            }

            _pointer?.Dispose();
            NetworkClient.UnregisterHandler<UpdateUIMessage>();
            NetworkClient.UnregisterHandler<GameNetworkMessage>();
        }

        private void Update()
        {
            if (CanPerform(StepInput.Shortcut) && TriggerPressed() &&
                (_brakeRoute == null || _brakeRoute.AllowsShortcut(Camera.main)))
            {
                NetworkMessageSender.SendStepConfirm(_step.stepIndex, StepInput.Shortcut);
            }

            PointAtCurrentStep();
        }

        private static bool TriggerPressed()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                return true;
            }
#endif

            foreach (var device in InputSystem.devices)
            {
                var trigger = device.TryGetChildControl<ButtonControl>("triggerPressed")
                              ?? device.TryGetChildControl<ButtonControl>("indexPressed");
                if (trigger != null && trigger.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private void PointAtCurrentStep()
        {
            if (_pointer == null || !_pointer.IsVisible)
            {
                return;
            }

            var target = GetPointTarget(out var label);
            if (target == null)
            {
                return;
            }

            var outlineTarget = IsScannerStep() ? GetGuide(_step.targetId) : target;
            var onTablet = _canFinish || _step.input == StepInput.TabletButton;
            _pointer.Point(target, label, outlineTarget, onTablet, Camera.main);
        }

        private Transform GetPointTarget(out string label)
        {
            label = _step.instruction;
            if (_canFinish || _step.input == StepInput.TabletButton)
            {
                return _stepButton.transform;
            }

            if (_brakeRoute != null)
            {
                var routeTarget = _brakeRoute.GetGuideTarget(out var routeLabel);
                if (routeTarget != null)
                {
                    label = routeLabel;
                    return routeTarget;
                }
            }

            if (IsScannerStep())
            {
                if (!_handGrab.isSelected)
                {
                    label = "Возьмите сканер";
                    return _handTool.transform;
                }

                label = "Зона подключения сканера";
            }

            return GetGuide(_step.targetId);
        }

        private Transform GetGuide(string targetId)
        {
            var target = Array.Find(_targets, view => view.targetId == targetId);
            if (target == null)
            {
                return null;
            }

            return target.guide.gameObject.activeInHierarchy ? target.guide : target.installationGuide;
        }

        private void OnStep(UpdateUIMessage message)
        {
            _step = message;
            _canFinish = false;
            _toolIntentionSent = false;
            _pointer.Reset();
            _scannerDock.socketActive = IsScannerStep() || _scannerDock.hasSelection;
            var hasStep = !string.IsNullOrEmpty(message.instruction);
            var hasButton = hasStep && message.input == StepInput.TabletButton;
            _stepButton.gameObject.SetActive(hasButton);
            _stepButtonLabel.text = message.buttonLabel;
            _pointer.SetVisible(hasStep);
            if (hasStep)
            {
                SetTitle($"Шаг {message.stepIndex + 1}. {message.instruction}");
                SetHint(message.hint);
            }

            ApplyVisuals(message.removedTargetIds);
            _brakeRoute?.SetStep(message.stepId);
            PointAtCurrentStep();
            StepUpdated?.Invoke(message);
        }

        private void OnGame(GameNetworkMessage message)
        {
            if (message.type == GameMessageType.Error)
            {
                SetHint(message.payload);
            }
            else if ((message.type == GameMessageType.SessionState && message.payload == "0") ||
                     message.type == GameMessageType.Report)
            {
                _step = default;
                _brakeRoute?.SetStep(null);
                _scannerDock.socketActive = _scannerDock.hasSelection;
                _pointer.Reset();
                _canFinish = FinishRequested != null;
                _stepButton.gameObject.SetActive(_canFinish);
                if (_canFinish)
                {
                    _stepButtonLabel.text = "Завершить сценарий";
                }
                _pointer.SetVisible(_canFinish);
                SetTitle("Смена завершена.");
                if (_canFinish)
                {
                    SetHint("Вернитесь к планшету и завершите сценарий.");
                }
                else if (message.type == GameMessageType.Report)
                {
                    SetHint("Отчёт сохранён: " + System.IO.Path.GetFileName(message.payload));
                }
            }

            GameMessageReceived?.Invoke(message);
        }

        private bool IsScannerStep()
        {
            return CanPerform(StepInput.HeldTool) && _step.targetId == _scannerPort.objectId;
        }

        private void OnScannerDockHovered(HoverEnterEventArgs args)
        {
            if (!IsScannerStep() || !ReferenceEquals(args.interactableObject, _handGrab) ||
                !_handGrab.isSelected || _scannerDock.hasSelection)
            {
                return;
            }

            var manager = _scannerDock.interactionManager;
            manager.SelectExit(_handGrab.interactorsSelecting[0], _handGrab);
            manager.SelectEnter((IXRSelectInteractor)_scannerDock, _handGrab);
        }

        private void OnScannerDocked(SelectEnterEventArgs args)
        {
            if (!IsScannerStep() || !ReferenceEquals(args.interactableObject, _handGrab) || _toolIntentionSent)
            {
                return;
            }

            _toolIntentionSent = true;
            _handGrab.interactionLayers = _scannerDock.interactionLayers;
            NetworkMessageSender.SendIntention(_handTool.CreateIntention(_scannerPort));
        }

        private bool CanPerform(StepInput input)
        {
            return _step.input == input && !string.IsNullOrEmpty(_step.instruction) &&
                   NetworkClient.isConnected;
        }

        private void ApplyVisuals(string[] removedTargetIds)
        {
            foreach (var target in _targets)
            {
                var visible = removedTargetIds == null || !removedTargetIds.Contains(target.targetId);
                foreach (var visual in target.visuals)
                {
                    visual.SetActive(visible);
                }
            }
        }

        private void ConfirmBrakeRoute()
        {
            if (CanPerform(StepInput.Shortcut))
            {
                NetworkMessageSender.SendStepConfirm(_step.stepIndex, StepInput.Shortcut);
            }
        }

        private void OnStepButtonClicked()
        {
            if (_canFinish)
            {
                FinishRequested?.Invoke();
            }
            else if (CanPerform(StepInput.TabletButton))
            {
                NetworkMessageSender.SendStepConfirm(_step.stepIndex, StepInput.TabletButton);
            }
        }

        private void SetTitle(string value)
        {
            if (_title != null) _title.text = value;
        }

        private void SetHint(string value)
        {
            if (_hint != null) _hint.text = value;
        }
    }
}
