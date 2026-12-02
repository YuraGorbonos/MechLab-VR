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
        private Transform _arrow;
        private Text _arrowLabel;
        private XRGrabInteractable _handGrab;
        private TargetOutline _outline;
        private Transform _pointTarget;
        private Transform _outlineTarget;
        private Renderer[] _pointRenderers = Array.Empty<Renderer>();

        private void Start()
        {
            _outline = new TargetOutline(_outlineMaterial);
            if (_handTool != null) _handGrab = _handTool.GetComponent<XRGrabInteractable>();
            _scannerDock.socketActive = false;
            _scannerDock.hoverEntered.AddListener(OnScannerDockHovered);
            _scannerDock.selectEntered.AddListener(OnScannerDocked);
            if (_brakeRoute != null) _brakeRoute.Confirmed += ConfirmBrakeRoute;
            _stepButton.onClick.AddListener(OnStepButtonClicked);
            CreatePointer();
            _arrow.gameObject.SetActive(false);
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

            _outline?.Dispose();
            NetworkClient.UnregisterHandler<UpdateUIMessage>();
            NetworkClient.UnregisterHandler<GameNetworkMessage>();

            if (_arrow != null)
            {
                Destroy(_arrow.gameObject);
            }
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
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                return true;
            }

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

        private void CreatePointer()
        {
            var glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            glow.SetColor("_BaseColor", new Color(1f, 0.78f, 0.12f, 1f));
            _arrow = new GameObject("StepPointer").transform;

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(shaft.GetComponent<Collider>());
            shaft.name = "Shaft";
            shaft.transform.SetParent(_arrow, false);
            shaft.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            shaft.transform.localScale = new Vector3(0.025f, 0.06f, 0.025f);
            shaft.GetComponent<Renderer>().sharedMaterial = glow;

            var tip = new GameObject("Tip", typeof(MeshFilter), typeof(MeshRenderer));
            tip.transform.SetParent(_arrow, false);
            tip.GetComponent<MeshFilter>().sharedMesh = CreateCone(0.045f, 0.07f, 16);
            tip.GetComponent<MeshRenderer>().sharedMaterial = glow;

            var canvasObject = new GameObject("StepLabel");
            canvasObject.transform.SetParent(_arrow, false);
            canvasObject.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            canvasObject.transform.localScale = Vector3.one * 0.001f;
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 130f);
            var background = canvasObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.1f, 0.12f, 0.85f);
            background.raycastTarget = false;
            _arrowLabel = CreateText(canvasObject.transform, "Text", Vector2.zero, 36);
            _arrowLabel.rectTransform.sizeDelta = new Vector2(600f, 120f);
            _arrowLabel.color = new Color(1f, 0.93f, 0.55f);
        }

        private static Mesh CreateCone(float radius, float height, int segments)
        {
            var vertices = new Vector3[segments + 2];
            vertices[1] = new Vector3(0f, height, 0f);
            var triangles = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                vertices[i + 2] = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                var a = i + 2;
                var b = (i + 1) % segments + 2;
                triangles[i * 6] = 0;
                triangles[i * 6 + 1] = a;
                triangles[i * 6 + 2] = b;
                triangles[i * 6 + 3] = 1;
                triangles[i * 6 + 4] = b;
                triangles[i * 6 + 5] = a;
            }

            var mesh = new Mesh { name = "StepPointerTip", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        private void PointAtCurrentStep()
        {
            if (_arrow == null || !_arrow.gameObject.activeSelf)
            {
                return;
            }

            var target = GetPointTarget(out var label);
            if (target == null)
            {
                return;
            }

            var outlineTarget = IsScannerStep() ? GetGuide(_step.targetId) : target;
            if (outlineTarget != _outlineTarget)
            {
                _outlineTarget = outlineTarget;
                _outline.Show(outlineTarget != null
                    ? outlineTarget.GetComponentsInChildren<Renderer>(false)
                    : Array.Empty<Renderer>());
            }

            if (target != _pointTarget)
            {
                _pointTarget = target;
                _pointRenderers = target.GetComponentsInChildren<Renderer>(false);
                _arrowLabel.text = label;
                // The tablet already shows the instruction next to its button.
                _arrowLabel.transform.parent.gameObject.SetActive(!_canFinish && _step.input != StepInput.TabletButton);
            }

            var aim = target.position;
            if (_pointRenderers.Length > 0)
            {
                var bounds = _pointRenderers[0].bounds;
                for (var i = 1; i < _pointRenderers.Length; i++)
                {
                    bounds.Encapsulate(_pointRenderers[i].bounds);
                }

                aim = bounds.center + Vector3.up * bounds.extents.y;
            }

            // Hang the arrow on the player's side of the target so the car body does not hide it.
            // Above the tablet button instead, so the arrow does not cover the tablet text.
            var onTablet = _canFinish || _step.input == StepInput.TabletButton;
            var toPlayer = Vector3.zero;
            var camera = Camera.main;
            if (camera != null)
            {
                toPlayer = camera.transform.position - aim;
                toPlayer.y = 0f;
                toPlayer = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.zero;
            }

            var offset = onTablet ? Vector3.up * 0.25f : toPlayer * 0.2f + Vector3.up * 0.06f;
            var tip = aim + offset + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.035f);
            _arrow.position = tip;
            if (toPlayer != Vector3.zero)
            {
                _arrow.rotation = Quaternion.LookRotation(-toPlayer);
            }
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
            _pointTarget = null;
            _outlineTarget = null;
            _outline.Clear();
            _scannerDock.socketActive = IsScannerStep() || _scannerDock.hasSelection;
            var hasStep = !string.IsNullOrEmpty(message.instruction);
            var hasButton = hasStep && message.input == StepInput.TabletButton;
            _stepButton.gameObject.SetActive(hasButton);
            _stepButtonLabel.text = message.buttonLabel;
            _arrow.gameObject.SetActive(hasStep);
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
            if (message.type == "error")
            {
                SetHint(message.payload);
            }
            else if ((message.type == "session_state" && message.payload == "0") || message.type == "report")
            {
                _step = default;
                _brakeRoute?.SetStep(null);
                _scannerDock.socketActive = _scannerDock.hasSelection;
                _pointTarget = null;
                _outlineTarget = null;
                _outline.Clear();
                _canFinish = FinishRequested != null;
                _stepButton.gameObject.SetActive(_canFinish);
                if (_canFinish)
                {
                    _stepButtonLabel.text = "Завершить сценарий";
                }
                _arrow.gameObject.SetActive(_canFinish);
                SetTitle("Смена завершена.");
                if (_canFinish)
                {
                    SetHint("Вернитесь к планшету и завершите сценарий.");
                }
                else if (message.type == "report")
                {
                    SetHint("Отчёт сохранён: " + System.IO.Path.GetFileName(message.payload));
                }
            }

            GameMessageReceived?.Invoke(message);
        }

        private bool IsScannerStep()
        {
            return CanPerform(StepInput.HeldTool) && _step.targetId == _scannerPort.GetTargetObjectId();
        }

        private void OnScannerDockHovered(HoverEnterEventArgs args)
        {
            if (!IsScannerStep() || args.interactableObject != _handGrab ||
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
            if (!IsScannerStep() || args.interactableObject != _handGrab || _toolIntentionSent)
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

        private static Text CreateText(Transform parent, string name, Vector2 position, int size)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            var textRect = textObject.AddComponent<RectTransform>();
            textRect.sizeDelta = new Vector2(840f, 180f);
            textRect.anchoredPosition = position;
            var text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.94f, 0.96f, 0.94f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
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
