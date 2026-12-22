using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NihongoRide.Editor
{
    public static class VehicleGeometryAudit
    {
        [MenuItem("Nihongo Ride/Audit selected vehicle")]
        public static void Audit()
        {
            var root = Selection.activeGameObject;
            if (root == null || !root.scene.IsValid())
            {
                Debug.LogWarning("Select the vehicle instance in Hierarchy.");
                return;
            }
            var report = new StringBuilder();
            report.AppendLine("Vehicle: " + root.name);
            report.AppendLine("World rotation: " + root.transform.eulerAngles);
            report.AppendLine("World scale: " + root.transform.lossyScale);
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds total = default;
            bool initialized = false;
            long triangles = 0;
            foreach (var renderer in renderers)
            {
                var b = renderer.bounds;
                if (!initialized) { total = b; initialized = true; }
                else total.Encapsulate(b);
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh :
                    (renderer as SkinnedMeshRenderer)?.sharedMesh;
                long count = 0;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i) == MeshTopology.Triangles)
                            count += mesh.GetIndexCount(i) / 3;
                triangles += count;
                foreach (var mat in renderer.sharedMaterials)
                    if (mat != null && materials.Add(mat))
                        foreach (var property in mat.GetTexturePropertyNames())
                        {
                            var texture = mat.GetTexture(property);
                            if (texture != null) textures.Add(texture);
                        }
                report.AppendLine(PathOf(renderer.transform, root.transform)
                    + " | center relative to root position " + (b.center - root.transform.position).ToString("F4")
                    + " | world AABB size " + b.size.ToString("F4")
                    + " | triangles " + count);
            }
            report.AppendLine("World AABB size: " + total.size.ToString("F4"));
            report.AppendLine("World AABB min: " + total.min.ToString("F4"));
            report.AppendLine("Renderers: " + renderers.Length + "; triangles: " + triangles
                + "; unique materials: " + materials.Count + "; unique textures: " + textures.Count);
            foreach (var texture in textures)
                report.AppendLine("Texture: " + texture.name + " " + texture.width + "x" + texture.height);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../local-reports/vehicle-audit.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, report.ToString());
            Debug.Log("Vehicle audit saved: " + path);
        }

        private static string PathOf(Transform node, Transform root)
        {
            var path = node.name + "[" + node.GetSiblingIndex() + "]";
            while (node != root && node.parent != null)
            {
                node = node.parent;
                path = node.name + "[" + node.GetSiblingIndex() + "]/" + path;
            }
            return path;
        }
    }
}
