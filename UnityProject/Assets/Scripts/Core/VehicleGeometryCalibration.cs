using System;

namespace NihongoRide.Core
{
    // All values are in metres, with +Z forward, +X right and +Y up.
    public readonly struct WheelGeometrySample
    {
        public readonly double X, Y, Z, Radius, Width;
        public WheelGeometrySample(double x, double y, double z, double radius, double width)
        {
            X = x; Y = y; Z = z; Radius = radius; Width = width;
        }
    }

    public readonly struct VehicleGeometryCalibration
    {
        public readonly double OriginX, OriginY, OriginZ, Wheelbase, FrontTrack, RearTrack;
        private VehicleGeometryCalibration(double x, double y, double z,
            double wheelbase, double frontTrack, double rearTrack)
        {
            OriginX = x; OriginY = y; OriginZ = z;
            Wheelbase = wheelbase; FrontTrack = frontTrack; RearTrack = rearTrack;
        }

        // FL, FR, RL, RR; the physical reference is the axle midpoint on the
        // contact plane, not the centre of mass or the body bounds centre.
        public static VehicleGeometryCalibration Measure(WheelGeometrySample fl,
            WheelGeometrySample fr, WheelGeometrySample rl, WheelGeometrySample rr,
            double tolerance = 0.015)
        {
            if (!Finite(tolerance) || tolerance <= 0)
                throw new ArgumentOutOfRangeException(nameof(tolerance));
            var samples = new[] { fl, fr, rl, rr };
            double ground = 0;
            foreach (var w in samples)
            {
                if (!Finite(w.X) || !Finite(w.Y) || !Finite(w.Z) ||
                    !Finite(w.Radius) || !Finite(w.Width) || w.Radius <= 0 || w.Width <= 0)
                    throw new ArgumentException("Invalid wheel geometry.");
                ground += (w.Y - w.Radius) / 4;
            }

            var frontTrack = fr.X - fl.X;
            var rearTrack = rr.X - rl.X;
            var frontZ = (fl.Z + fr.Z) / 2;
            var rearZ = (rl.Z + rr.Z) / 2;
            var wheelbase = frontZ - rearZ;
            var frontX = (fl.X + fr.X) / 2;
            var rearX = (rl.X + rr.X) / 2;
            if (frontTrack <= tolerance || rearTrack <= tolerance || wheelbase <= tolerance ||
                Math.Abs(fl.Z - fr.Z) > tolerance || Math.Abs(rl.Z - rr.Z) > tolerance ||
                Math.Abs(frontX - rearX) > tolerance)
                throw new ArgumentException("Wheel roles or axle alignment are invalid.");
            foreach (var w in samples)
                if (Math.Abs(w.Y - w.Radius - ground) > tolerance)
                    throw new ArgumentException("Wheel contact heights do not share a plane.");
            return new VehicleGeometryCalibration((frontX + rearX) / 2, ground,
                (frontZ + rearZ) / 2, wheelbase, frontTrack, rearTrack);
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
