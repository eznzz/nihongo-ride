using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Finite mathematical prototype. No render mesh or terrain assumptions.
    public sealed class SerpentineRoute
    {
        readonly SerpentineElement[] elements;
        readonly double[] starts, headings, xs, zs;
        public double Length => starts[elements.Length];
        public int Count => elements.Length;
        public SerpentineElement Element(int index)=>elements[index];
        public double Start(int index)=>starts[index];
        public SerpentineRoute(IEnumerable<SerpentineElement> source)
        {
            elements=new List<SerpentineElement>(source).ToArray();
            if(elements.Length==0) throw new ArgumentException("Empty route");
            starts=new double[elements.Length+1]; headings=new double[starts.Length];
            xs=new double[starts.Length]; zs=new double[starts.Length];
            for(int i=0;i<elements.Length;i++)
            {
                var e=elements[i];
                if(!(e.Length>0)) throw new ArgumentException("Invalid element");
                starts[i+1]=starts[i]+e.Length;
                headings[i+1]=headings[i]+e.TurnAngle;
                var p=Integrate(i,e.Length);
                xs[i+1]=p.x; zs[i+1]=p.z;
            }
        }
        (double x,double z) Integrate(int i,double distance)
        {
            double x=xs[i],z=zs[i];
            int count=(int)Math.Ceiling(distance/.25);
            if(count==0)return(x,z);
            double step=distance/count;
            for(int j=0;j<count;j++)
            {
                double h=headings[i]+elements[i].Sample((j+.5)*step).heading;
                x+=Math.Sin(h)*step; z+=Math.Cos(h)*step;
            }
            return(x,z);
        }
        public MountainRoadStation Sample(double s)
        {
            if(!(s>=0&&s<=Length))throw new ArgumentOutOfRangeException(nameof(s));
            int i=Array.BinarySearch(starts,s);
            if(i<0)i=~i-1;
            i=Math.Min(i,elements.Length-1);
            double d=Math.Min(elements[i].Length,s-starts[i]);
            var p=Integrate(i,d); var a=elements[i].Sample(d);
            return new MountainRoadStation(s,p.x,0,p.z,headings[i]+a.heading,a.curvature,0,-.04*a.curvature/(1.0/15));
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
