using System.Collections.Generic;
using UnityEngine;

namespace SkillForge.Demo
{
    // Inverted hull: an extra material slot makes a single-submesh renderer draw once more with the outline shader.
    public class TargetOutline
    {
        private readonly Material _material;
        private readonly List<(Renderer renderer, Material[] materials)> _outlined = new();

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

            _outlined.Clear();
        }
    }
}
