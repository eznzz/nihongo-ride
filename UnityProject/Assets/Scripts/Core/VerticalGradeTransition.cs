using System;
namespace NihongoRide.Core
{
    // Quintic grade transition, integrated analytically to obtain elevation.
    // Standalone primitive; does not change the active route generator.
    public readonly struct VerticalGradeTransition
    {
        public const double MaxGrade=.08;
        public readonly double Length, StartHeight, StartGrade, EndGrade;
        public VerticalGradeTransition(double length,double startHeight,double startGrade,double endGrade)
        {
            if(!(length>0&&length<double.PositiveInfinity&&Math.Abs(startHeight)<double.PositiveInfinity&&
                Math.Abs(startGrade)<=MaxGrade&&Math.Abs(endGrade)<=MaxGrade))
                throw new ArgumentOutOfRangeException();
            Length=length;StartHeight=startHeight;StartGrade=startGrade;EndGrade=endGrade;
        }
        public double EndHeight=>StartHeight+Length*(StartGrade+EndGrade)*.5;
        public double PeakGradeRate=>1.875*Math.Abs(EndGrade-StartGrade)/Length;
        public (double height,double grade,double gradeRate) Sample(double distance)
        {
            if(!(distance>=0&&distance<=Length))throw new ArgumentOutOfRangeException(nameof(distance));
            if(distance==0)return(StartHeight,StartGrade,0);
            if(distance==Length)return(EndHeight,EndGrade,0);
            double t=distance/Length,d=EndGrade-StartGrade;
            double t2=t*t,t3=t2*t,t4=t3*t;
            double blend=t3*(10+t*(-15+6*t));
            double integral=t4*(2.5+t*(-3+t));
            return(StartHeight+Length*(StartGrade*t+d*integral),
                StartGrade+d*blend,d*30*t2*(1-t)*(1-t)/Length);
        }
    }
}
