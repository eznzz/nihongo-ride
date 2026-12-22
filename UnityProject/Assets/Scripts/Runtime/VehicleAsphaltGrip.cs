using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Opt-in bridge: keep the original dry wheel curves; do not compound stiffness.
    // No weather component is bound until traction calibration is accepted.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(VehicleChassis))]
    public sealed class VehicleAsphaltGrip : MonoBehaviour
    {
        private VehicleChassis chassis;
        private readonly WheelFrictionCurve[] dryForward = new WheelFrictionCurve[4];
        private readonly WheelFrictionCurve[] drySideways = new WheelFrictionCurve[4];
        public bool Ready { get; private set; }
        public float Wetness { get; private set; }

        private void Awake()
        {
            chassis = GetComponent<VehicleChassis>();
            if (!chassis.isActiveAndEnabled || chassis.WheelCount != 4) return;
            for (int i = 0; i < 4; i++)
            {
                var wheel = chassis.GetWheelCollider(i);
                if (wheel == null) return;
                dryForward[i] = wheel.forwardFriction;
                drySideways[i] = wheel.sidewaysFriction;
                if (!(dryForward[i].stiffness > 0) || !(drySideways[i].stiffness > 0) ||
                    float.IsInfinity(dryForward[i].stiffness) || float.IsInfinity(drySideways[i].stiffness)) return;
            }
            Ready = true;
        }

        public void SetWetness(float wetness)
        {
            if (!Ready || !isActiveAndEnabled) return;
            var factors = AsphaltGrip.Factors(wetness);
            Wetness = Mathf.Clamp01(wetness);
            for (int i = 0; i < 4; i++)
            {
                var wheel = chassis.GetWheelCollider(i);
                var longitudinal = dryForward[i];
                var lateral = drySideways[i];
                longitudinal.stiffness *= (float)factors.longitudinal;
                lateral.stiffness *= (float)factors.lateral;
                wheel.forwardFriction = longitudinal;
                wheel.sidewaysFriction = lateral;
            }
        }

        public bool MatchesAppliedCurves()
        {
            if (!Ready) return false;
            var factors = AsphaltGrip.Factors(Wetness);
            for (int i = 0; i < 4; i++)
            {
                var wheel = chassis.GetWheelCollider(i);
                var forward = dryForward[i];
                var side = drySideways[i];
                forward.stiffness *= (float)factors.longitudinal;
                side.stiffness *= (float)factors.lateral;
                if (!SameCurve(wheel.forwardFriction, forward) || !SameCurve(wheel.sidewaysFriction, side))
                    return false;
            }
            return true;
        }

        private static bool SameCurve(WheelFrictionCurve a, WheelFrictionCurve b)
        {
            return Mathf.Abs(a.stiffness-b.stiffness) < .0001f &&
                Mathf.Abs(a.extremumSlip-b.extremumSlip) < .0001f &&
                Mathf.Abs(a.extremumValue-b.extremumValue) < .0001f &&
                Mathf.Abs(a.asymptoteSlip-b.asymptoteSlip) < .0001f &&
                Mathf.Abs(a.asymptoteValue-b.asymptoteValue) < .0001f;
        }

        private void OnDisable()
        {
            if (!Ready || chassis == null) return;
            for (int i = 0; i < 4; i++)
            {
                var wheel = chassis.GetWheelCollider(i);
                if (wheel == null) continue;
                wheel.forwardFriction = dryForward[i];
                wheel.sidewaysFriction = drySideways[i];
            }
            Wetness = 0;
        }
    }
}
