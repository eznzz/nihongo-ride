using System;
namespace NihongoRide.Core
{
    // Spatially compact C2 correction around a broad terrain control point.
    // Not a road cut/fill operator; overlapping controls require separate validation.
    public static class MountainReliefCorrection
    {
        public const double DefaultRadius=256;
        public static double Weight(double distance,double radius=DefaultRadius)
        {
            if(double.IsNaN(distance)||double.IsInfinity(distance)||distance<0)
                throw new ArgumentOutOfRangeException(nameof(distance));
            if(double.IsNaN(radius)||double.IsInfinity(radius)||radius<=0)
                throw new ArgumentOutOfRangeException(nameof(radius));
            double u=distance/radius;
            if(u>=1)return 0;
            double v=1-u*u;
            return v*v*v;
        }
        public static double Apply(double naturalHeight,double correction,double distance,double radius=DefaultRadius)
        {
            if(double.IsNaN(naturalHeight)||double.IsInfinity(naturalHeight))
                throw new ArgumentOutOfRangeException(nameof(naturalHeight));
            if(double.IsNaN(correction)||double.IsInfinity(correction))
                throw new ArgumentOutOfRangeException(nameof(correction));
            return naturalHeight+correction*Weight(distance,radius);
        }
        // Maximum gradient magnitude of a single radial correction.
        public static double PeakGradient(double correction,double radius=DefaultRadius)
        {
            Weight(0,radius);
            if(double.IsNaN(correction)||double.IsInfinity(correction))
                throw new ArgumentOutOfRangeException(nameof(correction));
            return 96.0/(25*Math.Sqrt(5))*Math.Abs(correction)/radius;
        }
    }
}
