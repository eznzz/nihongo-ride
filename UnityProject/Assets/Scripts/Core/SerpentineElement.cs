using System;
namespace NihongoRide.Core
{
    // Analytic curvature integral: smoothstep transitions and constant-radius arc.
    public readonly struct SerpentineElement
    {
        public readonly double Length, Transition, PeakCurvature;
        public SerpentineElement(double length,double transition,double curvature)
        {
            if (!(length>0) || double.IsInfinity(length) || !(transition>=0) ||
                transition>length/2 || !(Math.Abs(curvature)<=1.0/15) ||
                (curvature!=0 && transition<=0))
                throw new ArgumentOutOfRangeException();
            Length=length; Transition=transition; PeakCurvature=curvature;
        }
        public double TurnAngle => PeakCurvature*(Length-Transition);
        public static SerpentineElement Straight(double length) => new SerpentineElement(length,0,0);
        public static SerpentineElement Turn(double radius,double angle,double transition)
        {
            if (!(radius>=15) || double.IsInfinity(radius) || !(Math.Abs(angle)>0) ||
                Math.Abs(angle)>Math.PI || !(transition>0) || transition>radius*Math.Abs(angle))
                throw new ArgumentOutOfRangeException();
            return new SerpentineElement(radius*Math.Abs(angle)+transition,transition,Math.Sign(angle)/radius);
        }
        public (double heading,double curvature) Sample(double distance)
        {
            if (!(distance>=0 && distance<=Length)) throw new ArgumentOutOfRangeException(nameof(distance));
            if(PeakCurvature==0) return (0,0);
            if(distance<Transition)
            {
                double t=distance/Transition;
                return (PeakCurvature*Transition*(t*t*t-.5*t*t*t*t),PeakCurvature*t*t*(3-2*t));
            }
            if(distance<=Length-Transition)
                return (PeakCurvature*(distance-Transition/2),PeakCurvature);
            double u=(Length-distance)/Transition;
            return (TurnAngle-PeakCurvature*Transition*(u*u*u-.5*u*u*u*u),PeakCurvature*u*u*(3-2*u));
        }
    }
}
