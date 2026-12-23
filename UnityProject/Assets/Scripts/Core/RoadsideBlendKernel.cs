using System;
namespace NihongoRide.Core
{
    public static class RoadsideBlendKernel
    {
        // Broader inverse-quartic shoulder with compact C2 cutoff.
        public const double SofteningMetres=12;
        public static double Weight(double distanceSquared,double radius)
        {
            if(!(distanceSquared>=0&&distanceSquared<double.PositiveInfinity&&radius>0&&radius<double.PositiveInfinity))
                throw new ArgumentOutOfRangeException();
            double q=distanceSquared/(radius*radius);
            if(q>=1)return 0;
            double v=1-q;
            double d=distanceSquared+SofteningMetres*SofteningMetres;
            return 8*v*v*v/(d*d);
        }
        // Preserve the integrated weight along an ideal straight road at its edge.
        // Integral of (x*x+s*s)^-2 over the real line scales as s^-3.
        public static double CoupledWeight(double distanceSquared,double radius)
        {
            double ratio=SofteningMetres/2;
            return Weight(distanceSquared,radius)*ratio*ratio*ratio;
        }
    }
}
