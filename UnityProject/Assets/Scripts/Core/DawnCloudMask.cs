using System;
namespace NihongoRide.Core
{
    public static class DawnCloudMask
    {
        public static float Sample(DawnCycle cycle, double elapsed)
        {
            if (cycle == null) throw new ArgumentNullException(nameof(cycle));
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (!cycle.Cyclic) return 0f;
            double t = elapsed % cycle.Duration;
            if (t < cycle.Rise)
            {
                if (t < cycle.Rise * .25)
                    return DynamicDawn.Blend(1,0,(float)(t/(cycle.Rise*.25)));
                if (cycle.UpperHold == 0 && t >= cycle.Rise*.75)
                    return DynamicDawn.Blend(0,1,(float)((t-cycle.Rise*.75)/(cycle.Rise*.25)));
                return 0f;
            }
            t -= cycle.Rise;
            if (t < cycle.UpperHold)
                return DynamicDawn.Blend(0,1,(float)((t-cycle.UpperHold*.5)/(cycle.UpperHold*.5)));
            return 1f;
        }
    }
}
