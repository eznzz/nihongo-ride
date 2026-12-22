using System;
namespace NihongoRide.Core
{
    // Open-loop pedal shaping, not ABS. Provisional torque envelope per wheel.
    public static class CruiseBrake
    {
        public static double Torque(double pedal,bool front,double wetness,double speedKph)
        {
            double p=Math.Max(0,Math.Min(1,pedal));
            double grip=AsphaltGrip.Factors(wetness).longitudinal;
            double moving=(front?650:340)*grip*p*p;
            double hold=(front?1100:700)*p;
            double blend=Math.Max(0,Math.Min(1,(5-speedKph)/4));
            return moving+(hold-moving)*blend;
        }
    }
}
