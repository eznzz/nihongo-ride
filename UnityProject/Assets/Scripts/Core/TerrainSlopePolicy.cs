using System;
namespace NihongoRide.Core
{
    // Policy only: callers must establish same-hairpin topology and actual edge gap.
    public static class TerrainSlopePolicy
    {
        public static double LimitDegrees(double outsideShoulder, bool rock=false)
        {
            if (!(outsideShoulder>=0 && outsideShoulder<double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(outsideShoulder));
            if(outsideShoulder<=10) return Blend(12,25,outsideShoulder/10);
            if(outsideShoulder<=40) return Blend(25,35,(outsideShoulder-10)/30);
            return Blend(35,rock?60:45,Math.Min(1,(outsideShoulder-40)/40));
        }
        static double Blend(double a,double b,double t) => a+(b-a)*t*t*t*(10+t*(-15+6*t));
        public static bool AllowsWall(bool sameHairpin,double turnDegrees,double edgeGap,double heightDifference)
        {
            if (!(Math.Abs(turnDegrees)<=180 && edgeGap>0 && edgeGap<double.PositiveInfinity && Math.Abs(heightDifference)<double.PositiveInfinity)) throw new ArgumentOutOfRangeException();
            if(!sameHairpin || Math.Abs(turnDegrees)<150 || edgeGap>15 || Math.Abs(heightDifference)<3) return false;
            // Conservative upper bound on natural slope across the gap.
            return Math.Abs(heightDifference)>edgeGap*Math.Tan(LimitDegrees(edgeGap*.5)*Math.PI/180);
        }
    }
}
