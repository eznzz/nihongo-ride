using System;
using System.Collections;
using System.Collections.Generic;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Geometry acceptance only. Draws an indexed hairpin on one shared
    // mountain surface; no final atmosphere, vegetation, ride or Web profiling.
    public sealed class WorldMountainProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        struct TileEntry
        {
            public WorldTerrainTile Data;
            public MeshCollider Collider;
            public Vector3[] Vertices,Normals;
        }
        readonly Dictionary<(long,long),TileEntry> tiles=new Dictionary<(long,long),TileEntry>();
        readonly Dictionary<long,MeshCollider> roadColliders=new Dictionary<long,MeshCollider>();
        readonly List<Mesh> meshes=new List<Mesh>();
        EndlessSerpentine road;
        WorldMountainSurface surface;
        Material soil,shoulder;
        double originX,originZ,focusX,focusY,focusZ;
        long tx,tz,targetIndex=-1;
        int vertices,triangles,rays,wideRays,coverageRays,roadChunks,seamSamples;
        float maxSeam,maxNormal,minClearance=float.PositiveInfinity,maxClearance,maxSlope;
        bool done;
        public void SetTargets(Material material){asphalt=material;}

        TurnoutLayout Layout(EndlessRegion region)
        {
            // Approved initial pocket; other indexed layouts will be generated
            // against a road-only terrain sampler in the next integration.
            if(region.Index==0)return new TurnoutLayout(region.LocalRoute,
                new[]{new TurnoutProfile(8,16,32,16,3.2,-1)});
            if(region.Index==targetIndex)
            {
                double first=region.LocalRoute.Element(0).Length;
                return new TurnoutLayout(region.LocalRoute,
                    new[]{new TurnoutProfile(first-109,30,40,31,6,-1)});
            }
            return null;
        }
        void Initialize()
        {
            if(asphalt==null)throw new InvalidOperationException("Technical asphalt material required.");
            road=new EndlessSerpentine(2026);
            surface=new WorldMountainSurface(2026,road,Layout);
            EndlessRegion target=null;
            for(int i=1;i<16;i++)
            {
                var r=road.GetRegion(i);
                if(r.Shape=="switchback"){target=r;break;}
            }
            if(target==null)throw new InvalidOperationException("No switchback in the diagnostic seed.");
            targetIndex=target.Index;
            int turn=0;
            while(turn<target.LocalRoute.Count&&Math.Abs(target.LocalRoute.Element(turn).TurnAngle)<3)turn++;
            if(turn>=target.LocalRoute.Count)throw new InvalidOperationException("Switchback missing a true hairpin.");
            var focus=target.Sample(target.LocalRoute.Start(turn)+target.LocalRoute.Element(turn).Length*.5);
            focusX=focus.X;focusY=focus.Y;focusZ=focus.Z;
            tx=(long)Math.Floor(focusX/WorldTerrainTile.Metres);tz=(long)Math.Floor(focusZ/WorldTerrainTile.Metres);
            originX=tx*64d;originZ=tz*64d;
            soil=new Material(asphalt){name="Diagnostic mountain soil"};
            soil.SetColor("_BaseColor",new Color(.25f,.31f,.20f));soil.SetFloat("_Smoothness",.05f);
            shoulder=new Material(asphalt){name="Diagnostic road thickness"};
            shoulder.SetColor("_BaseColor",new Color(.25f,.22f,.19f));shoulder.SetFloat("_Smoothness",.05f);
            var view=Camera.main;
            if(view!=null)
            {
                var p=ScenePoint(focusX,focusY,focusZ);
                double y=Math.Max(focusY+45,surface.Height(focusX-32,focusZ+24)+12);
                view.transform.position=ScenePoint(focusX-32,y,focusZ+24);
                view.transform.LookAt(p+new Vector3(8,0,-12));
                view.farClipPlane=125;
            }
        }
        Vector3 ScenePoint(double x,double y,double z)
            => transform.TransformPoint(new Vector3((float)(x-originX),(float)y,(float)(z-originZ)));
        void AddTile(long x,long z)
        {
            var data=new WorldTerrainTile(surface,x,z,2);
            var mesh=WorldTerrainMesh.Build(data);meshes.Add(mesh);
            var go=new GameObject(mesh.name);go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3((float)(data.X-originX),0,(float)(data.Z-originZ));
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=soil;
            var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;
            tiles.Add((x,z),new TileEntry{Data=data,Collider=col,Vertices=mesh.vertices,Normals=mesh.normals});
            vertices+=mesh.vertexCount;triangles+=data.Rows*data.Rows*2;
            for(int i=0;i<data.Heights.Length;i++)
                maxSlope=Mathf.Max(maxSlope,(float)Math.Sqrt(data.GradientX[i]*data.GradientX[i]+data.GradientZ[i]*data.GradientZ[i]));
        }

        // Yield between tiles to avoid baking the whole diagnostic in one frame.
        IEnumerator Start()
        {
            try {Initialize();}
            catch(Exception e){Finish(false,e.ToString());}
            if(done)yield break;
            for(long z=tz-2;z<=tz+2;z++)for(long x=tx-2;x<=tx+2;x++)
            {
                try {AddTile(x,z);}
                catch(Exception e){Finish(false,e.ToString());}
                if(done)yield break;
                yield return null;
            }
            try {BuildRoad();CheckSeams();Physics.SyncTransforms();CheckSupport();CheckCoverage();Finish(true,"All shared mountain geometry gates passed.");}
            catch(Exception e){Finish(false,e.ToString());}
        }
        bool Within(double x,double z,double margin=0)
            => x>=(tx-2)*64d+margin&&x<=(tx+3)*64d-margin&&
                z>=(tz-2)*64d+margin&&z<=(tz+3)*64d-margin;
        void BuildRoad()
        {
            double minX=(tx-2)*64d,maxX=(tx+3)*64d,minZ=(tz-2)*64d,maxZ=(tz+3)*64d;
            var range=EndlessSerpentine.RegionRange((minZ+maxZ)*.5,(maxZ-minZ)*.5+12);
            for(long i=range.first;i<=range.last;i++)
            {
                var region=road.GetRegion(i);
                var parent=new GameObject("Road region "+i);parent.transform.SetParent(transform,false);
                parent.transform.localPosition=new Vector3((float)(region.StartX-originX),0,(float)(region.StartZ-originZ));
                using(var stream=new SerpentineRoadStream(region.LocalRoute,parent.transform,asphalt,Layout(region)))
                for(int c=0;c<EndlessRegion.Chunks;c++)
                {
                    var b=region.Chunk(c);
                    if(b.MaxX<minX||b.MinX>maxX||b.MaxZ<minZ||b.MinZ>maxZ)continue;
                    var mesh=stream.BuildMesh(c);meshes.Add(mesh);
                    var go=new GameObject(mesh.name);go.transform.SetParent(parent.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=asphalt;
                    var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;roadColliders.Add(b.Id,col);roadChunks++;
                    var skirt=WorldTerrainMesh.ShoulderSkirt(mesh,surface,region.StartX,region.StartZ);meshes.Add(skirt);
                    var side=new GameObject(skirt.name);side.transform.SetParent(parent.transform,false);
                    side.AddComponent<MeshFilter>().sharedMesh=skirt;side.AddComponent<MeshRenderer>().sharedMaterial=shoulder;
                }
            }
        }

        void Compare(TileEntry a,int i,TileEntry b,int j)
        {
            // Mathematical coordinates/normals plus actual float mesh vertex seam.
            var av=a.Vertices[i];var bv=b.Vertices[j];
            maxSeam=Mathf.Max(maxSeam,Vector3.Distance(a.Collider.transform.TransformPoint(av),b.Collider.transform.TransformPoint(bv)));
            maxNormal=Mathf.Max(maxNormal,Vector3.Angle(a.Normals[i],b.Normals[j]));
            seamSamples++;
        }
        void CheckSeams()
        {
            foreach(var pair in tiles)
            {
                var a=pair.Value;var d=a.Data;
                bool right=tiles.TryGetValue((pair.Key.Item1+1,pair.Key.Item2),out var b);
                bool up=tiles.TryGetValue((pair.Key.Item1,pair.Key.Item2+1),out var c);
                for(int i=0;i<=d.Rows;i++)
                {
                    if(right)Compare(a,d.Index(d.Rows,i),b,b.Data.Index(0,i));
                    if(up)Compare(a,d.Index(i,d.Rows),c,c.Data.Index(i,0));
                }
            }
            if(maxSeam>.001f||maxNormal>.1f||seamSamples<1000)
                throw new InvalidOperationException("Terrain seam gate failed.");
        }
        bool HitTerrain(double x,double z,out RaycastHit hit)
        {
            long a=(long)Math.Floor(x/64),b=(long)Math.Floor(z/64);
            hit=default;
            var ray=new Ray(ScenePoint(x,400,z),Vector3.down);
            if(tiles.TryGetValue((a,b),out var tile)&&tile.Collider.Raycast(ray,out hit,600))return true;
            // Exact shared edges can be owned by either adjacent collider.
            for(long dz=-1;dz<=1;dz++)for(long dx=-1;dx<=1;dx++)
                if((dx!=0||dz!=0)&&tiles.TryGetValue((a+dx,b+dz),out tile)&&tile.Collider.Raycast(ray,out hit,600))return true;
            return false;
        }
        void CheckSupport()
        {
            foreach(var pair in roadColliders)
            {
                long id=pair.Key;var region=road.GetRegion(id/EndlessRegion.Chunks);
                int chunk=(int)(id%EndlessRegion.Chunks);
                var layout=Layout(region);
                for(double s=chunk*80+1;s<(chunk+1)*80;s+=4)
                {
                    var p=region.Sample(s);
                    double left=layout==null?4.25:layout.ShoulderEdge(s,-1);
                    double right=layout==null?4.25:layout.ShoulderEdge(s,1);
                    foreach(double o in new[]{-left+.2,-1.625,0,1.625,right-.2})
                    {
                        var q=p.Point(o);
                        if(!Within(q.x,q.z,3))continue;
                        var ray=new Ray(ScenePoint(q.x,400,q.z),Vector3.down);
                        if(!pair.Value.Raycast(ray,out var upper,600)||!HitTerrain(q.x,q.z,out var lower))
                            throw new InvalidOperationException("Missing loaded road/terrain support at station "+p.Distance);
                        float gap=upper.point.y-lower.point.y;
                        minClearance=Mathf.Min(minClearance,gap);maxClearance=Mathf.Max(maxClearance,gap);rays++;
                        if(o<-4.25&&left>9.25)wideRays++;
                        if(gap<.012f||gap>.32f)throw new InvalidOperationException("Terrain intersects or fails to support road at station "+p.Distance+"; gap "+gap);
                    }
                }
            }
            if(rays<100||wideRays<1)throw new InvalidOperationException("Insufficient road/wide-turnout support ray coverage.");
        }
        void CheckCoverage()
        {
            for(int i=0;i<16;i++)
            {
                double h=i*Math.PI/8;
                foreach(double distance in new[]{25d,75d,120d})
                {
                    double x=focusX+Math.Sin(h)*distance,z=focusZ+Math.Cos(h)*distance;
                    if(!HitTerrain(x,z,out _))throw new InvalidOperationException("Missing surrounding terrain at azimuth "+i);
                    coverageRays++;
                }
            }
        }
        void Finish(bool pass,string reason)
        {
            if(done)return;done=true;
            string report=$"Terrain tiles: {tiles.Count}; vertices: {vertices}; triangles: {triangles}; road chunks: {roadChunks}\n"+
                $"Seam samples: {seamSamples}; max world gap m: {maxSeam:F6}; normal angle deg: {maxNormal:F5}\n"+
                $"Road support rays: {rays}; wide-turnout rays: {wideRays}; min/max underlay gap m: {minClearance:F4}/{maxClearance:F4}; 360 degree coverage rays: {coverageRays}\n"+
                $"Max sampled slope rise/run: {maxSlope:F3}; peak terrain indexes: {surface?.PeakIndexes}\n"+reason;
            if(pass)Debug.Log("WORLD MOUNTAIN TERRAIN TEST PASSED\n"+report,this);
            else Debug.LogError("WORLD MOUNTAIN TERRAIN TEST FAILED\n"+report,this);
        }
        void OnDestroy()
        {
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            if(soil!=null)Destroy(soil);if(shoulder!=null)Destroy(shoulder);
        }
    }
}
