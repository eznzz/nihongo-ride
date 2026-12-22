using System;
namespace NihongoRide.Core
{
    // Independent prototype: globally indexed elevation anchors. No dependence
    // on region generation order, cached regions or final carved terrain.
    public sealed class CoherentElevationProfile
    {
        public const double AnchorSpacing=640, InitialFlat=80, GradeLimit=.08, GradeRateLimit=.001;
        readonly NaturalMountainHeight natural;
        readonly Func<long,(double x,double z)> anchorPosition;
        public CoherentElevationProfile(int seed,Func<long,(double x,double z)> anchorPosition)
        {
            natural=new NaturalMountainHeight(seed);
            this.anchorPosition=anchorPosition??throw new ArgumentNullException(nameof(anchorPosition));
        }
        // Fixed bounded elevation range guarantees the derivative bounds for
        // every pair of independently generated anchors, without history.
        // This is a conservative prototype, not an optimal terrain fit.
        public double AnchorHeight(long index)
        {
            if(index<0||index>2000000000L)throw new ArgumentOutOfRangeException(nameof(index));
            var p=anchorPosition(index);
            return Math.Max(96,Math.Min(119,natural.Height(p.x,p.z)));
        }
        public (double height,double grade,double gradeRate) Sample(double station)
        {
            if(!(station>=0&&station<=AnchorSpacing*1999999999L))throw new ArgumentOutOfRangeException(nameof(station));
            if(station<=InitialFlat)return(AnchorHeight(0),0,0);
            long i=(long)Math.Floor(station/AnchorSpacing);
            double start=i==0?InitialFlat:i*AnchorSpacing;
            double length=(i+1)*AnchorSpacing-start;
            double t=(station-start)/length;
            double a=AnchorHeight(i),d=AnchorHeight(i+1)-a;
            double t2=t*t,t3=t2*t;
            return(a+d*t3*(10+t*(-15+6*t)),
                d*30*t2*(1-t)*(1-t)/length,
                d*60*t*(1-t)*(1-2*t)/(length*length));
        }
    }
}
