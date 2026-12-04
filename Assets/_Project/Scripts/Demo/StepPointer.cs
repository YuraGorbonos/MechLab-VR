using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SkillForge.Demo
{
    // A floating arrow with a label over the current step's target, plus an outline on the target itself.
    public sealed class StepPointer : IDisposable
    {
        private const float HeightAboveTarget = 0.06f;
        private const float OffsetTowardPlayer = 0.2f;
        private const float HeightAboveButton = 0.25f;
        private const float BobAmplitude = 0.035f;
        private const float BobSpeed = 3f;
        private const float LabelHeight = 0.5f;
        private const float CanvasScale = 0.001f;
        private const int LabelFontSize = 36;

        private static readonly Color ArrowColor = new(1f, 0.78f, 0.12f, 1f);
        private static readonly Color LabelBackground = new(0.08f, 0.1f, 0.12f, 0.85f);
        private static readonly Color LabelColor = new(1f, 0.93f, 0.55f);

        private readonly Transform _arrow;
        private readonly Text _label;
        private readonly Material _material;
        private readonly Mesh _tipMesh;
        private readonly TargetOutline _outline;
        private Transform _target;
        private Transform _outlineTarget;
        private Renderer[] _targetRenderers = Array.Empty<Renderer>();

        public StepPointer(Material outlineMaterial)
        {
            _outline = new TargetOutline(outlineMaterial);
            _material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _material.SetColor("_BaseColor", ArrowColor);
            _arrow = new GameObject("StepPointer").transform;

            // Arrow geometry, in metres: a thin shaft with a cone tip pointing down at the target.
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(shaft.GetComponent<Collider>());
            shaft.name = "Shaft";
            shaft.transform.SetParent(_arrow, false);
            shaft.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            shaft.transform.localScale = new Vector3(0.025f, 0.06f, 0.025f);
            shaft.GetComponent<Renderer>().sharedMaterial = _material;

            _tipMesh = CreateCone(0.045f, 0.07f, 16);
            var tip = new GameObject("Tip", typeof(MeshFilter), typeof(MeshRenderer));
            tip.transform.SetParent(_arrow, false);
            tip.GetComponent<MeshFilter>().sharedMesh = _tipMesh;
            tip.GetComponent<MeshRenderer>().sharedMaterial = _material;

            _label = CreateLabel(_arrow);
            _arrow.gameObject.SetActive(false);
        }

        public bool IsVisible => _arrow.gameObject.activeSelf;

        public void SetVisible(bool visible)
        {
            _arrow.gameObject.SetActive(visible);
        }

        // Forgets the current target, so the next Point call rebuilds the label and the outline.
        public void Reset()
        {
            _target = null;
            _outlineTarget = null;
            _outline.Clear();
        }

        // aboveTarget hangs the arrow straight over the target without a label: used for the tablet button,
        // whose instruction is already shown next to it and must not be covered.
        public void Point(Transform target, string label, Transform outlineTarget, bool aboveTarget, Camera viewer)
        {
            if (outlineTarget != _outlineTarget)
            {
                _outlineTarget = outlineTarget;
                _outline.Show(outlineTarget != null
                    ? outlineTarget.GetComponentsInChildren<Renderer>(false)
                    : Array.Empty<Renderer>());
            }

            if (target != _target)
            {
                _target = target;
                _targetRenderers = target.GetComponentsInChildren<Renderer>(false);
                _label.text = label;
                _label.transform.parent.gameObject.SetActive(!aboveTarget);
            }

            var aim = TopOfTarget();

            // Otherwise hang the arrow on the player's side of the target so the car body does not hide it.
            var toPlayer = Vector3.zero;
            if (viewer != null)
            {
                toPlayer = viewer.transform.position - aim;
                toPlayer.y = 0f;
                toPlayer = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.zero;
            }

            var offset = aboveTarget
                ? Vector3.up * HeightAboveButton
                : toPlayer * OffsetTowardPlayer + Vector3.up * HeightAboveTarget;
            _arrow.position = aim + offset + Vector3.up * (Mathf.Sin(Time.time * BobSpeed) * BobAmplitude);
            if (toPlayer != Vector3.zero)
            {
                _arrow.rotation = Quaternion.LookRotation(-toPlayer);
            }
        }

        public void Dispose()
        {
            _outline.Dispose();
            if (_arrow != null)
            {
                Object.Destroy(_arrow.gameObject);
            }

            Object.Destroy(_material);
            Object.Destroy(_tipMesh);
        }

        private Vector3 TopOfTarget()
        {
            if (_targetRenderers.Length == 0)
            {
                return _target.position;
            }

            var bounds = _targetRenderers[0].bounds;
            for (var i = 1; i < _targetRenderers.Length; i++)
            {
                bounds.Encapsulate(_targetRenderers[i].bounds);
            }

            return bounds.center + Vector3.up * bounds.extents.y;
        }

        private static Text CreateLabel(Transform arrow)
        {
            var canvasObject = new GameObject("StepLabel");
            canvasObject.transform.SetParent(arrow, false);
            canvasObject.transform.localPosition = new Vector3(0f, LabelHeight, 0f);
            canvasObject.transform.localScale = Vector3.one * CanvasScale;
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 130f);
            var background = canvasObject.AddComponent<Image>();
            background.color = LabelBackground;
            background.raycastTarget = false;

            var textObject = new GameObject("Text");
            textObject.transform.SetParent(canvasObject.transform, false);
            textObject.AddComponent<RectTransform>().sizeDelta = new Vector2(600f, 120f);
            var text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = LabelFontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = LabelColor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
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
    }
}
