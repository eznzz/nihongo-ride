using System;
namespace NihongoRide.Core
{
    // Constant convex blend of two C2 profiles; no local grade clipping.
    public sealed class ElevationDetailBlend
    {
        readonly Func<double,(double height,double grade,double gradeRate)> baseline,detail;
        readonly double weight;
        public ElevationDetailBlend(Func<double,(double height,double grade,double gradeRate)> baseline,
            Func<double,(double height,double grade,double gradeRate)> detail,double weight)
        {
            this.baseline=baseline??throw new ArgumentNullException(nameof(baseline));
            this.detail=detail??throw new ArgumentNullException(nameof(detail));
            if(!(weight>=0&&weight<=1))throw new ArgumentOutOfRangeException(nameof(weight));
            this.weight=weight;
        }
        public (double height,double grade,double gradeRate) Sample(double station)
        {
            var a=baseline(station);var b=detail(station);
            return(a.height+(b.height-a.height)*weight,a.grade+(b.grade-a.grade)*weight,
                a.gradeRate+(b.gradeRate-a.gradeRate)*weight);
        }
    }
}
