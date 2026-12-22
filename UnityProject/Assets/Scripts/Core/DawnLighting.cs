using System;
namespace NihongoRide.Core
{
    public readonly struct DawnLighting
    {
        public readonly float Progress;
        public DawnLighting(float progress)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress))
                throw new ArgumentOutOfRangeException(nameof(progress));
            Progress = Math.Max(0f, Math.Min(1f, progress));
        }
        public float SolarElevationDegrees => -8f + 13f * Progress;
        public float AmbientFactor => 0.18f + 0.82f * Smooth(Progress);
        public float DirectSunFactor(float sunlight)
        {
            if (float.IsNaN(sunlight) || float.IsInfinity(sunlight))
                throw new ArgumentOutOfRangeException(nameof(sunlight));
            return Smooth(SolarElevationDegrees / 5f) * Math.Max(0f, Math.Min(1f, sunlight));
        }
        public static DawnLighting FromSeed(int seed) =>
            new DawnLighting((float)new Random(unchecked(seed ^ 0x5A17C3D9)).NextDouble());
        private static float Smooth(float v)
        {
            v = Math.Max(0f, Math.Min(1f, v));
            return v * v * (3f - 2f * v);
        }
    }
}
