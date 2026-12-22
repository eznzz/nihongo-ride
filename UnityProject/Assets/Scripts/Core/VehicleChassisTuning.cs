using System;

namespace NihongoRide.Core
{
    // Provisional SI tuning. Geometry comes from the calibrated rig, not this profile.
    public readonly struct AxleSuspension
    {
        public readonly double MassPerWheel, StaticLoad, SpringRate, DamperRate, EstimatedSag;
        public AxleSuspension(double massPerWheel, double frequencyHz, double dampingRatio)
        {
            MassPerWheel = massPerWheel;
            StaticLoad = massPerWheel * 9.81;
            var omega = 2 * Math.PI * frequencyHz;
            SpringRate = MassPerWheel * omega * omega;
            DamperRate = 2 * dampingRatio * MassPerWheel * omega;
            EstimatedSag = StaticLoad / SpringRate;
        }
    }

    public readonly struct VehicleChassisTuning
    {
        public readonly double MassKg, FrontWeightFraction, CenterOfMassHeight,
            CenterOfMassZ, Travel, SpringTarget;
        public readonly AxleSuspension Front, Rear;

        public VehicleChassisTuning(double massKg, double frontWeightFraction,
            double centerOfMassHeight, double wheelbase, double travel, double springTarget,
            double frontFrequencyHz, double rearFrequencyHz, double dampingRatio)
        {
            if (!Positive(massKg) || !Positive(centerOfMassHeight) || !Positive(wheelbase) ||
                !Positive(travel) || !Positive(frontFrequencyHz) || !Positive(rearFrequencyHz) ||
                !Positive(dampingRatio) || !(frontWeightFraction > 0 && frontWeightFraction < 1) ||
                !(springTarget > 0 && springTarget < 1))
                throw new ArgumentOutOfRangeException(nameof(massKg), "Invalid chassis tuning.");
            MassKg = massKg;
            FrontWeightFraction = frontWeightFraction;
            CenterOfMassHeight = centerOfMassHeight;
            // Relative to the axle midpoint; more front load means +Z CG offset.
            CenterOfMassZ = (frontWeightFraction - 0.5) * wheelbase;
            Travel = travel;
            SpringTarget = springTarget;
            Front = new AxleSuspension(massKg * frontWeightFraction / 2, frontFrequencyHz, dampingRatio);
            Rear = new AxleSuspension(massKg * (1-frontWeightFraction) / 2, rearFrequencyHz, dampingRatio);
            if (Front.EstimatedSag >= travel*(1-springTarget) || Rear.EstimatedSag >= travel*(1-springTarget))
                throw new ArgumentException("Estimated spring sag exceeds available compression travel.");
        }

        public static VehicleChassisTuning AE86(double measuredWheelbase)
            => new VehicleChassisTuning(950, .53, .49, measuredWheelbase,
                .24, .30, 1.70, 1.65, .75);

        private static bool Positive(double x) => x > 0 && !double.IsInfinity(x);
    }
}
