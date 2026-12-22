using System;

namespace NihongoRide.Core
{
    // One turnout on the left of the level initial approach. The travel lane stays
    // fixed; only the outer asphalt and shoulder edges move.
    public static class MountainTurnout
    {
        public const double Start = 8, FullStart = 24, FullEnd = 56, End = 72;
        public const double ExtraPavedWidth = 3.2;
        public const double ParkDistance = 40;
        public const double ParkOffset = -(MountainRoad.LaneWidth + ExtraPavedWidth / 2);
        // Existing measured visual rig; not catalogue dimensions.
        public const double AE86Length = 4.2276, AE86Width = 1.83;
        static double Smooth(double t) => t*t*(3-2*t);
        public static double ExtraWidth(double s)
        {
            if(double.IsNaN(s)||double.IsInfinity(s)) throw new ArgumentOutOfRangeException(nameof(s));
            if(s<=Start||s>=End) return 0;
            if(s<FullStart) return ExtraPavedWidth*Smooth((s-Start)/(FullStart-Start));
            if(s>FullEnd) return ExtraPavedWidth*Smooth((End-s)/(End-FullEnd));
            return ExtraPavedWidth;
        }
        public static double PavedEdge(double s) => MountainRoad.LaneWidth+ExtraWidth(s);
        public static double ShoulderEdge(double s) => PavedEdge(s)+MountainRoad.ShoulderWidth;
        public static double LeftClearance(double vehicleWidth) => (ExtraPavedWidth-vehicleWidth)/2;
    }
}
