using UnityEditor;
using UnityEngine;

namespace SkillForge.EditorTools
{
    // brake_caliper in BrakeAssembly.fbx is exported inside out: Lit culls its outer faces and the outline hull covers it.
    public class BrakeAssemblyImportFix : AssetPostprocessor
    {
        private const string ModelPath = "Assets/_Project/Art/Brake/BrakeAssembly.fbx";
        private const string InvertedMesh = "brake_caliper";

        private void OnPostprocessModel(GameObject root)
        {
            if (assetPath != ModelPath)
            {
                return;
            }

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || mesh.name != InvertedMesh)
                {
                    continue;
                }

                var normals = mesh.normals;
                for (var i = 0; i < normals.Length; i++)
                {
                    normals[i] = -normals[i];
                }

                mesh.normals = normals;
                for (var sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var triangles = mesh.GetTriangles(sub);
                    for (var i = 0; i < triangles.Length; i += 3)
                    {
                        (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                    }

                    mesh.SetTriangles(triangles, sub);
                }

                mesh.RecalculateTangents();
            }
        }
    }
}
