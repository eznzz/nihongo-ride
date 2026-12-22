using System;
using System.Collections.Generic;
using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    // Editor-only workflow, runtime-generated geometry (no generated asset dependencies).
    public sealed class MountainRoadProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] int seed = MountainRoad.SeedDefault;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> chunks = new List<GameObject>();
        Material shoulder;
        public void SetMaterial(Material material) { asphalt = material; }

        void Start()
        {
            try { BuildAndCheck(); }
            catch (Exception ex) { Debug.LogError("MOUNTAIN ROAD GEOMETRY TEST FAILED\n" + ex, this); }
        }

        void BuildAndCheck()
        {
            if (asphalt == null) throw new InvalidOperationException("Technical asphalt material missing.");
            var road = new MountainRoad(seed);
            shoulder = new Material(asphalt) { name = "Diagnostic shoulder" };
            shoulder.SetColor("_BaseColor", new Color(.36f,.31f,.23f));
            shoulder.SetFloat("_Smoothness", .1f);
            float maxGap = 0, maxNormalAngle = 0, maxUvGap = 0, minNormalY = 1;
            int vertices = 0, triangles = 0, rayCount = 0;
            double curvature = 0, grade = 0, crossfall = 0;
            for (int r = 0; r <= road.LastRow; r++)
            {
                var st = road[r];
                curvature = Math.Max(curvature, Math.Abs(st.Curvature));
                grade = Math.Max(grade, Math.Abs(st.Grade));
                crossfall = Math.Max(crossfall, Math.Abs(st.Crossfall));
            }
            for (int i = 0; i < road.ChunkCount; i++)
            {
                var mesh = MountainRoadMesh.Build(road, i);
                meshes.Add(mesh);
                var go = new GameObject(mesh.name);
                chunks.Add(go);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { asphalt, shoulder };
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                vertices += mesh.vertexCount;
                triangles += (int)((mesh.GetIndexCount(0) + mesh.GetIndexCount(1)) / 3);
                var v = mesh.vertices; var n = mesh.normals; var u = mesh.uv;
                foreach (var normal in n) minNormalY = Mathf.Min(minNormalY, normal.y);
                if (i == 0) continue;
                var previous = meshes[i-1];
                var pv = previous.vertices; var pn = previous.normals; var pu = previous.uv;
                for (int c = 0; c < MountainRoadMesh.Columns; c++)
                {
                    int end = pv.Length - MountainRoadMesh.Columns + c;
                    var p = chunks[i-1].transform.TransformPoint(pv[end]);
                    var q = go.transform.TransformPoint(v[c]);
                    maxGap = Mathf.Max(maxGap, Vector3.Distance(p,q));
                    maxNormalAngle = Mathf.Max(maxNormalAngle, Vector3.Angle(pn[end],n[c]));
                    maxUvGap = Mathf.Max(maxUvGap, Vector2.Distance(pu[end],u[c]));
                }
            }
            Physics.SyncTransforms();
            float maxRayError = 0;
            // Each chunk boundary and both sides of it, across both lanes and shoulders.
            // Test exactly the rendered surface with the generated MeshColliders.
            for (int i = 1; i < road.ChunkCount; i++)
            {
                int row = i * MountainRoad.RowsPerChunk;
                foreach (float t in new[] { -.1f, 0f, .1f })
                foreach (double offset in new[] { -3.75, -1.625, 1.625, 3.75 })
                {
                    int next = row + (t < 0 ? -1 : 1);
                    var p = Vector3.Lerp(MountainRoadMesh.Point(road,row,offset),
                        MountainRoadMesh.Point(road,next,offset), Mathf.Abs(t));
                    var world = transform.TransformPoint(p);
                    if (!Physics.Raycast(world + Vector3.up * 2, Vector3.down, out var hit, 4)
                        || !hit.collider.transform.IsChildOf(transform))
                        throw new InvalidOperationException($"Missing road collider at seam {i}, offset {offset}, row parameter {t}");
                    maxRayError = Mathf.Max(maxRayError, Mathf.Abs(hit.point.y-world.y));
                    rayCount++;
                }
            }
            bool pass = maxGap <= .001f && maxNormalAngle <= .1f && maxUvGap <= .001f
                && minNormalY > .98f && maxRayError <= .03f
                && curvature <= MountainRoad.MaxCurvature && grade <= MountainRoad.MaxGrade
                && crossfall <= MountainRoad.MaxCrossfall
                && vertices == road.ChunkCount * (MountainRoad.RowsPerChunk + 1) * MountainRoadMesh.Columns
                && triangles == road.ChunkCount * MountainRoad.RowsPerChunk * 8;
            string report = $"Length m: {road.LengthMetres}; chunks: {road.ChunkCount}; vertices: {vertices}; triangles: {triangles}\n" +
                $"Max curvature 1/m: {curvature:F5}; grade: {grade:P2}; crossfall: {crossfall:P2}\n" +
                $"Max seam gap m: {maxGap:F6}; normal angle deg: {maxNormalAngle:F5}; UV gap: {maxUvGap:F6}\n" +
                $"Minimum normal Y: {minNormalY:F5}; collider rays: {rayCount}; max height error m: {maxRayError:F6}";
            if (pass) Debug.Log("MOUNTAIN ROAD GEOMETRY TEST PASSED\n"+report,this);
            else Debug.LogError("MOUNTAIN ROAD GEOMETRY TEST FAILED\n"+report,this);
        }
        void OnDestroy()
        {
            foreach (var go in chunks) if (go != null) Destroy(go);
            foreach (var mesh in meshes) if (mesh != null) Destroy(mesh);
            if (shoulder != null) Destroy(shoulder);
        }
    }
}
