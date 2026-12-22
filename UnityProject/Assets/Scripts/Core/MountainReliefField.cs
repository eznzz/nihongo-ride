using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    public readonly struct MountainReliefControl
    {
        public readonly double X,Z,Correction;
        public MountainReliefControl(double x,double z,double correction)
        {
            if(!Finite(x)||!Finite(z)||!Finite(correction))throw new ArgumentOutOfRangeException();
            X=x;Z=z;Correction=correction;
        }
        static bool Finite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
    }
    // Immutable finite spatial field. Streaming regional control providers are a separate layer.
    public sealed class MountainReliefField
    {
        readonly Dictionary<(long,long),List<MountainReliefControl>> cells=new Dictionary<(long,long),List<MountainReliefControl>>();
        readonly double radius;
        public int Count {get;}
        public MountainReliefField(IEnumerable<MountainReliefControl> controls,double radius=256)
        {
            MountainReliefCorrection.Weight(0,radius);
            this.radius=radius;
            var ordered=new List<MountainReliefControl>(controls);
            ordered.Sort((a,b)=>{int c=a.X.CompareTo(b.X);if(c!=0)return c;c=a.Z.CompareTo(b.Z);return c!=0?c:a.Correction.CompareTo(b.Correction);});
            Count=ordered.Count;
            foreach(var p in ordered)
            {
                var key=(Cell(p.X),Cell(p.Z));
                if(!cells.TryGetValue(key,out var list)){list=new List<MountainReliefControl>();cells.Add(key,list);}
                list.Add(p);
            }
        }
        long Cell(double x)=>(long)Math.Floor(x/radius);
        public double Correction(double x,double z)
        {
            if(double.IsNaN(x)||double.IsInfinity(x)||double.IsNaN(z)||double.IsInfinity(z))throw new ArgumentOutOfRangeException();
            long cx=Cell(x),cz=Cell(z);
            double sum=0,weights=0;
            for(long i=cx-1;i<=cx+1;i++)for(long j=cz-1;j<=cz+1;j++)
            {
                if(!cells.TryGetValue((i,j),out var list))continue;
                foreach(var p in list)
                {
                    double dx=x-p.X,dz=z-p.Z;
                    double w=MountainReliefCorrection.Weight(Math.Sqrt(dx*dx+dz*dz),radius);
                    sum+=w*p.Correction;weights+=w;
                }
            }
            // Positive background weight prevents singularity and preserves C2 at support edges.
            return sum/(1+weights);
        }
        public double Height(double naturalHeight,double x,double z)=>naturalHeight+Correction(x,z);
    }
}
