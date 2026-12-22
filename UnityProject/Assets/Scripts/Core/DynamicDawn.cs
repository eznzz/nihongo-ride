using System;
namespace NihongoRide.Core
{
    public static class DynamicDawn
    {
        public static float Blend(float from, float to, float progress)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress))
                throw new ArgumentOutOfRangeException(nameof(progress));
            float t = Math.Max(0f, Math.Min(1f, progress));
            t = t * t * (3f - 2f * t);
            return from + (to - from) * t;
        }
        public static AtmosphereProfile Interpolate(AtmosphereProfile a, AtmosphereProfile b, float progress) =>
            new AtmosphereProfile(Blend(a.Fog,b.Fog,progress), Blend(a.Wetness,b.Wetness,progress), Blend(a.Sunlight,b.Sunlight,progress));
        public static DawnLighting Advance(DawnLighting current, float deltaProgress)
        {
            if (float.IsNaN(deltaProgress) || float.IsInfinity(deltaProgress) || deltaProgress < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaProgress));
            return new DawnLighting(current.Progress + Math.Min(1f, deltaProgress));
        }
    }
}
