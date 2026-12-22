using UnityEngine;
using NihongoRide.Core;
namespace NihongoRide.Runtime
{
    public sealed class DawnEnvironment : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Material asphalt;
        [SerializeField] int seed = 42;
        [SerializeField] bool cyclic = true;
        [SerializeField] float riseSeconds = 1200, upperHoldSeconds = 600, returnSeconds = 1200, lowerHoldSeconds = 600;
        [SerializeField] float weatherSeconds = 180;
        DawnCycle cycle;
        double elapsed;
        Color dryColor;
        float drySmoothness;
        public AtmosphereProfile CurrentWeather { get; private set; }
        public bool WeatherReady { get; private set; }
        void Awake()
        {
            cycle = new DawnCycle(riseSeconds, upperHoldSeconds, returnSeconds, lowerHoldSeconds, cyclic);
            if (asphalt != null && asphalt.HasProperty("_BaseColor")) dryColor = asphalt.GetColor("_BaseColor");
            if (asphalt != null && asphalt.HasProperty("_Smoothness")) drySmoothness = asphalt.GetFloat("_Smoothness");
            CurrentWeather = AtmosphereProfile.FromSeed(seed);
            WeatherReady = true;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
        }
        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            double interval = System.Math.Max(1, weatherSeconds);
            int segment = (int)(elapsed / interval);
            var weather = DynamicDawn.Interpolate(AtmosphereProfile.FromSeed(unchecked(seed+segment)), AtmosphereProfile.FromSeed(unchecked(seed+segment+1)), (float)(elapsed % interval / interval));
            CurrentWeather = weather;
            var dawn = cycle.Sample(elapsed);
            float mask = DawnCloudMask.Sample(cycle, elapsed);
            float direct = dawn.DirectSunFactor(weather.Sunlight * (1-mask));
            Color sky = Color.Lerp(new Color(.22f,.29f,.38f),new Color(.65f,.67f,.66f),dawn.Progress);
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = weather.FogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = sky * dawn.AmbientFactor;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(dawn.SolarElevationDegrees, 110, 0);
                sun.intensity = direct;
                sun.color = Color.Lerp(new Color(1,.65f,.4f),new Color(1,.85f,.7f),dawn.Progress);
                sun.shadowStrength = direct;
            }
            if (asphalt != null)
            {
                if (asphalt.HasProperty("_Smoothness")) asphalt.SetFloat("_Smoothness",weather.AsphaltSmoothness);
                if (asphalt.HasProperty("_BaseColor")) asphalt.SetColor("_BaseColor",new Color(dryColor.r * weather.AsphaltAlbedoMultiplier, dryColor.g * weather.AsphaltAlbedoMultiplier, dryColor.b * weather.AsphaltAlbedoMultiplier, dryColor.a));
            }
        }
        void OnDestroy()
        {
            WeatherReady = false;
            if (asphalt != null && asphalt.HasProperty("_Smoothness")) asphalt.SetFloat("_Smoothness",drySmoothness);
            if (asphalt != null && asphalt.HasProperty("_BaseColor")) asphalt.SetColor("_BaseColor",dryColor);
        }
    }
}
