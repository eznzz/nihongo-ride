using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Conservative planar capsule broad/narrow phase. Height is deliberately ignored.
    public static class RoadClearance
    {
        const double Cell=32, Step=1;
        struct Segment
        {
            public double X,Z,U,V,S,T,R;
        }
        static double PointDistance(double x,double z,Segment b)
        {
            double dx=b.U-b.X,dz=b.V-b.Z;
            double n=dx*dx+dz*dz;
            double t=n==0?0:Math.Max(0,Math.Min(1,((x-b.X)*dx+(z-b.Z)*dz)/n));
            double a=x-b.X-t*dx,c=z-b.Z-t*dz;
            return a*a+c*c;
        }
        static double Cross(double x,double z,double u,double v)=>x*v-z*u;
        static double DistanceSquared(Segment a,Segment b)
        {
            double dx=a.U-a.X,dz=a.V-a.Z,ex=b.U-b.X,ez=b.V-b.Z;
            double det=Cross(dx,dz,ex,ez);
            if(Math.Abs(det)>1e-12)
            {
                double x=b.X-a.X,z=b.Z-a.Z;
                double t=Cross(x,z,ex,ez)/det,u=Cross(x,z,dx,dz)/det;
                if(t>=0&&t<=1&&u>=0&&u<=1)return 0;
            }
            return Math.Min(Math.Min(PointDistance(a.X,a.Z,b),PointDistance(a.U,a.V,b)),
                Math.Min(PointDistance(b.X,b.Z,a),PointDistance(b.U,b.V,a)));
        }
        public static bool IsClear(SerpentineRoute route,double halfWidth=4.25,double clearance=2)
        {
            if(route==null)throw new ArgumentNullException(nameof(route));
            if(!(halfWidth>=4.25&&halfWidth<=10.25&&clearance>=0&&clearance<=10))
                throw new ArgumentOutOfRangeException();
            // 1 cm covers chord sagitta at 1 m sampling and radius >=15 m.
            double radius=halfWidth+clearance/2+.01;
            var grid=new Dictionary<(long,long),List<Segment>>();
            var a=route.Sample(0);
            for(double s=0;s<route.Length;)
            {
                double t=Math.Min(route.Length,s+Step);
                var b=route.Sample(t);
                var seg=new Segment{X=a.X,Z=a.Z,U=b.X,V=b.Z,S=s,T=t,R=radius};
                long x0=(long)Math.Floor((Math.Min(seg.X,seg.U)-radius)/Cell);
                long x1=(long)Math.Floor((Math.Max(seg.X,seg.U)+radius)/Cell);
                long z0=(long)Math.Floor((Math.Min(seg.Z,seg.V)-radius)/Cell);
                long z1=(long)Math.Floor((Math.Max(seg.Z,seg.V)+radius)/Cell);
                for(long x=x0;x<=x1;x++)for(long z=z0;z<=z1;z++)
                {
                    if(!grid.TryGetValue((x,z),out var list))continue;
                    foreach(var prior in list)
                    {
                        // Local capsule overlap is inherent in a continuous road.
                        // Exclude only the local arc neighborhood, not whole elements.
                        double local=2*15*Math.Asin(Math.Min(1,(radius+prior.R)/30))+2*Step;
                        if(seg.S-prior.T<=local)continue;
                        double limit=radius+prior.R;
                        if(DistanceSquared(seg,prior)<limit*limit)return false;
                    }
                }
                for(long x=x0;x<=x1;x++)for(long z=z0;z<=z1;z++)
                {
                    if(!grid.TryGetValue((x,z),out var list))grid[(x,z)]=list=new List<Segment>();
                    list.Add(seg);
                }
                a=b;s=t;
            }
            return true;
        }
        public static bool TryGenerate(int seed,int turns,int attempts,out SerpentineRoute route)
        {
            if(attempts<1||attempts>256)throw new ArgumentOutOfRangeException(nameof(attempts));
            for(int i=0;i<attempts;i++)
            {
                var candidate=VariableSerpentine.Generate(unchecked(seed+i*7919),turns);
                if(IsClear(candidate,10.25,2)){route=candidate;return true;}
            }
            route=null;return false;
        }
    }
}
