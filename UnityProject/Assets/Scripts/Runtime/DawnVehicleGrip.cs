using UnityEngine;
namespace NihongoRide.Runtime
{
    // Explicit opt-in; sample the same weather as the asphalt renderer.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class DawnVehicleGrip : MonoBehaviour
    {
        [SerializeField] DawnEnvironment environment;
        [SerializeField] VehicleAsphaltGrip grip;
        public bool Synchronized { get; private set; }
        public float Wetness => grip != null ? grip.Wetness : 0;
        public void Bind(DawnEnvironment source, VehicleAsphaltGrip target)
        {
            environment=source; grip=target; Synchronized=false;
        }
        void FixedUpdate()
        {
            Synchronized=false;
            if(environment==null || !environment.isActiveAndEnabled || !environment.WeatherReady ||
                grip==null || !grip.isActiveAndEnabled || !grip.Ready) return;
            float wet=environment.CurrentWeather.Wetness;
            grip.SetWetness(wet);
            Synchronized=Mathf.Abs(grip.Wetness-wet)<.0001f && grip.MatchesAppliedCurves();
        }
        void OnDisable() { Synchronized=false; }
    }
}
