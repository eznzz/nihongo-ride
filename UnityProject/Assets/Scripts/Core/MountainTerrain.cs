using System;

namespace NihongoRide.Core
{
    // Bounded near-road strip. The wide landscape must use a separate heightfield:
    // extending road normals beyond their curvature radius would fold the mesh.
    public static class MountainTerrain
    {
        public const double Edge = MountainRoad.LaneWidth + MountainRoad.ShoulderWidth;
        public const double OuterOffset = 24;
        public const int Columns = 9;
        public static double Setback(int column)
        {
            switch(column)
            {
                case 0: return 0; case 1: return .75; case 2: return 1.5;
                case 3: return 2.5; case 4: return 4; case 5: return 6;
                case 6: return 9; case 7: return 13; case 8: return OuterOffset - Edge;
                default: throw new ArgumentOutOfRangeException(nameof(column));
            }
        }
        // Columns always run from world-left to world-right, on both strips.
        public static double Offset(int side, int column)
        {
            Validate(side, 0);
            return side * (Edge + Setback(side == -1 ? Columns - 1 - column : column));
        }

        static void Validate(int side, double setback)
        {
            if (side != -1 && side != 1) throw new ArgumentOutOfRangeException(nameof(side));
            if (double.IsNaN(setback) || setback < 0 || setback > OuterOffset - Edge)
                throw new ArgumentOutOfRangeException(nameof(setback));
        }
        static double Slope(double distance, int side, int seed)
        {
            double phase = (unchecked((uint)seed) % 997u) / 997.0 * 2 * Math.PI;
            return side == 1
                ? .55 + .25 * Math.Sin(distance / 90 + phase) + .10 * Math.Sin(distance / 26 - phase)
                : .34 + .12 * Math.Sin(distance / 115 - phase) + .08 * Math.Sin(distance / 39 + phase);
        }
        // Keep the outside boundary at 24 m. Compress only the left strip
        // locally when the turnout moves its inner edge outward.
        static double InnerEdge(MountainRoadStation station,int side,bool turnout)
            => turnout && side==-1 ? MountainTurnout.ShoulderEdge(station.Distance) : Edge;
        static double ActualSetback(MountainRoadStation station,int side,double setback,bool turnout)
        {
            double edge=InnerEdge(station,side,turnout);
            return edge==Edge ? setback : setback*(OuterOffset-edge)/(OuterOffset-Edge);
        }
        public static double SurfaceOffset(MountainRoadStation station,int side,double setback,bool turnout=false)
        {
            Validate(side,setback);
            return side*(InnerEdge(station,side,turnout)+ActualSetback(station,side,setback,turnout));
        }

        // d^2/(d+4) has zero height and zero derivative at the shoulder.
        public static (double x, double y, double z) Point(MountainRoadStation station, int side, double setback, int seed, bool turnout=false)
        {
            Validate(side, setback);
            var p = station.Point(SurfaceOffset(station,side,setback,turnout));
            setback=ActualSetback(station,side,setback,turnout);
            double rise = side * Slope(station.Distance, side, seed) * setback * setback / (setback + 4);
            return (p.x, p.y + rise, p.z);
        }

        // Derivative of height with respect to signed offset, for continuous normals.
        public static double CrossSlope(MountainRoadStation station, int side, double setback, int seed, bool turnout=false)
        {
            Validate(side, setback);
            setback=ActualSetback(station,side,setback,turnout);
            return station.Crossfall + Slope(station.Distance, side, seed)
                * setback * (setback + 8) / ((setback + 4) * (setback + 4));
        }
    }
}
