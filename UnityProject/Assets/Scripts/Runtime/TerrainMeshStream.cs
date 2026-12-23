using System;
using System.Collections.Generic;
using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    // Stages replacements while the previous complete window stays visible.
    // Render-only: physical road support residency is a separate integration gate.
    public sealed class TerrainMeshStream : IDisposable
    {
        readonly WorldMountainSurface surface;
        readonly Material material;
        readonly Transform parent;
        readonly Dictionary<(long x,long z),Entry> active=new Dictionary<(long,long),Entry>();
        readonly Dictionary<(long x,long z),Entry> staged=new Dictionary<(long,long),Entry>();
        readonly Dictionary<(long x,long z),int> target=new Dictionary<(long,long),int>();
        readonly Queue<(long x,long z)> pending=new Queue<(long,long)>();
        readonly Stack<GameObject> pool=new Stack<GameObject>();
        const int PoolLimit=64;
        bool planning,disposed;
        sealed class Entry
        {
            public GameObject Object;
            public Mesh Mesh;
            public (int step,int west,int east,int south,int north) Signature;
        }
        public int Count=>active.Count;
        public int Pending=>pending.Count;
        public bool Busy=>planning;
        public TerrainMeshStream(WorldMountainSurface surface,Material material,Transform parent)
        {
            this.surface=surface??throw new ArgumentNullException(nameof(surface));
            this.material=material?material:throw new ArgumentNullException(nameof(material));
            this.parent=parent;
        }
        int Neighbor(long x,long z,int step)=>target.TryGetValue((x,z),out int n)&&n>step?n:0;
        (int,int,int,int,int) Signature((long x,long z) k)
        {
            int s=target[k];
            return(s,Neighbor(k.x-1,k.z,s),Neighbor(k.x+1,k.z,s),Neighbor(k.x,k.z-1,s),Neighbor(k.x,k.z+1,s));
        }
        public bool Begin(IReadOnlyDictionary<(long x,long z),int> plan)
        {
            if(disposed)throw new ObjectDisposedException(nameof(TerrainMeshStream));
            if(planning)return false;
            if(plan==null||plan.Count>TerrainTileWindow.Capacity)throw new ArgumentException();
            foreach(var pair in plan)
                if(pair.Value!=2&&pair.Value!=4&&pair.Value!=8&&pair.Value!=16)throw new ArgumentException("Invalid step");
            target.Clear();
            foreach(var pair in plan)target.Add(pair.Key,pair.Value);
            foreach(var k in target.Keys)
                if(!active.TryGetValue(k,out var e)||!e.Signature.Equals(Signature(k)))pending.Enqueue(k);
            planning=true;return true;
        }
        public bool Tick(int meshBudget=2)
        {
            if(disposed)throw new ObjectDisposedException(nameof(TerrainMeshStream));
            if(meshBudget<1)throw new ArgumentOutOfRangeException(nameof(meshBudget));
            if(!planning)return true;
            try
            {
                while(meshBudget-->0&&pending.Count>0)
                {
                    var k=pending.Peek();var s=Signature(k);
                    var tile=new WorldTerrainTile(surface,k.x,k.z,s.Item1);
                    var mesh=WorldTerrainMesh.Build(tile,s.Item2,s.Item3,s.Item4,s.Item5);
                    var go=pool.Count>0?pool.Pop():new GameObject("Terrain tile");
                    go.SetActive(false);go.transform.SetParent(parent,false);
                    go.transform.localPosition=new Vector3((float)tile.X,0,(float)tile.Z);
                    var filter=go.GetComponent<MeshFilter>()??go.AddComponent<MeshFilter>();
                    var renderer=go.GetComponent<MeshRenderer>()??go.AddComponent<MeshRenderer>();
                    filter.sharedMesh=mesh;renderer.sharedMaterial=material;
                    staged.Add(k,new Entry{Object=go,Mesh=mesh,Signature=s});pending.Dequeue();
                }
                if(pending.Count>0)return false;
                var remove=new List<(long,long)>();
                foreach(var k in active.Keys)if(!target.ContainsKey(k)||staged.ContainsKey(k))remove.Add(k);
                foreach(var k in remove){Release(active[k]);active.Remove(k);}
                foreach(var pair in staged){active.Add(pair.Key,pair.Value);pair.Value.Object.SetActive(true);}
                staged.Clear();planning=false;return true;
            }
            catch { Cancel();throw; }
        }
        public void Cancel()
        {
            foreach(var e in staged.Values)Release(e);
            staged.Clear();pending.Clear();target.Clear();planning=false;
        }
        static void Destroy(UnityEngine.Object o)
        {
            if(!o)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
        }
        void Release(Entry e)
        {
            e.Object.SetActive(false);e.Object.GetComponent<MeshFilter>().sharedMesh=null;Destroy(e.Mesh);
            if(pool.Count<PoolLimit)pool.Push(e.Object);else Destroy(e.Object);
        }
        public void Dispose()
        {
            if(disposed)return;
            Cancel();foreach(var e in active.Values)Release(e);active.Clear();
            while(pool.Count>0)Destroy(pool.Pop());disposed=true;
        }
    }
}
