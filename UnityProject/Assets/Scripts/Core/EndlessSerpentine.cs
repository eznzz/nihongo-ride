using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // One finite cell of an effectively endless indexed route. Logical coordinates
    // are double precision and independent of Unity floating-origin transforms.
    public sealed class EndlessRegion
    {
        public const int StationLength=1280, BandLength=880, Chunks=StationLength/MountainRoad.ChunkMetres;
        public const double ReserveHalfWidth=10.25;
        public const long MaxIndex=1000000000;
        public long Index { get; }
        public string Shape { get; }
        public int Attempts { get; }
        public double StartX { get; }
        public double EndX { get; }
        public double StartStation=>Index*(double)StationLength;
        public double StartZ=>Index*(double)BandLength;
        public SerpentineRoute LocalRoute { get; }
        EndlessChunk[] chunkBounds;
        internal EndlessRegion(long index,double startX,double endX,SerpentineRoute route,string shape,int attempts)
        {Index=index;StartX=startX;EndX=endX;LocalRoute=route;Shape=shape;Attempts=attempts;}

        public EndlessChunk Chunk(int local)
        {
            if(local<0||local>=Chunks)throw new ArgumentOutOfRangeException(nameof(local));
            if(chunkBounds==null)
            {
                var result=new EndlessChunk[Chunks];
                for(int i=0;i<Chunks;i++)result[i]=new EndlessChunk(this,i);
                chunkBounds=result;
            }
            return chunkBounds[local];
        }

        // Canonical portals are bit-identical when queried from either side.
        // The numerical local-route endpoint is separately checked before acceptance.
        public MountainRoadStation Sample(double local)
        {
            if(!(local>=0&&local<=StationLength))throw new ArgumentOutOfRangeException(nameof(local));
            var p=LocalRoute.Sample(Math.Min(local,LocalRoute.Length));
            if(local==0||local==StationLength)
                return new MountainRoadStation(StartStation+local,local==0?StartX:EndX,p.Y,
                    StartZ+(local==0?0:BandLength),0,0,p.Grade,0);
            return new MountainRoadStation(StartStation+local,StartX+p.X,p.Y,StartZ+p.Z,
                p.Heading,p.Curvature,p.Grade,p.Crossfall);
        }
    }

    // Stable seed mixing, independent of framework Random changes and generation order.
    static class RegionSeed
    {
        public static ulong Mix(ulong x)
        {
            unchecked { x+=0x9E3779B97F4A7C15UL; x=(x^(x>>30))*0xBF58476D1CE4E5B9UL;
                x=(x^(x>>27))*0x94D049BB133111EBUL; return x^(x>>31); }
        }
        public static ulong Key(int seed,long index,ulong salt)
            => Mix(unchecked((ulong)(uint)seed ^ Mix((ulong)index) ^ salt));
        public static double Unit(ulong x)=>(x>>11)*(1.0/9007199254740992.0);
    }

    // The local generator has two shape families, mirrored and parameterized. Every
    // candidate advances one world-space band and has exactly one fixed station span.
    // The fixed span gives O(1) random access to a region without cumulative history.
    public static class EndlessRegionGenerator
    {
        const double L=EndlessRegion.StationLength,H=EndlessRegion.BandLength;
        const double Portal=80, Guard=16;
        const int CandidateAttempts=12;
        struct Sequence
        {
            ulong state;
            public Sequence(ulong seed){state=seed;}
            public double Next(){state=RegionSeed.Mix(state);return RegionSeed.Unit(state);}
            public double Range(double a,double b)=>a+(b-a)*Next();
        }
        public static double BoundaryX(int seed,long i)
            => i==0?0:44*(RegionSeed.Unit(RegionSeed.Key(seed,i,0x2353UL))-.5);
        public static double BoundaryHeight(int seed,long i)
            => 85+30*RegionSeed.Unit(RegionSeed.Key(seed,i,0x9857UL));
        static Func<double,(double height,double grade)> Height(int seed,long i)
        {
            double from=BoundaryHeight(seed,i),to=BoundaryHeight(seed,i+1);
            double begin=i==0?80:0,span=L-begin,delta=to-from;
            var random=new Sequence(RegionSeed.Key(seed,i,0x746F99UL));
            double a=random.Range(-12,12),b=random.Range(-5,5);
            // Bound derivative analytically; preserve smooth, identical portal heights.
            // sin^4 has zero first and second derivatives at both endpoints;
            // max |4 sin^3(t) cos(t)| = 3*sqrt(3)/4 < 1.3.
            double wiggle=1.3*Math.PI*Math.Abs(a)+2.6*Math.PI*Math.Abs(b);
            double remaining=Math.Max(0,.075*span-1.875*Math.Abs(delta));
            double scale=wiggle>0?Math.Min(1,remaining/wiggle):1;
            a*=scale;b*=scale;
            return s=>{
                if(s<=begin)return(from,0.0);
                if(s>=L-1e-8)return(to,0.0);
                double t=(s-begin)/span;
                double smooth=t*t*t*(10+t*(-15+6*t));
                double u=Math.Sin(Math.PI*t),v=Math.Sin(2*Math.PI*t);
                double y=from+delta*smooth+a*u*u*u*u+b*v*v*v*v;
                double grade=(delta*30*t*t*(1-t)*(1-t)+4*a*Math.PI*u*u*u*Math.Cos(Math.PI*t)+
                    8*b*Math.PI*v*v*v*Math.Cos(2*Math.PI*t))/span;
                return(y,grade);
            };
        }
        static SerpentineRoute Assemble(SerpentineElement[] elements,Func<double,(double height,double grade)> height)
            => new SerpentineRoute(elements,null,height);

        static SerpentineRoute Winding(double targetX,int sign,double angle,double radius,double middle,
            double entry,double middleEntry,double split,Func<double,(double height,double grade)> height)
        {
            var a=SerpentineElement.Turn(radius,sign*angle,entry);
            var b=SerpentineElement.Turn(middle,-sign*2*angle,middleEntry);
            var c=SerpentineElement.Turn(radius,sign*angle,entry);
            var turns=new SerpentineRoute(new[]{a,b,c});
            var end=turns.Sample(turns.Length);
            double sum=(L-H-(turns.Length-end.Z))/(1-Math.Cos(angle));
            double diff=(targetX-end.X)/(sign*Math.Sin(angle));
            double d=(sum+diff)*.5,e=(sum-diff)*.5;
            double remaining=L-turns.Length-d-e;
            if(!(d>=20&&e>=20&&remaining>=2*Portal))return null;
            double first=Portal+(remaining-2*Portal)*split;
            double last=remaining-first;
            return Assemble(new[]{SerpentineElement.Straight(first),a,SerpentineElement.Straight(d),b,
                SerpentineElement.Straight(e),c,SerpentineElement.Straight(last)},height);
        }

        static SerpentineRoute Switchback(double targetX,int sign,ref Sequence r,Func<double,(double height,double grade)> height)
        {
            double ra=r.Range(20,27),rb=r.Range(20,27),angle=r.Range(40,61)*Math.PI/180;
            double rc=r.Range(26,42),rd=r.Range(26,42);
            var a=SerpentineElement.Turn(ra,sign*Math.PI,r.Range(9,17));
            var b=SerpentineElement.Turn(rb,-sign*Math.PI,r.Range(9,17));
            var c=SerpentineElement.Turn(rc,-sign*angle,r.Range(8,15));
            var d=SerpentineElement.Turn(rd,sign*angle,r.Range(8,15));
            var turns=new SerpentineRoute(new[]{a,b,c,d});var end=turns.Sample(turns.Length);
            double diagonal=(targetX-end.X)/(-sign*Math.Sin(angle));
            double back=(L-H-(turns.Length-end.Z)-diagonal*(1-Math.Cos(angle)))*.5;
            if(!(diagonal>=15&&diagonal<=250&&back>=65&&back<=190))return null;
            // Put the second hairpin's low point well inside the band, then do
            // the lateral return only after passing the first hairpin's high point.
            double first=back+rb+45+r.Range(0,40);
            double forward=back+ra+45+r.Range(0,65);
            double last=L-turns.Length-diagonal-back-first-forward;
            if(!(first>=Portal&&last>=Portal))return null;
            return Assemble(new[]{SerpentineElement.Straight(first),a,SerpentineElement.Straight(back),b,
                SerpentineElement.Straight(forward),c,SerpentineElement.Straight(diagonal),d,
                SerpentineElement.Straight(last)},height);
        }

        // Separate from the local footprint check. Non-portal geometry stays in
        // its disjoint band; adjacent bands meet only at a common straight portal.
        // 1 m samples with large guard far exceed the <.8 m half-step bound on
        // motion of either reserved edge for minimum radius 20 m.
        public static bool FitsBand(SerpentineRoute route,double targetX)
        {
            if(route==null||Math.Abs(route.Length-L)>1e-7)return false;
            var first=route.Element(0);var last=route.Element(route.Count-1);
            if(first.Length<Portal-1e-7||last.Length<Portal-1e-7||
                first.EntryCurvature!=0||first.PeakCurvature!=0||last.EntryCurvature!=0||last.PeakCurvature!=0)return false;
            var end=route.Sample(route.Length);
            if(Math.Abs(end.X-targetX)>1e-6||Math.Abs(end.Z-H)>1e-6||
                Math.Abs(end.Heading)>1e-10||Math.Abs(end.Curvature)>1e-10)return false;
            // The first/last 40 m are part of the analytic straight portals.
            for(double s=40;s<=L-40;s+=1)
            {
                var p=route.Sample(Math.Min(s,route.Length));
                double dz=EndlessRegion.ReserveHalfWidth*Math.Abs(Math.Sin(p.Heading));
                if(!(p.Z-dz>=Guard&&p.Z+dz<=H-Guard&&Math.Abs(p.Curvature)<=1.0/20+1e-10))return false;
            }
            return true;
        }

        static bool Accept(SerpentineRoute route,double targetX)
            => FitsBand(route,targetX)&&RoadFootprintClearance.IsClear(route,null,2,EndlessRegion.ReserveHalfWidth);

        public static EndlessRegion Generate(int seed,long index)
        {
            if(index<0||index>EndlessRegion.MaxIndex)throw new ArgumentOutOfRangeException(nameof(index));
            double x0=BoundaryX(seed,index),x1=BoundaryX(seed,index+1),target=x1-x0;
            var height=Height(seed,index);
            bool hairpin=RegionSeed.Unit(RegionSeed.Key(seed,index,0x8761UL))<.38;
            for(int i=0;i<CandidateAttempts;i++)
            {
                var r=new Sequence(RegionSeed.Key(seed,index,unchecked(0x145ABUL+(ulong)i*1031UL)));
                int sign=r.Next()<.5?-1:1;
                // Keep the family's identity for the first eight attempts; allow the
                // winding family as a bounded non-random-walk escape after that.
                bool useHairpin=hairpin&&i<8;
                var route=useHairpin?Switchback(target,sign,ref r,height):
                    Winding(target,sign,r.Range(65,79)*Math.PI/180,r.Range(30,65),r.Range(25,55),
                        r.Range(8,20),r.Range(8,20),r.Range(.25,.75),height);
                if(Accept(route,target))return new EndlessRegion(index,x0,x1,route,useHairpin?"switchback":"winding",i+1);
            }
            var fallback=Winding(target,1,75*Math.PI/180,45,40,12,14,.5,height);
            if(!Accept(fallback,target))throw new InvalidOperationException("No valid bounded region, including fallback.");
            return new EndlessRegion(index,x0,x1,fallback,"fallback-winding",CandidateAttempts+1);
        }
    }

    // Bounded LRU of finite mathematical regions. No visited-route list, meshes,
    // collision objects or historical spatial index. Callers must also bound references
    // that they retain, and schedule generation off their critical render path.
    public sealed class EndlessSerpentine
    {
        readonly int seed,capacity;
        readonly Func<double,(double height,double grade)> elevation;
        readonly Dictionary<long,EndlessRegion> regions=new Dictionary<long,EndlessRegion>();
        readonly LinkedList<long> recent=new LinkedList<long>();
        public int Count=>regions.Count;
        public int Capacity=>capacity;
        public int Peak { get; private set; }
        public long Generated { get; private set; }
        public long Evicted { get; private set; }

        public EndlessSerpentine(int seed,int capacity=4,Func<double,(double height,double grade)> elevation=null)
        {
            if(capacity<2||capacity>16)throw new ArgumentOutOfRangeException(nameof(capacity));
            this.seed=seed;this.capacity=capacity;this.elevation=elevation;
        }
        public EndlessRegion GetRegion(long index)
        {
            if(regions.TryGetValue(index,out var current))
            {
                var node=recent.Find(index);
                if(node!=recent.First){recent.Remove(node);recent.AddFirst(node);}
                return current;
            }
            // Generate before modifying cache, so a failed candidate leaves it intact.
            var region=EndlessRegionGenerator.Generate(seed,index);
            if(elevation!=null)
            {
                var elements=new SerpentineElement[region.LocalRoute.Count];
                for(int i=0;i<elements.Length;i++)elements[i]=region.LocalRoute.Element(i);
                var local=new SerpentineRoute(elements,null,d=>elevation(index*(double)EndlessRegion.StationLength+d));
                region=new EndlessRegion(index,region.StartX,region.EndX,local,region.Shape,region.Attempts);
            }
            if(regions.Count>=capacity)
            {long old=recent.Last.Value;recent.RemoveLast();regions.Remove(old);Evicted++;}
            regions.Add(index,region);recent.AddFirst(index);Generated++;
            Peak=Math.Max(Peak,regions.Count);
            return region;
        }
        public MountainRoadStation Sample(double station)
        {
            if(!(station>=0&&station<(EndlessRegion.MaxIndex+1d)*EndlessRegion.StationLength))
                throw new ArgumentOutOfRangeException(nameof(station));
            long index=(long)Math.Floor(station/EndlessRegion.StationLength);
            return GetRegion(index).Sample(station-index*(double)EndlessRegion.StationLength);
        }
        public static (long first,long last) RegionRange(double worldZ,double radius)
        {
            if(!(Math.Abs(worldZ)<double.PositiveInfinity&&radius>=0&&radius<=2000))
                throw new ArgumentOutOfRangeException();
            double a=Math.Floor((worldZ-radius)/EndlessRegion.BandLength);
            double b=Math.Floor((worldZ+radius)/EndlessRegion.BandLength);
            return((long)Math.Max(0,Math.Min(EndlessRegion.MaxIndex,a)),
                (long)Math.Max(0,Math.Min(EndlessRegion.MaxIndex,b)));
        }
    }
}
