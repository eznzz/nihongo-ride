using System;
namespace NihongoRide.Core
{
    public sealed class DawnCycle
    {
        public readonly double Rise, UpperHold, Return, LowerHold;
        public readonly bool Cyclic;
        public double Duration => Rise + UpperHold + Return + LowerHold;
        public DawnCycle(double rise = 1200, double upperHold = 600, double returnTime = 1200, double lowerHold = 600, bool cyclic = true)
        {
            Rise = Validate(rise, true); UpperHold = Validate(upperHold, false);
            Return = Validate(returnTime, true); LowerHold = Validate(lowerHold, false);
            Cyclic = cyclic;
            if (double.IsInfinity(Duration)) throw new ArgumentOutOfRangeException(nameof(rise));
        }
        private static double Validate(double v, bool positive)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0 || (positive && v == 0))
                throw new ArgumentOutOfRangeException(nameof(v));
            return v;
        }
        public DawnLighting Sample(double elapsed)
        {
            elapsed = Validate(elapsed, false);
            double t = Cyclic ? elapsed % Duration : Math.Min(elapsed, Rise);
            if (t < Rise) return new DawnLighting(DynamicDawn.Blend(0, 1, (float)(t / Rise)));
            if (!Cyclic || t < Rise + UpperHold) return new DawnLighting(1);
            t -= Rise + UpperHold;
            if (t < Return) return new DawnLighting(DynamicDawn.Blend(1, 0, (float)(t / Return)));
            return new DawnLighting(0);
        }
    }
}
