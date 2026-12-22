using System;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Visual geometry only. Physics and mass properties are calibrated separately.
    [DisallowMultipleComponent]
    public sealed class CalibratedVehicle : MonoBehaviour
    {
        public enum WheelRole { FrontLeft, FrontRight, RearLeft, RearRight }

        [Serializable]
        public sealed class Wheel
        {
            [SerializeField] private WheelRole role;
            [SerializeField] private Transform steeringPivot;
            [SerializeField] private Transform spinPivot;
            [SerializeField] private float radiusMetres;
            [SerializeField] private float widthMetres;

            public WheelRole Role => role;
            public Transform SteeringPivot => steeringPivot;
            public Transform SpinPivot => spinPivot;
            public float RadiusMetres => radiusMetres;
            public float WidthMetres => widthMetres;

            public Wheel(WheelRole role, Transform steeringPivot, Transform spinPivot,
                float radiusMetres, float widthMetres)
            {
                this.role = role;
                this.steeringPivot = steeringPivot;
                this.spinPivot = spinPivot;
                this.radiusMetres = radiusMetres;
                this.widthMetres = widthMetres;
            }
        }

        [SerializeField] private Transform body;
        [SerializeField] private Wheel[] wheels;
        [SerializeField] private float wheelbaseMetres;
        [SerializeField] private float frontTrackMetres;
        [SerializeField] private float rearTrackMetres;

        public Transform Body => body;
        public int WheelCount => wheels == null ? 0 : wheels.Length;
        public Wheel GetWheel(int index) => wheels[index];
        public float WheelbaseMetres => wheelbaseMetres;
        public float FrontTrackMetres => frontTrackMetres;
        public float RearTrackMetres => rearTrackMetres;

#if UNITY_EDITOR
        public void SetCalibration(Transform bodyRoot, Wheel[] wheelBindings,
            float wheelbase, float frontTrack, float rearTrack)
        {
            body = bodyRoot;
            wheels = wheelBindings;
            wheelbaseMetres = wheelbase;
            frontTrackMetres = frontTrack;
            rearTrackMetres = rearTrack;
        }
#endif
    }
}
