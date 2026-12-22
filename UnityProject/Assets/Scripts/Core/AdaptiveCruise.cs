using System;

namespace NihongoRide.Core
{
    // Stateless longitudinal controller; grade is rise/run, curvature is inverse metres.
    public static class AdaptiveCruise
    {
        private static double Clamp(double x,double lo,double hi)
        {
            if(double.IsNaN(x)||double.IsInfinity(x)) throw new ArgumentOutOfRangeException(nameof(x));
            return Math.Max(lo,Math.Min(hi,x));
        }
        public static double TargetKph(double requestedKph,double curvature,double wetness,double distanceToCurveMetres=0)
        {
            double requested=Clamp(requestedKph,0,55)/3.6;
            double k=Math.Abs(Clamp(curvature,-1,1));
            double grip=AsphaltGrip.Factors(wetness).lateral;
            double distance=Clamp(distanceToCurveMetres,0,10000);
            if(k<1e-6) return requested*3.6;
            double corner=Math.Sqrt(1.8*grip/k);
            double approach=Math.Sqrt(corner*corner+2*1.2*grip*distance);
            return Math.Min(requested,approach)*3.6;
        }
        public static (double throttle,double brake) Command(double speedKph,double targetKph,double grade,double wetness)
        {
            double error=Clamp(targetKph,0,55)-Clamp(speedKph,0,300);
            double slope=Clamp(grade,-.15,.15);
            // Stronger recovery below target; preserve the accepted overspeed response.
            double gain=error>0?1.15:.45;
            double acceleration=Clamp(gain*error/3.6+9.81*slope/Math.Sqrt(1+slope*slope)+.12,-4,2);
            if(acceleration>=0)
                return (Clamp(acceleration/2.5,0,1),0);
            // Invert the squared pedal response; nominal mass and calibrated tyre radius.
            double available=2*(650+340)*AsphaltGrip.Factors(wetness).longitudinal/(950*.3165);
            return (0,Math.Sqrt(Clamp(-acceleration/available,0,1)));
        }
    }
}
