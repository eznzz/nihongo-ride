using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Finite mathematical prototype. No render mesh or terrain assumptions.
    public sealed class SerpentineRoute
    {
        readonly SerpentineElement[] elements;
        readonly double[] starts, headings, xs, zs;
        readonly double[][] cacheX, cacheZ;
        readonly double[] steps;
        readonly SerpentineElevation elevation;
        readonly Func<double,(double height,double grade)> heightSampler;
        public double Length => starts[elements.Length];
        public int Count => elements.Length;
        public SerpentineElement Element(int index)=>elements[index];
        public double Start(int index)=>starts[index];
        public SerpentineRoute(IEnumerable<SerpentineElement> source, SerpentineElevation elevation=null,
            Func<double,(double height,double grade)> heightSampler=null)
        {
            this.elevation=elevation;this.heightSampler=heightSampler;
            elements=new List<SerpentineElement>(source).ToArray();
            if(elements.Length==0) throw new ArgumentException("Empty route");
            starts=new double[elements.Length+1]; headings=new double[starts.Length];
            xs=new double[starts.Length]; zs=new double[starts.Length];
            cacheX=new double[elements.Length][]; cacheZ=new double[elements.Length][]; steps=new double[elements.Length];
            for(int i=0;i<elements.Length;i++)
            {
                var e=elements[i];
                if(!(e.Length>0)) throw new ArgumentException("Invalid element");
                starts[i+1]=starts[i]+e.Length;
                headings[i+1]=headings[i]+e.TurnAngle;
                int count=checked((int)Math.Ceiling(e.Length/.25));
                double step=steps[i]=e.Length/count;
                var cx=cacheX[i]=new double[count+1]; var cz=cacheZ[i]=new double[count+1];
                cx[0]=xs[i]; cz[0]=zs[i];
                for(int j=0;j<count;j++)
                {
                    double heading=headings[i]+e.Sample((j+.5)*step).heading;
                    cx[j+1]=cx[j]+Math.Sin(heading)*step;
                    cz[j+1]=cz[j]+Math.Cos(heading)*step;
                }
                xs[i+1]=cx[count]; zs[i+1]=cz[count];
            }
        }
        (double x,double z) Integrate(int i,double distance)
        {
            double step=steps[i];
            int j=Math.Min((int)(distance/step),cacheX[i].Length-1);
            double rest=distance-j*step;
            if(j==cacheX[i].Length-1) return(cacheX[i][j],cacheZ[i][j]);
            double heading=headings[i]+elements[i].Sample(j*step+rest*.5).heading;
            return(cacheX[i][j]+Math.Sin(heading)*rest,cacheZ[i][j]+Math.Cos(heading)*rest);
        }
        public MountainRoadStation Sample(double s)
        {
            if(!(s>=0&&s<=Length))throw new ArgumentOutOfRangeException(nameof(s));
            int i=Array.BinarySearch(starts,s);
            if(i<0)i=~i-1;
            i=Math.Min(i,elements.Length-1);
            double d=Math.Min(elements[i].Length,s-starts[i]);
            var p=Integrate(i,d); var a=elements[i].Sample(d);
            var vertical=heightSampler!=null?heightSampler(s):elevation==null?(height:0.0,grade:0.0):elevation.Sample(s);
            return new MountainRoadStation(s,p.x,vertical.height,p.z,headings[i]+a.heading,a.curvature,vertical.grade,-.04*a.curvature/(1.0/15));
        }
        public static SerpentineRoute Reference(int seed)
        {
            var random=new Random(seed);
            double sign=random.Next(2)==0?1:-1;
            return new SerpentineRoute(new[]{
                SerpentineElement.Straight(80),
                SerpentineElement.Turn(25+random.NextDouble()*10,sign*Math.PI,12),
                SerpentineElement.Straight(100+random.NextDouble()*60),
                SerpentineElement.Turn(25+random.NextDouble()*10,-sign*Math.PI,12),
                SerpentineElement.Straight(100)});
        }
    }
}

