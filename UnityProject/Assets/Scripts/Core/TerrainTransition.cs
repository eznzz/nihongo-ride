using System;
namespace NihongoRide.Core
{
    public static class TerrainTransition
    {
        public const double MaxWidth=40;
        public static double Width(double heightDifference)
        {
            if (!(Math.Abs(heightDifference)<double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(heightDifference));
            // Quintic blend maximum derivative is 1.875. This budgets
            // the blend contribution only, not the full terrain gradient.
            return Math.Min(MaxWidth,Math.Sqrt(9+Math.Pow(1.875*heightDifference/Math.Tan(25*Math.PI/180),2)));
        }
        public static double Coverage(double outside,double apron,double width)
        {
            if (!(outside>=0 && outside<double.PositiveInfinity && apron>=0 && apron<double.PositiveInfinity && width>0 && width<=MaxWidth)) throw new ArgumentOutOfRangeException(nameof(width), $"Invalid transition: outside={outside:R}, apron={apron:R}, width={width:R}");
            double t=Math.Max(0,Math.Min(1,(outside-apron)/width));
            return 1-t*t*t*(10+t*(-15+6*t));
        }
    }
}
