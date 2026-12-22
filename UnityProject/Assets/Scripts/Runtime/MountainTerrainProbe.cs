using System;
using System.Collections.Generic;
using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    public sealed class MountainTerrainProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] int seed = MountainRoad.SeedDefault;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> objects = new List<GameObject>();
        readonly HashSet<Collider> roadColliders = new HashSet<Collider>();
        readonly HashSet<Collider> terrainColliders = new HashSet<Collider>();
        Material shoulder, soil;
        public void SetMaterial(Material material) { asphalt=material; }

        void Start()
        {
            try { BuildAndCheck(); }
            catch(Exception ex) { Debug.LogError("MOUNTAIN TERRAIN TEST FAILED\n"+ex,this); }
        }
        Material DiagnosticMaterial(string label, Color color)
        {
            var material = new Material(asphalt) { name=label };
            material.SetColor("_BaseColor",color); material.SetFloat("_Smoothness",.08f);
            return material;
        }
        MeshCollider AddSurface(Mesh mesh, Material[] materials)
        {
            meshes.Add(mesh);
            var go = new GameObject(mesh.name); objects.Add(go);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=materials;
            var collider=go.AddComponent<MeshCollider>(); collider.sharedMesh=mesh;
            return collider;
        }
        void BuildAndCheck()
        {
            if(asphalt==null) throw new InvalidOperationException("Technical asphalt material missing.");
            var road=new MountainRoad(seed);
            shoulder=DiagnosticMaterial("Diagnostic shoulder",new Color(.39f,.32f,.23f));
            soil=DiagnosticMaterial("Diagnostic terrain",new Color(.24f,.32f,.21f));
            var roadMaterials=new[]{asphalt,shoulder}; var terrainMaterials=new[]{soil};
            const int rows=MountainRoad.RowsPerChunk, cols=MountainTerrainMesh.ColumnsPerRow;
            float edgeGap=0, edgeAngle=0, edgeUv=0, seamGap=0, seamAngle=0, seamUv=0;
            float minArea=float.PositiveInfinity, minNormal=1, maxHitError=0;
            double minJacobian=1;
            int vertices=0, triangles=0, rays=0;
            Vector3[] prevV=null, prevN=null; Vector2[] prevU=null;
            for(int chunk=0;chunk<road.ChunkCount;chunk++)
            {
                var rm=MountainRoadMesh.Build(road,chunk);
                var tm=MountainTerrainMesh.Build(road,chunk,seed);
                roadColliders.Add(AddSurface(rm,roadMaterials));
                terrainColliders.Add(AddSurface(tm,terrainMaterials));
                var rv=rm.vertices; var rn=rm.normals; var ru=rm.uv;
                var tv=tm.vertices; var tn=tm.normals; var tu=tm.uv;
                for(int r=0;r<=rows;r++)
                {
                    int l=r*cols+MountainTerrain.Columns-1, right=r*cols+MountainTerrain.Columns;
                    int rl=r*MountainRoadMesh.Columns, rr=rl+MountainRoadMesh.Columns-1;
                    edgeGap=Mathf.Max(edgeGap,Vector3.Distance(rv[rl],tv[l]),Vector3.Distance(rv[rr],tv[right]));
                    edgeAngle=Mathf.Max(edgeAngle,Vector3.Angle(rn[rl],tn[l]),Vector3.Angle(rn[rr],tn[right]));
                    edgeUv=Mathf.Max(edgeUv,Vector2.Distance(ru[rl],tu[l]),Vector2.Distance(ru[rr],tu[right]));
                    minJacobian=Math.Min(minJacobian,1-MountainTerrain.OuterOffset*Math.Abs(road[chunk*rows+r].Curvature));
                }
                if(prevV!=null)
                {
                    for(int c=0;c<cols;c++)
                    {
                        int last=prevV.Length-cols+c;
                        seamGap=Mathf.Max(seamGap,Vector3.Distance(prevV[last],tv[c]));
                        seamAngle=Mathf.Max(seamAngle,Vector3.Angle(prevN[last],tn[c]));
                        seamUv=Mathf.Max(seamUv,Vector2.Distance(prevU[last],tu[c]));
                    }
                }
                prevV=tv; prevN=tn; prevU=tu;
                foreach(var n in tn) minNormal=Mathf.Min(minNormal,n.y);
                var indices=tm.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var cross=Vector3.Cross(tv[indices[i+1]]-tv[indices[i]],tv[indices[i+2]]-tv[indices[i]]);
                    minArea=Mathf.Min(minArea,cross.y*.5f);
                }
                vertices+=tm.vertexCount; triangles+=indices.Length/3;
            }
            Physics.SyncTransforms();
            // The samples sit on actual triangle edges at station rows. Check both
            // shoulder/soil contacts and the two hillsides at every interior seam and chunk centre.
            for(int r=rows/2;r<road.LastRow;r+=rows/2)
            {
                foreach(int side in new[]{-1,1})
                {
                    var edge=MountainTerrainMesh.Point(road,r,side,0,seed);
                    var close=MountainTerrainMesh.Point(road,r,side,.75,seed);
                    var inside=MountainRoadMesh.Point(road,r,side*(MountainTerrain.Edge-.15));
                    Ray(inside,-1,ref rays,ref maxHitError);
                    Ray(edge,0,ref rays,ref maxHitError);
                    Ray(Vector3.Lerp(edge,close,.2f),1,ref rays,ref maxHitError);
                    Ray(MountainTerrainMesh.Point(road,r,side,6,seed),1,ref rays,ref maxHitError);
                    Ray(MountainTerrainMesh.Point(road,r,side,13,seed),1,ref rays,ref maxHitError);
                }
            }
            bool pass=edgeGap<=.001f&&edgeAngle<=.1f&&edgeUv<=.001f
                &&seamGap<=.001f&&seamAngle<=.1f&&seamUv<=.001f
                &&minArea>.001f&&minNormal>.6f&&minJacobian>=.3999&&maxHitError<=.03f
                &&vertices==road.ChunkCount*(rows+1)*cols
                &&triangles==road.ChunkCount*rows*2*(MountainTerrain.Columns-1)*2
                &&rays==(road.ChunkCount*2-1)*10;
            string report=$"Length m: {road.LengthMetres}; chunks: {road.ChunkCount}; near corridor width m: {MountainTerrain.OuterOffset*2}\n"+
                $"Terrain vertices: {vertices}; triangles: {triangles}; min projected triangle area m²: {minArea:F5}; min normal Y: {minNormal:F5}\n"+
                $"Road/terrain gap m: {edgeGap:F6}; normal angle deg: {edgeAngle:F5}; UV gap: {edgeUv:F6}\n"+
                $"Terrain chunk gap m: {seamGap:F6}; normal angle deg: {seamAngle:F5}; UV gap: {seamUv:F6}\n"+
                $"Min offset Jacobian: {minJacobian:F5}; collider rays: {rays}; max height error m: {maxHitError:F6}";
            if(pass) Debug.Log("MOUNTAIN TERRAIN TEST PASSED\n"+report,this);
            else Debug.LogError("MOUNTAIN TERRAIN TEST FAILED\n"+report,this);
        }
        void Ray(Vector3 local,int expected,ref int rays,ref float maxError)
        {
            var world=transform.TransformPoint(local);
            if(!Physics.Raycast(world+Vector3.up*25,Vector3.down,out var hit,50))
                throw new InvalidOperationException("Missing terrain/road collider at "+world);
            bool road=roadColliders.Contains(hit.collider), terrain=terrainColliders.Contains(hit.collider);
            if((expected==-1&&!road)||(expected==1&&!terrain)||(expected==0&&!road&&!terrain))
                throw new InvalidOperationException($"Unexpected collider at {world}: {hit.collider.name}");
            maxError=Mathf.Max(maxError,Mathf.Abs(hit.point.y-world.y)); rays++;
        }
        void OnDestroy()
        {
            foreach(var go in objects) if(go!=null) Destroy(go);
            foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh);
            if(shoulder!=null) Destroy(shoulder); if(soil!=null) Destroy(soil);
        }
    }
}
