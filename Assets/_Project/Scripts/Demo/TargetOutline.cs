using System.Collections.Generic;
using UnityEngine;

namespace SkillForge.Demo
{
    // Inverted hull: an extra material slot makes a single-submesh renderer draw once more with the outline shader.
    // While outlined, a MeshFilter shows a copy whose UV3 holds welded normals, so the hull does not split at hard edges.
    public class TargetOutline : System.IDisposable
    {
        private const int SmoothNormalChannel = 3;
        private const float MaxCornerScale = 3f;

        private readonly Material _material;
        private readonly List<(Renderer renderer, Material[] materials)> _outlined = new();
        private readonly List<(MeshFilter filter, Mesh mesh)> _swapped = new();
        private readonly Dictionary<Mesh, Mesh> _smoothCopies = new();

        public TargetOutline(Material material)
        {
            _material = material;
        }

        public void Show(Renderer[] renderers)
        {
            Clear();
            if (_material == null)
            {
                return;
            }

            foreach (var renderer in renderers)
            {
                if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
                {
                    continue;
                }

                if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                {
                    var copy = GetSmoothCopy(filter.sharedMesh);
                    if (copy != null)
                    {
                        _swapped.Add((filter, filter.sharedMesh));
                        filter.sharedMesh = copy;
                    }
                }

                var materials = renderer.sharedMaterials;
                _outlined.Add((renderer, materials));
                var withOutline = new Material[materials.Length + 1];
                materials.CopyTo(withOutline, 0);
                withOutline[materials.Length] = _material;
                renderer.sharedMaterials = withOutline;
            }
        }

        public void Clear()
        {
            foreach (var (renderer, materials) in _outlined)
            {
                if (renderer != null)
                {
                    renderer.sharedMaterials = materials;
                }
            }

            foreach (var (filter, mesh) in _swapped)
            {
                if (filter != null)
                {
                    filter.sharedMesh = mesh;
                }
            }

            _outlined.Clear();
            _swapped.Clear();
        }

        public void Dispose()
        {
            Clear();
            foreach (var copy in _smoothCopies.Values)
            {
                if (copy != null)
                {
                    Object.Destroy(copy);
                }
            }

            _smoothCopies.Clear();
        }

        private Mesh GetSmoothCopy(Mesh source)
        {
            if (_smoothCopies.TryGetValue(source, out var copy))
            {
                return copy;
            }

            if (!source.isReadable)
            {
                // The shader falls back to the vertex normal, which can split at hard edges.
                Debug.LogWarning($"TargetOutline: mesh '{source.name}' is not readable, outline may split at hard edges.");
                _smoothCopies[source] = null;
                return null;
            }

            copy = Object.Instantiate(source);
            copy.name = source.name + " (outline)";
            copy.SetUVs(SmoothNormalChannel, BuildSmoothNormals(source));
            _smoothCopies[source] = copy;
            return copy;
        }

        // Vertices at one position get one direction. Its length lets every adjoining face move out by the full width.
        private static List<Vector3> BuildSmoothNormals(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var cell = Mathf.Max(mesh.bounds.size.magnitude * 1e-5f, 1e-7f);
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i] / cell;
                var key = new Vector3Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y), Mathf.RoundToInt(v.z));
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new List<int>();
                    groups.Add(key, group);
                }

                group.Add(i);
            }

            var result = new List<Vector3>(new Vector3[vertices.Length]);
            foreach (var group in groups.Values)
            {
                var sum = Vector3.zero;
                foreach (var i in group)
                {
                    sum += normals[i];
                }

                var direction = sum.normalized;
                var minDot = 1f;
                foreach (var i in group)
                {
                    minDot = Mathf.Min(minDot, Vector3.Dot(direction, normals[i]));
                }

                var smooth = direction * Mathf.Min(1f / Mathf.Max(minDot, 1f / MaxCornerScale), MaxCornerScale);
                foreach (var i in group)
                {
                    result[i] = smooth;
                }
            }

            return result;
        }
    }
}
