using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // One deterministic control every 80 route metres. Region boundaries have unique ownership.
    public sealed class RegionalReliefControls
    {
        public const int Spacing=80;
        public const int ControlsPerRegion=16;
        readonly EndlessSerpentine road;
        readonly NaturalMountainHeight natural;
        readonly Func<double,double> elevation;
        readonly int capacity;
        readonly Dictionary<long,MountainReliefControl[]> cache=new Dictionary<long,MountainReliefControl[]>();
        readonly LinkedList<long> order=new LinkedList<long>();
        public int Count=>cache.Count;
        public int Peak {get;private set;}
        public RegionalReliefControls(EndlessSerpentine road,NaturalMountainHeight natural,Func<double,double> elevation,int capacity=4)
        {
            this.road=road??throw new ArgumentNullException(nameof(road));
            this.natural=natural??throw new ArgumentNullException(nameof(natural));
            this.elevation=elevation??throw new ArgumentNullException(nameof(elevation));
            if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity=capacity;
        }
        public IReadOnlyList<MountainReliefControl> Region(long index)
        {
            if(index<0||index>=1000000000L)throw new ArgumentOutOfRangeException(nameof(index));
            if(cache.TryGetValue(index,out var found))
            {order.Remove(index);order.AddLast(index);return Array.AsReadOnly(found);}
            var points=new MountainReliefControl[ControlsPerRegion];
            for(int i=0;i<points.Length;i++)
            {
                double s=index*1280.0+i*Spacing;
                var p=road.Sample(s);
                points[i]=new MountainReliefControl(p.X,p.Z,elevation(s)-natural.Height(p.X,p.Z));
            }
            if(cache.Count==capacity){long old=order.First.Value;order.RemoveFirst();cache.Remove(old);}
            cache.Add(index,points);order.AddLast(index);Peak=Math.Max(Peak,Count);
            return Array.AsReadOnly(points);
        }
        // Include all spatially relevant bands, not merely adjacent route stations.
        public MountainReliefField BuildWindow(double worldZ,double halfExtent=128,double radius=256)
        {
            MountainReliefCorrection.Weight(0,radius);
            if(double.IsNaN(worldZ)||double.IsInfinity(worldZ)||!(halfExtent>=0)||halfExtent+radius>2000)
                throw new ArgumentOutOfRangeException();
            // Region geometry is confined to its 880 m world-Z band.
            long first=Math.Max(0,(long)Math.Floor((worldZ-halfExtent-radius)/880.0));
            long last=Math.Min(999999999L,(long)Math.Floor((worldZ+halfExtent+radius)/880.0));
            var points=new List<MountainReliefControl>();
            for(long i=first;i<=last;i++)points.AddRange(Region(i));
            return new MountainReliefField(points,radius);
        }
    }
}
