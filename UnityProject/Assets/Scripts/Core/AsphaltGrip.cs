using System;

namespace NihongoRide.Core
{
    // Provisional relative curve stiffness, not measured tyre-road coefficients.
    // 0 is the calibrated dry surface, 1 the wet end of Dynamic Dawn.
    public static class AsphaltGrip
    {
        public static (double longitudinal, double lateral) Factors(double wetness)
        {
            if (double.IsNaN(wetness) || double.IsInfinity(wetness))
                throw new ArgumentOutOfRangeException(nameof(wetness));
            double w = Math.Max(0, Math.Min(1, wetness));
            return (1 - .35 * w, 1 - .30 * w);
        }
    }
}
