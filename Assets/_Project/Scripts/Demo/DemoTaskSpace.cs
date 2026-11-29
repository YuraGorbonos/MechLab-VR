using System;
using System.Linq;
using Mirror;
using SkillForge.Core;
using SkillForge.Networking;
using SkillForge.VR;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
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
        [SerializeField] private Transform _boardMount;
        [SerializeField] private ToolInteractionHandler _handTool;
        [SerializeField] private Material _outlineMaterial;

        public event Action<UpdateUIMessage> StepUpdated;
        public event Action<GameNetworkMessage> GameMessageReceived;

        private UpdateUIMessage _step;
        private bool _toolIntentionSent;
        private Button _stepButton;
        private Text _stepButtonLabel;
        private Text _title;
        private Text _hint;
        private Transform _arrow;
        private Text _arrowLabel;
        private XRGrabInteractable _handGrab;
        private TargetOutline _outline;
        private Transform _pointTarget;
        private Renderer[] _pointRenderers = Array.Empty<Renderer>();

        private void Start()
        {
            _outline = new TargetOutline(_outlineMaterial);
            if (_handTool != null) _handGrab = _handTool.GetComponent<XRGrabInteractable>();
            BuildBoard();
            CreatePointer();
            _arrow.gameObject.SetActive(false);
            NetworkClient.RegisterHandler<UpdateUIMessage>(OnStep);
            NetworkClient.RegisterHandler<GameNetworkMessage>(OnGame);
            SetTitle("Ожидание запуска занятия");
        }

        private void OnDestroy()
        {
            _outline?.Clear();
            NetworkClient.UnregisterHandler<UpdateUIMessage>();
            NetworkClient.UnregisterHandler<GameNetworkMessage>();

            if (_arrow != null)
            {
                Destroy(_arrow.gameObject);
            }
        }

private void Update()
{
    if (CanPerform(StepInput.Shortcut) && TriggerPressed())
    {
        NetworkMessageSender.SendIntention(_step.intention);
    }

    if (_handTool != null && !_toolIntentionSent &&
        XRInputModalityManager.currentInputMode.Value == XRInputModalityManager.InputMode.TrackedHand)
    {
        TryUseTool(_handTool);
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

    if (target != _pointTarget)
    {
        _pointTarget = target;
        _pointRenderers = target.GetComponentsInChildren<Renderer>(false);
        _outline.Show(_pointRenderers);
        _arrowLabel.text = label;
        // The tablet already shows the instruction next to its button.
        _arrowLabel.transform.parent.gameObject.SetActive(_step.input != StepInput.TabletButton);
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
    var onTablet = _step.input == StepInput.TabletButton;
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
    if (_step.input == StepInput.TabletButton)
    {
        return _stepButton.transform;
    }

    if (_step.input == StepInput.HeldTool && _handGrab != null)
    {
        if (!_handGrab.isSelected)
        {
            label = "Диагностический сканер\nВозьмите его";
            return _handTool.transform;
        }

        label = "Поднесите сканер к разъёму";
    }

    return GetGuide(_step.intention.targetObject);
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
            _toolIntentionSent = false;
            _pointTarget = null;
            var hasStep = !string.IsNullOrEmpty(message.intention.action);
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
                _pointTarget = null;
                _outline.Clear();
                _stepButton.gameObject.SetActive(false);
                _arrow.gameObject.SetActive(false);
                SetTitle("Смена завершена.");
                if (message.type == "report")
                {
                    SetHint("Отчёт сохранён: " + System.IO.Path.GetFileName(message.payload));
                }
            }

            GameMessageReceived?.Invoke(message);
        }

        public void TryUseTool(ToolInteractionHandler tool)
        {
            if (CanPerform(StepInput.HeldTool) && tool.TryInteract(out var intention) &&
                intention.targetObject == _step.intention.targetObject)
            {
                intention.intentType = _step.intention.intentType;
                intention.action = _step.intention.action;
                NetworkMessageSender.SendIntention(intention);
                _toolIntentionSent = true;
            }
        }

        private bool CanPerform(StepInput input)
        {
            return _step.input == input && !string.IsNullOrEmpty(_step.intention.action) &&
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

        private void BuildBoard()
        {
            var canvasObject = new GameObject("TaskBoard");
            canvasObject.transform.SetParent(_boardMount, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rect = canvas.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(900f, 420f);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(canvasObject.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.08f, 0.1f, 0.12f, 0.92f);
            image.raycastTarget = false;

            _title = CreateText(panel.transform, "Title", new Vector2(0f, 40f), 40);
            _hint = CreateText(panel.transform, "Hint", new Vector2(0f, -120f), 26);
            _hint.color = new Color(0.95f, 0.78f, 0.35f);

            var buttonObject = new GameObject("StepButton");
            buttonObject.transform.SetParent(panel.transform, false);
            var buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(460f, 78f);
            buttonRect.anchoredPosition = new Vector2(0f, -40f);
            var buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.16f, 0.34f, 0.48f);
            _stepButton = buttonObject.AddComponent<Button>();
            _stepButton.targetGraphic = buttonImage;
            _stepButton.onClick.AddListener(OnStepButtonClicked);
            _stepButtonLabel = CreateText(buttonObject.transform, "Label", Vector2.zero, 32);
            buttonObject.SetActive(false);
        }

        private void OnStepButtonClicked()
        {
            if (CanPerform(StepInput.TabletButton))
            {
                NetworkMessageSender.SendIntention(_step.intention);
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
