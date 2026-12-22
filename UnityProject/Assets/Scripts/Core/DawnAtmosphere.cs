using System;
namespace NihongoRide.Core
{
    public static class DawnAtmosphere
    {
        public const float StartHour = 5.75f;
        public const float FogDensity = 0.012f;
        public static double Transmittance(double distanceMetres)
        {
            if (double.IsNaN(distanceMetres)) throw new ArgumentOutOfRangeException(nameof(distanceMetres));
            return Math.Exp(-FogDensity * Math.Max(0, distanceMetres));
        }
    }
}
