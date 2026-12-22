using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // Long identity: unlike the finite diagnostic's int chunk IDs, this remains
    // stable under eviction, reverse travel, origin shifts and large region indices.
    public readonly struct EndlessChunk
    {
        public readonly long Id,Region;
        public readonly int LocalChunk;
        public readonly double MinX,MinZ,MaxX,MaxZ;
        public double StartStation=>Id*(double)MountainRoad.ChunkMetres;
        internal EndlessChunk(EndlessRegion region,int local)
        {
            if(local<0||local>=EndlessRegion.Chunks)throw new ArgumentOutOfRangeException(nameof(local));
            Region=region.Index;LocalChunk=local;Id=Region*EndlessRegion.Chunks+local;
            double lowX=double.PositiveInfinity,lowZ=lowX,highX=double.NegativeInfinity,highZ=highX;
            for(int i=0;i<=MountainRoad.RowsPerChunk;i++)
            {
                var st=region.Sample(local*MountainRoad.ChunkMetres+i*MountainRoad.SampleMetres);
                lowX=Math.Min(lowX,st.X);highX=Math.Max(highX,st.X);
                lowZ=Math.Min(lowZ,st.Z);highZ=Math.Max(highZ,st.Z);
            }
            // Reserve all possible turnout expansion, plus a chord safety margin.
            const double pad=EndlessRegion.ReserveHalfWidth+.1;
            MinX=lowX-pad;MaxX=highX+pad;MinZ=lowZ-pad;MaxZ=highZ+pad;
        }
        public double DistanceSquared(double x,double z)
        {
            double dx=Math.Max(0,Math.Max(MinX-x,x-MaxX)),dz=Math.Max(0,Math.Max(MinZ-z,z-MaxZ));
            return dx*dx+dz*dz;
        }
    }

    // Only the nearby world-space bands are queried, regardless of high-water
    // mark or travel direction. The list is bounded by the query radius, not total
    // distance travelled. Actual mesh/collider residency will consume these IDs.
    public sealed class EndlessChunkWindow
    {
        readonly EndlessSerpentine road;
        readonly HashSet<long> candidates=new HashSet<long>();
        readonly List<EndlessChunk> descriptors=new List<EndlessChunk>();
        public EndlessChunkWindow(EndlessSerpentine road)
        {this.road=road??throw new ArgumentNullException(nameof(road));}
        public int CandidateCount=>descriptors.Count;
        public int Capacity { get; set; }=32;
        void Query(double z,double radius)
        {
            // Include the portal's conservative AABB padding when determining bands.
            var range=EndlessSerpentine.RegionRange(z,radius+EndlessRegion.ReserveHalfWidth+.1);
            for(long i=range.first;i<=range.last;i++)
            {
                if(!candidates.Add(i))continue;
                var region=road.GetRegion(i);
                for(int c=0;c<EndlessRegion.Chunks;c++)descriptors.Add(region.Chunk(c));
            }
        }

        public bool TrySelect(HashSet<long> active,HashSet<long> next,double x,double z,double camX,double camZ)
        {
            if(active==null||next==null||ReferenceEquals(active,next))throw new ArgumentException("Distinct buffers required.");
            if(!(Math.Abs(x)<double.PositiveInfinity&&Math.Abs(z)<double.PositiveInfinity&&
                Math.Abs(camX)<double.PositiveInfinity&&Math.Abs(camZ)<double.PositiveInfinity&&Capacity>0))
                throw new ArgumentOutOfRangeException();
            candidates.Clear();descriptors.Clear();next.Clear();
            Query(z,RoadResidency.DefaultUnload);Query(camZ,RoadResidency.DefaultUnload);
            foreach(var d in descriptors)
            {
                double radius=active.Contains(d.Id)?RoadResidency.DefaultUnload:RoadResidency.DefaultLoad;
                if(Math.Min(d.DistanceSquared(x,z),d.DistanceSquared(camX,camZ))<=radius*radius)
                {
                    next.Add(d.Id);
                    if(next.Count>Capacity){next.Clear();return false;}
                }
            }
            return true;
        }
    }
}
