using System;
namespace NihongoRide.Core
{
    // Analytic curvature integral: smoothstep transitions and constant-radius arc.
    public readonly struct SerpentineElement
    {
        public readonly double Length, Transition, PeakCurvature;
        public readonly double ExitTransition, EntryCurvature;
        public double CoreLength => Length-Transition-ExitTransition;
        public SerpentineElement(double length,double transition,double curvature)
        {
            if (!(length>0) || double.IsInfinity(length) || !(transition>=0) ||
                transition>length/2 || !(Math.Abs(curvature)<=1.0/15) ||
                (curvature!=0 && transition<=0))
                throw new ArgumentOutOfRangeException();
            Length=length; Transition=transition; ExitTransition=transition; PeakCurvature=curvature; EntryCurvature=curvature;
        }
        public double TurnAngle => .5*(EntryCurvature*Transition+(EntryCurvature+PeakCurvature)*CoreLength+PeakCurvature*ExitTransition);
        // Entry and exit curvature can differ; the middle smoothly interpolates.
        SerpentineElement(double entry,double core,double exit,double k0,double k1)
        {
            Transition=entry; ExitTransition=exit; Length=entry+core+exit;
            EntryCurvature=k0; PeakCurvature=k1;
        }
        public static SerpentineElement VariableTurn(double radiusIn,double radiusOut,double angle,double entry,double exit)
        {
            if (!(radiusIn>=15 && radiusIn<=250 && radiusOut>=15 && radiusOut<=250) ||
                !(Math.Abs(angle)>0 && Math.Abs(angle)<=Math.PI) ||
                !(entry>0 && entry<=40 && exit>0 && exit<=40))
                throw new ArgumentOutOfRangeException();
            double a=1/radiusIn,b=1/radiusOut;
            double core=(Math.Abs(angle)-.5*(a*entry+b*exit))/(.5*(a+b));
            if(!(core>1e-6)) throw new ArgumentOutOfRangeException(nameof(angle));
            return new SerpentineElement(entry,core,exit,Math.Sign(angle)*a,Math.Sign(angle)*b);
        }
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
            if(PeakCurvature==0 && EntryCurvature==0) return (0,0);
            if(distance<Transition)
            {
                double t=distance/Transition;
                return (EntryCurvature*Transition*(t*t*t-.5*t*t*t*t),EntryCurvature*t*t*(3-2*t));
            }
            if(distance<=Length-ExitTransition && CoreLength>0)
            {
                double d=distance-Transition,t=d/CoreLength;
                return (.5*EntryCurvature*Transition+EntryCurvature*d+
                    (PeakCurvature-EntryCurvature)*CoreLength*(t*t*t-.5*t*t*t*t),
                    EntryCurvature+(PeakCurvature-EntryCurvature)*t*t*(3-2*t));
            }
            double u=(Length-distance)/ExitTransition;
            return (TurnAngle-PeakCurvature*ExitTransition*(u*u*u-.5*u*u*u*u),PeakCurvature*u*u*(3-2*u));
        }
    }
}
