using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class AE86PowertrainTests
    {
        [Test] public void CurvePeakAndLimiter()
        { Assert.That(AE86Powertrain.EngineTorque(5200),Is.EqualTo(149)); Assert.That(AE86Powertrain.EngineTorque(7700),Is.Zero); }
        [Test] public void RatiosDecrease()
        { for(int i=1;i<5;i++) Assert.That(AE86Powertrain.Ratio(i),Is.GreaterThan(AE86Powertrain.Ratio(i+1))); }
        [Test] public void LaunchProducesSymmetricTorque()
        {
            var p=new AE86Powertrain(); double peak=0;
            for(int i=0;i<240;i++){var t=p.Step(1.0/120,.5,0,0); peak=System.Math.Max(peak,t.left); Assert.That(t.left,Is.EqualTo(t.right));}
            Assert.That(peak,Is.GreaterThan(0)); Assert.That(p.Rpm,Is.InRange(850,7700));
        }
        [Test] public void DisengagementCutsDrive()
        { var p=new AE86Powertrain(); for(int i=0;i<120;i++) p.Step(1.0/120,1,0,0); var t=p.Step(1.0/120,1,0,0,true); Assert.That(t.left,Is.Zero); Assert.That(t.right,Is.Zero); }
        [Test] public void ResetRestoresInitialState()
        { var p=new AE86Powertrain(); for(int i=0;i<120;i++) p.Step(1.0/120,1,0,0); p.Reset(); Assert.That(p.Rpm,Is.EqualTo(900)); Assert.That(p.Gear,Is.EqualTo(1)); Assert.That(p.Clutch,Is.Zero); }
        [Test] public void CouplingCannotExceedEngineTorqueEnvelope()
        {
            var p=new AE86Powertrain();
            for(int i=0;i<1200;i++)
            {
                double rpm=p.Rpm;
                var torque=p.Step(1.0/120,.55,i%2==0?0:80,i%2==0?0:80);
                double ratio=AE86Powertrain.Ratio(p.Gear)*AE86Powertrain.FinalDrive*.9/2;
                Assert.That(torque.left,Is.LessThanOrEqualTo(AE86Powertrain.EngineTorque(rpm)*ratio+1e-8));
                Assert.That(torque.left,Is.GreaterThanOrEqualTo(-(12+.018*rpm*2*System.Math.PI/60)*ratio-1e-8));
            }
        }
        [Test] public void InvalidStepRejected()
        { Assert.Throws<System.ArgumentOutOfRangeException>(()=>new AE86Powertrain().Step(0,1,0,0)); }
    }
}
