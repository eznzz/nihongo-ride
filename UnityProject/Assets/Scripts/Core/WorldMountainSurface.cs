using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // One world-space height oracle for road support and mountains. All indices
    // and samples use logical doubles; no Unity transforms or per-tile seeds.
    public sealed class WorldMountainSurface
    {
        public const double Influence=64, UnderlayDepth=.12, SupportApron=3;
        const double Cell=32, IndexRadius=Influence+EndlessRegion.ReserveHalfWidth+2;
        const double LocalBranchMetres=24;
        const double CandidateReach=SupportApron+TerrainTransition.MaxWidth+2;
        readonly int seed,capacity;
        readonly EndlessSerpentine road;
        readonly Func<EndlessRegion,TurnoutLayout> layouts;
        readonly Dictionary<long,Index> indexes=new Dictionary<long,Index>();
        readonly LinkedList<long> recent=new LinkedList<long>();
        readonly List<Candidate> scratch=new List<Candidate>(256);
        public int CachedIndexes=>indexes.Count;
        public int PeakIndexes { get; private set; }
        public long BuiltIndexes { get; private set; }

        sealed class Segment
        {
            public Index Owner;
            public MountainRoadStation A,B;
            public double LeftA,RightA,LeftB,RightB,Sin,Cos,Vx,Vz,InvN;
        }
        sealed class Index
        {
            public EndlessRegion Region;
            public TurnoutLayout Layout;
            public readonly Dictionary<(long,long),List<Segment>> Cells=new Dictionary<(long,long),List<Segment>>();
            public double Width(double local,int side)
                => Layout==null?4.25:Layout.ShoulderEdge(local,side);
        }
        struct Candidate
        {
            public Segment Segment;
            public double Station,Outside,DistanceSquared;
        }

        // Layout provider must be deterministic and independent of this final
        // surface (use a separate road-only/pre-carved sampler for planning).
        public WorldMountainSurface(int seed,EndlessSerpentine road,
            Func<EndlessRegion,TurnoutLayout> layouts=null,int capacity=4)
        {
            if(capacity<2||capacity>8)throw new ArgumentOutOfRangeException(nameof(capacity));
            this.seed=seed;this.road=road??throw new ArgumentNullException(nameof(road));
            this.layouts=layouts;this.capacity=capacity;
        }
        static double Clamp(double x,double a,double b)=>Math.Max(a,Math.Min(b,x));
        static double Smooth(double t)
        {t=Clamp(t,0,1);return t*t*t*(10+t*(-15+6*t));}
        static double Lerp(double a,double b,double t)=>a+(b-a)*t;
        static long Grid(double x,double size)=>(long)Math.Floor(x/size);
        static void Validate(double x,double z)
        {
            if(!(Math.Abs(x)<=1e13&&Math.Abs(z)<=1e13))throw new ArgumentOutOfRangeException();
        }
        double Hash(long x,long z,ulong salt)
        {
            unchecked {return 2*RegionSeed.Unit(RegionSeed.Mix((ulong)(uint)seed^
                RegionSeed.Mix((ulong)x)^RegionSeed.Mix((ulong)z+0x9E3779B97F4A7C15UL)^salt))-1;}
        }
        double Noise(double x,double z,double scale,ulong salt)
        {
            double u=x/scale,v=z/scale;
            long a=(long)Math.Floor(u),b=(long)Math.Floor(v);
            double t=Smooth(u-a),q=Smooth(v-b);
            return Lerp(Lerp(Hash(a,b,salt),Hash(a+1,b,salt),t),
                Lerp(Hash(a,b+1,salt),Hash(a+1,b+1,salt),t),q);
        }
        public static readonly double NaturalWavelengthScale =
            Math.Max(1, Math.Sqrt(2)*3.75*(62.0/240+25.0/88+8.0/30+2.5/12)/
                Math.Tan(TerrainSlopePolicy.LimitDegrees(80)*Math.PI/180));
        public double NaturalHeight(double x,double z)
        {
            Validate(x,z);
            // Broad mountain masses plus medium and small landform variation.
            // Coastline, distant ocean and art-directed ridgelines are later layers.
            // Quintic value noise has |partial derivative| <= 3.75/scale.
            // Sum the worst-case gradient norms, not individual slope angles.
            // Increase wavelengths uniformly to retain mountain height variation.
            return 110+62*Noise(x,z,240*NaturalWavelengthScale,0x231UL)+
                25*Noise(x,z,88*NaturalWavelengthScale,0x82UL)+
                8*Noise(x,z,30*NaturalWavelengthScale,0x512UL)+
                2.5*Noise(x,z,12*NaturalWavelengthScale,0x31UL);
        }

        Index GetIndex(long id)
        {
            if(indexes.TryGetValue(id,out var found))
            {
                var node=recent.Find(id);
                if(node!=recent.First){recent.Remove(node);recent.AddFirst(node);}
                return found;
            }
            var region=road.GetRegion(id);
            var index=new Index{Region=region,Layout=layouts?.Invoke(region)};
            if(index.Layout!=null&&!ReferenceEquals(index.Layout.Route,region.LocalRoute))
                throw new InvalidOperationException("Terrain layout belongs to another route.");
            // Every 2 m centerline segment belongs to one region. Portal points
            // are included once for the smooth point-kernel sum, not twice.
            for(int s=0;s<EndlessRegion.StationLength;s+=2)
            {
                var a=region.Sample(s);var b=region.Sample(s+2);
                var segment=new Segment{Owner=index,A=a,B=b,
                    LeftA=index.Width(s,-1),RightA=index.Width(s,1),
                    LeftB=index.Width(s+2,-1),RightB=index.Width(s+2,1),
                    Sin=Math.Sin(a.Heading),Cos=Math.Cos(a.Heading),Vx=b.X-a.X,Vz=b.Z-a.Z};
                segment.InvN=1/(segment.Vx*segment.Vx+segment.Vz*segment.Vz);
                long x0=Grid(Math.Min(a.X,b.X)-IndexRadius,Cell),x1=Grid(Math.Max(a.X,b.X)+IndexRadius,Cell);
                long z0=Grid(Math.Min(a.Z,b.Z)-IndexRadius,Cell),z1=Grid(Math.Max(a.Z,b.Z)+IndexRadius,Cell);
                for(long x=x0;x<=x1;x++)for(long z=z0;z<=z1;z++)
                {
                    if(!index.Cells.TryGetValue((x,z),out var list))index.Cells[(x,z)]=list=new List<Segment>();
                    list.Add(segment);
                }
            }
            if(indexes.Count>=capacity)
            {long old=recent.Last.Value;recent.RemoveLast();indexes.Remove(old);}
            indexes.Add(id,index);recent.AddFirst(id);BuiltIndexes++;
            PeakIndexes=Math.Max(PeakIndexes,indexes.Count);
            return index;
        }

        void Accumulate(Index index,double x,double z,ref double numerator,ref double denominator)
        {
            if(!index.Cells.TryGetValue((Grid(x,Cell),Grid(z,Cell)),out var list))return;
            foreach(var segment in list)
            {
                var a=segment.A;var b=segment.B;
                // Smooth compact point kernels over the road's swept width.
                // Lateral distance outside the occupied shoulder enters the weight.
                double dx=x-a.X,dz=z-a.Z,sin=segment.Sin,cos=segment.Cos;
                double along=dx*sin+dz*cos,off=dx*cos-dz*sin;
                double edge=off<0?segment.LeftA:segment.RightA;
                double outside=Math.Max(0,Math.Abs(off)-edge);
                double d2=along*along+outside*outside,q=d2/(Influence*Influence);
                if(q<1)
                {
                    double w=8*(1-q)*(1-q)*(1-q)/((d2+4)*(d2+4));
                    double h=a.Y+a.Grade*along+a.Crossfall*off-UnderlayDepth;
                    numerator+=w*h;denominator+=w;
                }
                // Independent near-road projection. Use the actual signed side
                // extent, not the nearest centerline alone (wide turnout case).
                double vx=segment.Vx,vz=segment.Vz;
                double t=Clamp((dx*vx+dz*vz)*segment.InvN,0,1);
                double ex=dx-t*vx,ez=dz-t*vz,dist2=ex*ex+ez*ez;
                const double candidateRadius=EndlessRegion.ReserveHalfWidth+CandidateReach;
                if(dist2>candidateRadius*candidateRadius)continue;
                double signed=ex*vz-ez*vx;
                double half=signed<0?Lerp(segment.LeftA,segment.LeftB,t):Lerp(segment.RightA,segment.RightB,t);
                double gap=Math.Max(0,Math.Sqrt(dist2)-half);
                if(gap<=CandidateReach) scratch.Add(new Candidate{Segment=segment,Station=Lerp(a.Distance,b.Distance,t),
                    Outside=gap,DistanceSquared=dist2});
            }
        }
        static bool Better(Candidate a,Candidate b)
            => a.Outside<b.Outside-1e-8||Math.Abs(a.Outside-b.Outside)<=1e-8&&a.DistanceSquared<b.DistanceSquared;

        // Refine from a chord projection onto the analytic connected route.
        static (double height,double outside) Support(Candidate c,double x,double z)
        {
            var index=c.Segment.Owner;var region=index.Region;
            double local=Clamp(c.Station-region.StartStation,0,EndlessRegion.StationLength);
            for(int i=0;i<3;i++)
            {
                var p=region.Sample(local);
                double dx=x-p.X,dz=z-p.Z,along=dx*Math.Sin(p.Heading)+dz*Math.Cos(p.Heading);
                double off=dx*Math.Cos(p.Heading)-dz*Math.Sin(p.Heading);
                double divisor=Math.Max(.3,1-p.Curvature*off);
                local=Clamp(local+Clamp(along/divisor,-2,2),0,EndlessRegion.StationLength);
            }
            var st=region.Sample(local);
            double ux=x-st.X,uz=z-st.Z;
            double lateral=ux*Math.Cos(st.Heading)-uz*Math.Sin(st.Heading);
            double distance=Math.Sqrt(ux*ux+uz*uz);
            return(st.Y+st.Crossfall*lateral-UnderlayDepth,
                Math.Max(0,distance-index.Width(local,lateral<0?-1:1)));
        }

        // Single-threaded sampler. Scratch buffers are reused; region/tile
        // generation must be scheduled by the caller, not from the physics loop.
        public double Height(double x,double z)
        {
            Validate(x,z);
            const double naturalWeight=.004;
            double natural=NaturalHeight(x,z),numerator=natural*naturalWeight,denominator=naturalWeight;
            scratch.Clear();
            var range=EndlessSerpentine.RegionRange(z,IndexRadius);
            for(long i=range.first;i<=range.last;i++)Accumulate(GetIndex(i),x,z,ref numerator,ref denominator);
            double blended=denominator==naturalWeight?natural:numerator/denominator;
            if(scratch.Count==0)return blended;
            Candidate best=scratch[0];
            for(int i=1;i<scratch.Count;i++)if(Better(scratch[i],best))best=scratch[i];
            var support=Support(best,x,z);
            if(support.outside>=SupportApron+TerrainTransition.MaxWidth)return blended;
            double other=double.PositiveInfinity;
            foreach(var c in scratch)
                if(Math.Abs(c.Station-best.Station)>LocalBranchMetres)other=Math.Min(other,c.Outside);
            // Smoothly switch off the nearest-branch override as two nonlocal
            // constraints become equally close. The smooth kernel blend remains
            // continuous there, rather than snapping to one of the two heights.
            double dominance=Smooth((other-best.Outside)/1.5);
            // Sample the reference height at the road station, not the query
            // point, so the transition width does not shrink as we move away.
            var anchor=best.Segment.Owner.Region.Sample(Clamp(best.Station-best.Segment.Owner.Region.StartStation,0,EndlessRegion.StationLength));
            double width=TerrainTransition.Width(NaturalHeight(anchor.X,anchor.Z)-anchor.Y);
            // Do not extend the nearest-branch override into the shared
            // saddle. Restore the original short fade in contested space.
            // At a branch tie the common kernel owns the height field.
            width=Clamp(Lerp(3,width,Smooth((other-best.Outside-6)/14)),3,TerrainTransition.MaxWidth);
            double coverage=TerrainTransition.Coverage(support.outside,SupportApron,width);
            return Lerp(blended,support.height,coverage*dominance);
        }
    }
}
