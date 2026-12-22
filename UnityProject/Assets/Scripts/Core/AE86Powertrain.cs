using System;

namespace NihongoRide.Core
{
    // Port of archived Drivetrain.ts and PowertrainCatalog.ts, AE86 preset.
    // Forward-only automatic clutch and gearbox; wheel angular speeds in rad/s.
    public sealed class AE86Powertrain
    {
        public const double Redline = 7700, FinalDrive = 4.30, Inertia = .18;
        public double Rpm { get; private set; } = 900;
        public int Gear { get; private set; } = 1;
        public double Clutch { get; private set; }
        private double shiftTime, cooldown;
        private static double Clamp(double x, double a, double b) => Math.Max(a, Math.Min(b,x));
        public static double Ratio(int gear) => gear switch {
            1 => 3.59, 2 => 2.02, 3 => 1.38, 4 => 1, 5 => .86,
            _ => throw new ArgumentOutOfRangeException(nameof(gear))
        };
        private static double Lerp(double x,double a,double b,double y,double z) =>
            y+(z-y)*Clamp((x-a)/(b-a),0,1);
        public static double EngineTorque(double rpm)
        {
            if (rpm <= 1800) return Lerp(rpm,900,1800,149*.35,149*.62);
            if (rpm <= 5200) return Lerp(rpm,1800,5200,149*.62,149);
            if (rpm <= 7200) return Lerp(rpm,5200,7200,149,149*.78);
            return Lerp(rpm,7200,7700,149*.78,0);
        }
        public void Reset() { Rpm=900; Gear=1; Clutch=shiftTime=cooldown=0; }
        public (double left,double right) Step(double dt,double throttle,double leftOmega,double rightOmega,bool disengage=false)
        {
            if (!(dt>0 && dt<=.02) || !Finite(throttle) || !Finite(leftOmega) || !Finite(rightOmega))
                throw new ArgumentOutOfRangeException(nameof(dt));
            throttle=Clamp(throttle,0,1);
            double shaft=Math.Max(0,(leftOmega+rightOmega)/2);
            double ratio=Ratio(Gear)*FinalDrive;
            double shaftRpm=shaft*ratio*60/(2*Math.PI);
            cooldown=Math.Max(0,cooldown-dt);
            // Cruise-oriented shift thresholds, provisional.
            const double up=3500, down=1400;
            if (shiftTime<=0 && cooldown<=0 && !disengage)
            {
                if (Gear<5 && shaftRpm>=up && Rpm>=up-450)
                { Gear++; shiftTime=.22; cooldown=.65; }
                else if (Gear>1 && shaftRpm<down && shaftRpm*Ratio(Gear-1)/Ratio(Gear)<up-350)
                { Gear--; shiftTime=.22; cooldown=.65; }
            }
            shiftTime=Math.Max(0,shiftTime-dt);
            ratio=Ratio(Gear)*FinalDrive;
            double target=shiftTime>0 || disengage ? 0 : Clamp((Rpm-950)/1200,0,1);
            Clutch+=(target-Clutch)*(1-Math.Exp(-12*dt));
            double omega=Rpm*2*Math.PI/60;
            double combustion=throttle*EngineTorque(Rpm)*Clamp((Redline-Rpm)/180,0,1)*(shiftTime>0?.12:1);
            double idle=Clamp((900-Rpm)*.4,0,90), drag=12+.018*omega;
            if (shiftTime>0) omega+=(Clamp(shaft*ratio,900*2*Math.PI/60,(Redline-200)*2*Math.PI/60)-omega)*(1-Math.Exp(-18*dt));
            // Bounded quasi-implicit clutch coupling for externally integrated wheels.
            double gain=2.5*Clutch;
            double freeOmega=omega+(combustion+idle-drag)*dt/Inertia;
            double coupled=gain*(freeOmega-shaft*ratio)/(1+gain*dt/Inertia);
            double clutchTorque=shiftTime>0 || disengage ? 0 : Clamp(coupled,-(12+.018*omega),EngineTorque(Rpm))*Clutch;
            Rpm=Clamp((omega+(combustion+idle-drag-clutchTorque)*dt/Inertia)*60/(2*Math.PI),850,Redline);
            double total=clutchTorque*ratio*.9;
            // Open differential baseline: no artificial cross-axle torque at zero drive.
            return (total/2,total/2);
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
    }
}
