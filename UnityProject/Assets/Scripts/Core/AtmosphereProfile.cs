using System;
namespace NihongoRide.Core
{
    public readonly struct AtmosphereProfile
    {
        public readonly float Fog, Wetness, Sunlight;
        public AtmosphereProfile(float fog, float wetness, float sunlight)
        {
            Fog = Unit(fog); Wetness = Unit(wetness); Sunlight = Unit(sunlight);
        }
        private static float Unit(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentOutOfRangeException(nameof(v));
            return Math.Max(0f, Math.Min(1f, v));
        }
        public float FogDensity => 0.006f + 0.014f * Fog;
        public float AsphaltSmoothness => 0.18f + 0.60f * Wetness;
        public float AsphaltAlbedoMultiplier => 1f - 0.28f * Wetness;
        public double Transmittance(double metres) => Math.Exp(-FogDensity * Math.Max(0, metres));
        public double DistanceAtOnePercent => Math.Log(100) / FogDensity;
        public static AtmosphereProfile FromSeed(int seed)
        {
            var random = new Random(seed);
            return new AtmosphereProfile((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
        }
    }
}
