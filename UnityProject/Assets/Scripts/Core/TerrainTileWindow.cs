using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Plans residency only. The caller retains the old window until all replacement meshes are ready.
    public sealed class TerrainTileWindow
    {
        public const int Capacity=4096;
        public const double UnloadRadius=1152;
        readonly HashSet<(long x,long z)> candidates=new HashSet<(long,long)>();
        static long Tile(double v)=>(long)Math.Floor(v/WorldTerrainTile.Metres);
        void Add(double minX,double minZ,double maxX,double maxZ)
        {
            for(long z=Tile(minZ);z<=Tile(maxZ);z++)
                for(long x=Tile(minX);x<=Tile(maxX);x++)candidates.Add((x,z));
        }
        static double DistanceSquared((long x,long z) k,double x,double z)
        {
            double left=k.x*64.0,bottom=k.z*64.0;
            double dx=Math.Max(0,Math.Max(left-x,x-left-64));
            double dz=Math.Max(0,Math.Max(bottom-z,z-bottom-64));
            return dx*dx+dz*dz;
        }
        public bool TryPlan(IReadOnlyDictionary<(long x,long z),int> active,
            Dictionary<(long x,long z),int> next,double x,double z,double camX,double camZ,
            IReadOnlyList<EndlessChunk> roads)
        {
            if(active==null||next==null||roads==null||ReferenceEquals(active,next))throw new ArgumentException();
            if(!(Math.Abs(x)<=1e13&&Math.Abs(z)<=1e13&&Math.Abs(camX)<=1e13&&Math.Abs(camZ)<=1e13)||roads.Count>64)
                throw new ArgumentOutOfRangeException();
            candidates.Clear();next.Clear();
            Add(x-1024,z-1024,x+1024,z+1024);
            Add(camX-1024,camZ-1024,camX+1024,camZ+1024);
            foreach(var r in roads)Add(r.MinX-16,r.MinZ-16,r.MaxX+16,r.MaxZ+16);
            foreach(var k in active.Keys)
                if(Math.Min(DistanceSquared(k,x,z),DistanceSquared(k,camX,camZ))<=UnloadRadius*UnloadRadius)candidates.Add(k);
            foreach(var k in candidates)
            {
                int step=TerrainLodPolicy.Select(k.x,k.z,x,z,camX,camZ,roads);
                if(step==0&&active.ContainsKey(k)&&Math.Min(DistanceSquared(k,x,z),DistanceSquared(k,camX,camZ))<=UnloadRadius*UnloadRadius)step=16;
                if(step==0)continue;
                next.Add(k,step);
                if(next.Count>Capacity){next.Clear();return false;}
            }
            return true;
        }
    }
}
