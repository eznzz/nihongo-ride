using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // One additional paved strip; shoulders move out with the outer paved edge.
    // Negative side is left relative to increasing station.
    public readonly struct TurnoutProfile
    {
        public readonly double Start, Entry, FullLength, Exit, Width;
        public readonly int Side;
        public double FullStart=>Start+Entry;
        public double FullEnd=>FullStart+FullLength;
        public double End=>FullEnd+Exit;
        public double ParkStation=>FullStart+FullLength*.5;
        public double ParkOffset=>Side*(MountainRoad.LaneWidth+Width*.5);
        public TurnoutProfile(double start,double entry,double fullLength,double exit,double width,int side)
        {
            if(!(start>=0&&start<double.PositiveInfinity&&entry>=12&&entry<=42&&
                exit>=12&&exit<=42&&fullLength>=12&&fullLength<=50&&width>=2.8&&width<=6&&
                (side==-1||side==1)))throw new ArgumentOutOfRangeException();
            // The maximum derivative of quintic smoothstep is 1.875.
            if(1.875*width/Math.Min(entry,exit)>.4+1e-10)
                throw new ArgumentException("Turnout taper too abrupt.");
            Start=start;Entry=entry;FullLength=fullLength;Exit=exit;Width=width;Side=side;
        }
        static double Smooth(double t)=>t*t*t*(10+t*(-15+6*t));
        public double Extra(double station)
        {
            if(double.IsNaN(station)||double.IsInfinity(station))throw new ArgumentOutOfRangeException(nameof(station));
            if(station<=Start||station>=End)return 0;
            if(station<FullStart)return Width*Smooth((station-Start)/Entry);
            if(station>FullEnd)return Width*Smooth((End-station)/Exit);
            return Width;
        }
    }

    // Immutable sorted profiles belonging to one finite route.
    public sealed class TurnoutLayout
    {
        public const double StraightMargin=8, MinimumGap=80;
        readonly TurnoutProfile[] profiles;
        public SerpentineRoute Route { get; }
        public int Count=>profiles.Length;
        public TurnoutProfile this[int index]=>profiles[index];

        public TurnoutLayout(SerpentineRoute route,IEnumerable<TurnoutProfile> source)
        {
            Route=route??throw new ArgumentNullException(nameof(route));
            if(source==null)throw new ArgumentNullException(nameof(source));
            var list=new List<TurnoutProfile>(source);
            list.Sort((a,b)=>a.Start.CompareTo(b.Start));
            profiles=list.ToArray();
            double previousEnd=double.NegativeInfinity;
            foreach(var p in profiles)
            {
                if(p.Start-previousEnd<MinimumGap-1e-8||!IsStraight(route,p.Start,p.End)||
                    !(p.Width>=2.8&&p.Width<=6))throw new ArgumentException("Invalid turnout interval.");
                previousEnd=p.End;
            }
        }
        public static bool IsStraight(SerpentineRoute route,double start,double end)
        {
            if(!(start>=0&&end>start&&end<=route.Length))return false;
            for(int i=0;i<route.Count;i++)
            {
                var e=route.Element(i);
                if(e.EntryCurvature==0&&e.PeakCurvature==0&&start>=route.Start(i)+StraightMargin-1e-8&&
                    end<=route.Start(i)+e.Length-StraightMargin+1e-8)return true;
            }
            return false;
        }
        public double Extra(double station,int side)
        {
            if((side!=-1&&side!=1)||double.IsNaN(station)||double.IsInfinity(station))throw new ArgumentOutOfRangeException();
            int lo=0,hi=profiles.Length-1;
            while(lo<=hi)
            {
                int i=(lo+hi)/2;var p=profiles[i];
                if(station<p.Start)hi=i-1;
                else if(station>p.End)lo=i+1;
                else return p.Side==side?p.Extra(station):0;
            }
            return 0;
        }
        public double ShoulderEdge(double station,int side)
            => MountainRoad.LaneWidth+MountainRoad.ShoulderWidth+Extra(station,side);
        public double PavedEdge(double station,int side)
            => MountainRoad.LaneWidth+Extra(station,side);

        // Route-local positions in double precision; caller provides natural world-space
        // terrain height in the same coordinate system. No terrain sampler => no plan.
        // Cut/fill thresholds are provisional, not road engineering standards.
        public static TurnoutLayout Generate(SerpentineRoute route,int seed,
            Func<double,double,double> naturalHeight,bool requireMenu=true)
        {
            if(route==null||naturalHeight==null)throw new ArgumentNullException();
            var random=new Random(seed);
            var result=new List<TurnoutProfile>();
            double previousEnd=double.NegativeInfinity;
            if(requireMenu)
            {
                var menu=new TurnoutProfile(8,16,32,16,3.2,-1);
                if(!IsStraight(route,menu.Start,menu.End)||!Score(route,menu,naturalHeight,out _))
                    throw new InvalidOperationException("Initial left menu turnout does not fit the terrain.");
                result.Add(menu);previousEnd=menu.End;
            }
            for(int i=0;i<route.Count;i++)
            {
                var e=route.Element(i);
                if(e.EntryCurvature!=0||e.PeakCurvature!=0)continue;
                double start=route.Start(i)+StraightMargin,end=route.Start(i)+e.Length-StraightMargin;
                double cursor=Math.Max(start,previousEnd+MinimumGap);
                while(end-cursor>=36)
                {
                    bool accepted=false;
                    // Bounded proposals: variable width, plateau, independent tapers, spacing.
                    for(int attempt=0;attempt<6;attempt++)
                    {
                        double width=2.8+3.2*random.NextDouble();
                        double minTaper=Math.Max(12,1.875*width/.4);
                        double entry=minTaper+random.NextDouble()*8,exit=minTaper+random.NextDouble()*8;
                        double full=12+38*random.NextDouble();
                        double available=end-cursor-entry-full-exit;
                        if(available<0)continue;
                        double s=cursor+Math.Min(available,55)*random.NextDouble();
                        var left=new TurnoutProfile(s,entry,full,exit,width,-1);
                        var right=new TurnoutProfile(s,entry,full,exit,width,1);
                        bool l=Score(route,left,naturalHeight,out double a),r=Score(route,right,naturalHeight,out double b);
                        if(!l&&!r)continue;
                        bool chooseLeft=l&&(!r||a<b-.05||(Math.Abs(a-b)<=.05&&random.Next(2)==0));
                        var pick=chooseLeft?left:right;
                        result.Add(pick);previousEnd=pick.End;
                        cursor=previousEnd+MinimumGap+random.NextDouble()*130;
                        accepted=true;break;
                    }
                    if(!accepted)cursor+=40; // bounded progress, even across wholly unsuitable terrain
                }
            }
            var layout=new TurnoutLayout(route,result);
            if(!RoadFootprintClearance.IsClear(route,layout))
                throw new InvalidOperationException("Road or turnout footprint overlaps another road.");
            return layout;
        }
        static bool Score(SerpentineRoute route,TurnoutProfile p,Func<double,double,double> height,out double score)
        {
            score=0;int count=0;
            int samples=(int)Math.Ceiling((p.End-p.Start)/3);
            for(int i=0;i<=samples;i++)
            {
                double s=p.Start+(p.End-p.Start)*i/samples;
                var st=route.Sample(s);
                if(Math.Abs(st.Grade)>.055)return false;
                double extra=p.Extra(s);
                // Evaluate the newly occupied shoulder/turnout corridor and a 1 m support apron.
                for(int j=0;j<=4;j++)
                {
                    double o=p.Side*(MountainRoad.LaneWidth+MountainRoad.ShoulderWidth+(extra+1)*j/4);
                    var point=st.Point(o);
                    double difference=Math.Abs(height(point.x,point.z)-point.y);
                    if(!(difference<=2))return false;
                    score+=difference;count++;
                }
            }
            score/=count;
            return score<=1.2;
        }
    }
}
