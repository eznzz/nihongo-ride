using System;
using System.Collections.Generic;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Finite diagnostic stream. Only lightweight descriptors for this test route are
    // retained; mesh/collider objects exist for the spatially resident window.
    // Production candidate discovery, terrain tiles and pooled objects are separate work.
    public sealed class SerpentineRoadStream : IDisposable
    {
        const int Rows = 40, Columns = 5;
        readonly SerpentineRoute route;
        readonly TurnoutLayout layout;
        readonly Transform parent;
        readonly Material material;
        readonly RoadResidency window=new RoadResidency();
        readonly List<RoadChunkBounds> bounds=new List<RoadChunkBounds>();
        readonly Dictionary<int,MeshCollider> chunks=new Dictionary<int,MeshCollider>();
        readonly HashSet<int> active=new HashSet<int>(), next=new HashSet<int>();
        readonly List<int> remove=new List<int>();
        public int Count=>chunks.Count;
        public int ChunkCount=>bounds.Count;
        public RoadChunkBounds Bounds(int chunk)=>bounds[chunk];
        public int Peak { get; private set; }
        public int Creates { get; private set; }
        public int Evictions { get; private set; }

        public SerpentineRoadStream(SerpentineRoute route, Transform parent, Material material, TurnoutLayout layout=null)
        {
            this.route=route;this.parent=parent;this.material=material;this.layout=layout;
            if(layout!=null&&!ReferenceEquals(layout.Route,route))throw new ArgumentException("Wrong route layout.");
            int count=(int)Math.Ceiling(route.Length/MountainRoad.ChunkMetres);
            for(int i=0;i<count;i++)
            {
                double minX=double.PositiveInfinity,minZ=minX,maxX=double.NegativeInfinity,maxZ=maxX;
                for(int r=0;r<=Rows;r++)
                {
                    var p=route.Sample(S(i,r));
                    minX=Math.Min(minX,p.X);minZ=Math.Min(minZ,p.Z);
                    maxX=Math.Max(maxX,p.X);maxZ=Math.Max(maxZ,p.Z);
                }
                // 4.25 m paved/shoulder half-width + conservative chord bound.
                double pad=4.35;
                if(layout!=null)for(int j=0;j<layout.Count;j++)
                {
                    var profile=layout[j];
                    if(profile.Start<=S(i,Rows)&&profile.End>=S(i,0))pad=Math.Max(pad,4.35+profile.Width);
                }
                bounds.Add(new RoadChunkBounds(i,minX-pad,minZ-pad,maxX+pad,maxZ+pad));
            }
        }
        double S(int chunk,int row)
        {
            double start=chunk*80d, end=Math.Min(start+80,route.Length);
            return start+(end-start)*row/Rows;
        }
        static Vector3 Point(MountainRoadStation s,double offset)
        {
            var p=s.Point(offset);
            return new Vector3((float)p.x,(float)p.y,(float)p.z);
        }
        double Offset(int column,double station)
        {
            double basis=MountainRoadMesh.Offset(column);
            if(layout==null||column==2)return basis;
            int side=column<2?-1:1;
            return basis+side*layout.Extra(station,side);
        }
        // Diagnostic callers own the returned mesh; streaming uses the same builder.
        public Mesh BuildMesh(int chunk)
        {
            if(chunk<0||chunk>=bounds.Count)throw new ArgumentOutOfRangeException(nameof(chunk));
            var v=new Vector3[(Rows+1)*Columns];var uv=new Vector2[v.Length];
            var n=new Vector3[v.Length];var tangent=new Vector4[v.Length];var tri=new int[Rows*(Columns-1)*6];
            int t=0;
            for(int r=0;r<=Rows;r++)
            {
                double s=S(chunk,r);
                var p=route.Sample(s);
                var a=route.Sample(Math.Max(0,s-.25));var b=route.Sample(Math.Min(route.Length,s+.25));
                var across=new Vector3((float)Math.Cos(p.Heading),(float)p.Crossfall,-(float)Math.Sin(p.Heading)).normalized;
                for(int c=0;c<Columns;c++)
                {
                    int i=r*Columns+c; double o=Offset(c,s);
                    v[i]=Point(p,o); uv[i]=new Vector2((float)o,(float)s);
                    n[i]=Vector3.Cross(Point(b,Offset(c,b.Distance))-Point(a,Offset(c,a.Distance)),across).normalized;
                    tangent[i]=new Vector4(across.x,across.y,across.z,-1);
                    if(r==Rows||c==Columns-1)continue;
                    tri[t++]=i;tri[t++]=i+Columns;tri[t++]=i+1;
                    tri[t++]=i+1;tri[t++]=i+Columns;tri[t++]=i+Columns+1;
                }
            }
            var mesh=new Mesh{name="Serpentine diagnostic "+chunk};
            mesh.vertices=v;mesh.uv=uv;mesh.normals=n;mesh.tangents=tangent;mesh.triangles=tri;
            mesh.RecalculateBounds();return mesh;
        }
        void Add(int id)
        {
            var mesh=BuildMesh(id);
            var go=new GameObject(mesh.name);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
            var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;
            chunks.Add(id,collider);active.Add(id);Creates++;
            Peak=Math.Max(Peak,chunks.Count);
        }
        void Remove(int id)
        {
            var c=chunks[id];var mesh=c.sharedMesh;
            c.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(c.gameObject);UnityEngine.Object.Destroy(mesh);
            chunks.Remove(id);active.Remove(id);Evictions++;
        }
        // At most two new mesh/collider builds per call. Call once per frame in a
        // live game; the scripted diagnostic calls once per physics tick.
        public bool Prepare(Vector3 vehicle,Vector3 camera)
        {
            var p=parent.InverseTransformPoint(vehicle);var q=parent.InverseTransformPoint(camera);
            if(!window.TrySelect(bounds,active,next,p.x,p.z,q.x,q.z))
                throw new InvalidOperationException("Spatial window capacity exceeded.");
            remove.Clear();
            foreach(int id in active)if(!next.Contains(id))remove.Add(id);
            foreach(int id in remove)Remove(id);
            int budget=2;
            foreach(var descriptor in bounds)
                if(budget>0&&next.Contains(descriptor.Id)&&!active.Contains(descriptor.Id))
                {Add(descriptor.Id);budget--;}
            return active.SetEquals(next);
        }
        public bool IsRoad(Collider c)
        {
            foreach(var road in chunks.Values)if(c==road)return true;
            return false;
        }
        public void Dispose()
        {
            remove.Clear();foreach(int id in active)remove.Add(id);
            foreach(int id in remove)Remove(id);
        }
    }
}

