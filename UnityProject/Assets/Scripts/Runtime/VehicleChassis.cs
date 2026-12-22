using UnityEngine;

namespace NihongoRide.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(CalibratedVehicle))]
    public sealed class VehicleChassis : MonoBehaviour
    {
        [SerializeField] private WheelCollider[] colliders;
        [SerializeField] private float parkingBrakeTorque = 1500f;
        [SerializeField] private float frontWeightFraction = .53f;
        private CalibratedVehicle visual;
        private bool parked = true;

        public Rigidbody Body { get; private set; }
        public bool Parked => parked;
        public int WheelCount => colliders == null ? 0 : colliders.Length;
        public WheelCollider GetWheelCollider(int index) => colliders[index];

#if UNITY_EDITOR
        public void SetBindings(WheelCollider[] wheels, float fraction)
        {
            colliders = wheels;
            frontWeightFraction = fraction;
        }
#endif

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            visual = GetComponent<CalibratedVehicle>();
            if (WheelCount != 4 || visual.WheelCount != 4)
            {
                Debug.LogError("Vehicle chassis: missing four wheel bindings.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < WheelCount; i++)
                if (colliders[i] == null || visual.GetWheel(i)?.SteeringPivot == null ||
                    visual.GetWheel(i)?.SpinPivot == null)
                {
                    Debug.LogError("Vehicle chassis: invalid wheel binding " + i, this);
                    enabled = false;
                    return;
                }
            // Set all four explicit sprung masses at runtime; their sum equals Rigidbody.mass.
            for (int i = 0; i < WheelCount; i++)
            {
                bool front = visual.GetWheel(i).Role == CalibratedVehicle.WheelRole.FrontLeft ||
                             visual.GetWheel(i).Role == CalibratedVehicle.WheelRole.FrontRight;
                colliders[i].sprungMass = Body.mass * (front ? frontWeightFraction : 1-frontWeightFraction) / 2f;
            }
            // Native suspension/tire substeps; a single call configures the whole vehicle.
            ConfigureSubsteps();
            Park();
        }

        // The isolated diagnostic temporarily uses one substep; normal settings are restored.
        internal void ConfigureSubsteps(bool diagnosticSingleStep = false)
        {
            colliders[0].ConfigureVehicleSubsteps(5f, diagnosticSingleStep ? 1 : 5,
                diagnosticSingleStep ? 1 : 2);
        }

        public void Park()
        {
            parked = true;
            if (colliders == null) return;
            foreach (var wheel in colliders)
            {
                if (wheel == null) continue;
                wheel.motorTorque = 0f;
                wheel.steerAngle = 0f;
                wheel.brakeTorque = parkingBrakeTorque;
            }
        }

        // A later drive controller is responsible for input and moving brake/drive torques.
        // No release or throttle is triggered automatically in this stage.
        public void ReleaseParkingBrake()
        {
            if (!isActiveAndEnabled || WheelCount != 4) return;
            parked = false;
            foreach (var wheel in colliders) wheel.brakeTorque = 0f;
        }

        private void OnDisable() => Park();

        private void LateUpdate()
        {
            if (visual == null || WheelCount != 4) return;
            for (int i = 0; i < WheelCount; i++)
            {
                var wheel = visual.GetWheel(i);
                var collider = colliders[i];
                collider.GetWorldPose(out var position, out var rotation);
                // Keep calipers on the steering pivot; only the tyre/hub/disc spin.
                var steerRotation = transform.rotation * Quaternion.Euler(0, collider.steerAngle, 0);
                wheel.SteeringPivot.SetPositionAndRotation(position, steerRotation);
                wheel.SpinPivot.localRotation = Quaternion.Inverse(steerRotation) * rotation;
            }
        }
    }
}
