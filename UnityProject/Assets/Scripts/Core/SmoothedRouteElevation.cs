using System;
namespace NihongoRide.Core
{
    // Bounded convolution of a deterministic natural-height target along
    // global station. No forced zero grade at region boundaries.
    public sealed class SmoothedRouteElevation
    {
        public const double Radius=4096, Step=32, FlatLength=80, BlendLength=2048;
        readonly Func<double,double> target;
        readonly double radius;
        readonly double blendLength;
        readonly double initial;
        public SmoothedRouteElevation(Func<double,double> target,double radius=Radius,double blendLength=BlendLength)
        {
            this.target=target??throw new ArgumentNullException(nameof(target));
            if(!(radius>=1024&&radius<=8192&&blendLength>=1024&&blendLength<=8192))throw new ArgumentOutOfRangeException();
            this.radius=radius;this.blendLength=blendLength;
            initial=Filtered(0).height;
        }
        // Fixed global lattice, compact C2 kernel. Normalization and its
        // derivatives are included so lattice phase cannot cause seams.
        (double height,double grade,double gradeRate) Filtered(double station)
        {
            long first=(long)Math.Floor((station-radius)/Step);
            long last=(long)Math.Ceiling((station+radius)/Step);
            double n=0,d=0,n1=0,d1=0,n2=0,d2=0;
            for(long i=first;i<=last;i++)
            {
                double x=i*Step,u=(station-x)/radius,v=1-u*u;
                if(v<=0)continue;
                double y=target(Math.Max(0,x));
                if(!(y>=12&&y<=208))throw new ArgumentOutOfRangeException("target","Natural height outside supported range.");
                double w=v*v*v,w1=-6*u*v*v/radius,w2=(-6*v*v+24*u*u*v)/(radius*radius);
                n+=w*y;d+=w;n1+=w1*y;d1+=w1;n2+=w2*y;d2+=w2;
            }
            double h=n/d,g=(n1-h*d1)/d;
            return(h,g,(n2-h*d2-2*g*d1)/d);
        }
        public (double height,double grade,double gradeRate) Sample(double station)
        {
            if(!(station>=0&&station<=1e12))throw new ArgumentOutOfRangeException(nameof(station));
            if(station<=FlatLength)return(initial,0,0);
            var f=Filtered(station);
            if(station>=FlatLength+blendLength)return f;
            double t=(station-FlatLength)/blendLength,v=1-t;
            double w=t*t*t*(10+t*(-15+6*t));
            double w1=30*t*t*v*v/blendLength,w2=60*t*v*(1-2*t)/(blendLength*blendLength);
            double delta=f.height-initial;
            return(initial+w*delta,w*f.grade+w1*delta,w*f.gradeRate+2*w1*f.grade+w2*delta);
        }
    }
}
