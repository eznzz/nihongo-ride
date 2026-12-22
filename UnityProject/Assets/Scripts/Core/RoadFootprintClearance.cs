using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // Horizontal swept quadrilateral footprints including actual asymmetric shoulders.
    // Adjacent cells share exactly one cross-section. Convex CCW cells on opposite
    // sides of that section cannot overlap. Every other pair checks actual overlap;
    // only the clearance BUFFER has a short local-join exemption.
    public static class RoadFootprintClearance
    {
        const double Step=1, Cell=32, Approximation=.025;
        struct Point
        {
            public double X,Z;
            public Point(double x,double z){X=x;Z=z;}
        }
        sealed class Quad
        {
            public Point[] P;
            public double S,T,MinX,MinZ,MaxX,MaxZ;
        }
        static double Cross(Point a,Point b,Point c)=>(b.X-a.X)*(c.Z-a.Z)-(b.Z-a.Z)*(c.X-a.X);
        static Point Edge(MountainRoadStation s,double offset)
        {
            var p=s.Point(offset);return new Point(p.x,p.z);
        }
        static double Width(TurnoutLayout layout,double s,int side,double reserve)
            => layout==null?reserve:layout.ShoulderEdge(s,side);
        static double PointDistance(Point a,Point b,Point c)
        {
            double x=c.X-b.X,z=c.Z-b.Z,n=x*x+z*z;
            double t=n>0?Math.Max(0,Math.Min(1,((a.X-b.X)*x+(a.Z-b.Z)*z)/n)):0;
            double dx=a.X-b.X-t*x,dz=a.Z-b.Z-t*z;
            return dx*dx+dz*dz;
        }
        static bool Separated(Point[] a,Point[] b)
        {
            for(int i=0;i<4;i++)
            {
                var p=a[i];var q=a[(i+1)%4];
                double nx=q.Z-p.Z,nz=p.X-q.X;
                double aMin=double.PositiveInfinity,bMin=aMin,aMax=double.NegativeInfinity,bMax=aMax;
                for(int j=0;j<4;j++)
                {
                    double x=nx*a[j].X+nz*a[j].Z,y=nx*b[j].X+nz*b[j].Z;
                    aMin=Math.Min(aMin,x);aMax=Math.Max(aMax,x);
                    bMin=Math.Min(bMin,y);bMax=Math.Max(bMax,y);
                }
                if(aMax<bMin||bMax<aMin)return true;
            }
            return false;
        }
        static double Distance(Point[] a,Point[] b)
        {
            if(!Separated(a,b)&&!Separated(b,a))return 0;
            double best=double.PositiveInfinity;
            for(int i=0;i<4;i++)for(int j=0;j<4;j++)
            {
                best=Math.Min(best,PointDistance(a[i],b[j],b[(j+1)%4]));
                best=Math.Min(best,PointDistance(b[i],a[j],a[(j+1)%4]));
            }
            return best;
        }

        public static bool IsClear(SerpentineRoute route,TurnoutLayout layout=null,double clearance=2,double reserveHalfWidth=4.25)
        {
            if(route==null)throw new ArgumentNullException(nameof(route));
            if(layout!=null&&!ReferenceEquals(layout.Route,route))throw new ArgumentException("Wrong route layout.");
            if(!(reserveHalfWidth>=4.25&&reserveHalfWidth<=10.25)||layout!=null&&reserveHalfWidth!=4.25)
                throw new ArgumentOutOfRangeException(nameof(reserveHalfWidth));
            if(!(clearance>=0&&clearance<=5))throw new ArgumentOutOfRangeException(nameof(clearance));
            var grid=new Dictionary<(long,long),List<Quad>>();
            var checkedQuads=new HashSet<Quad>();
            var a=route.Sample(0);
            for(double s=0;s<route.Length;)
            {
                double t=Math.Min(route.Length,s+Step);
                // Avoid a terminal sub-millimetre sliver due to roundoff without
                // increasing the sample spacing by a meaningful amount.
                if(route.Length-t<1e-6)t=route.Length;
                var b=route.Sample(t);
                var q=new Quad{S=s,T=t,P=new[]{
                    Edge(a,-Width(layout,s,-1,reserveHalfWidth)),Edge(a,Width(layout,s,1,reserveHalfWidth)),
                    Edge(b,Width(layout,t,1,reserveHalfWidth)),Edge(b,-Width(layout,t,-1,reserveHalfWidth))}};
                for(int i=0;i<4;i++)if(!(Cross(q.P[i],q.P[(i+1)%4],q.P[(i+2)%4])>1e-10))return false;
                double minX=double.PositiveInfinity,minZ=minX,maxX=double.NegativeInfinity,maxZ=maxX;
                foreach(var p in q.P){minX=Math.Min(minX,p.X);minZ=Math.Min(minZ,p.Z);maxX=Math.Max(maxX,p.X);maxZ=Math.Max(maxZ,p.Z);}
                q.MinX=minX;q.MinZ=minZ;q.MaxX=maxX;q.MaxZ=maxZ;
                double pad=clearance+2*Approximation;
                long x0=(long)Math.Floor((minX-pad)/Cell),x1=(long)Math.Floor((maxX+pad)/Cell);
                long z0=(long)Math.Floor((minZ-pad)/Cell),z1=(long)Math.Floor((maxZ+pad)/Cell);
                checkedQuads.Clear();
                for(long x=x0;x<=x1;x++)for(long z=z0;z<=z1;z++)
                {
                    if(!grid.TryGetValue((x,z),out var list))continue;
                    foreach(var prior in list)
                    {
                        if(!checkedQuads.Add(prior))continue;
                        double gap=s-prior.T;
                        if(gap<=1e-8)continue; // only immediate contiguous cells
                        // Local connected road can be separated by less than the nominal
                        // buffer along its own length. Actual overlap is NEVER exempt here.
                        double local=(clearance+2*Approximation)/(1-reserveHalfWidth/15.0)+2*Step;
                        double required=gap<=local?2*Approximation:clearance+2*Approximation;
                        double dx=Math.Max(0,Math.Max(q.MinX-prior.MaxX,prior.MinX-q.MaxX));
                        double dz=Math.Max(0,Math.Max(q.MinZ-prior.MaxZ,prior.MinZ-q.MaxZ));
                        if(dx*dx+dz*dz>=required*required)continue;
                        if(Distance(q.P,prior.P)<required*required)return false;
                    }
                }
                for(long x=x0;x<=x1;x++)for(long z=z0;z<=z1;z++)
                {
                    if(!grid.TryGetValue((x,z),out var list))grid[(x,z)]=list=new List<Quad>();
                    list.Add(q);
                }
                a=b;s=t;
            }
            return true;
        }
    }
}

