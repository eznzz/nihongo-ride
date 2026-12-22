using System;
namespace NihongoRide.Core
{
    // Experimental multi-scale profile. Convex mixing preserves C2 joins.
    // The blend is global, not adjusted per sample or region.
    public sealed class BalancedRouteElevation
    {
        public const double DetailWeight=.45, DetailRadius=2048, BroadRadius=4096;
        readonly SmoothedRouteElevation detail,broad;
        public BalancedRouteElevation(Func<double,double> target)
        {
            detail=new SmoothedRouteElevation(target,DetailRadius,4096);
            broad=new SmoothedRouteElevation(target,BroadRadius,4096);
        }
        public (double height,double grade,double gradeRate) Sample(double station)
        {
            var a=detail.Sample(station);var b=broad.Sample(station);
            return (b.height+(a.height-b.height)*DetailWeight,
                b.grade+(a.grade-b.grade)*DetailWeight,
                b.gradeRate+(a.gradeRate-b.gradeRate)*DetailWeight);
        }
    }
}
