using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class VariableSerpentineTests
    {
        [TestCase(30,60,1.5)]
        [TestCase(60,30,-1.5)]
        public void VariableTurnIntegratesAngle(double a,double b,double angle)
        {
            var e=SerpentineElement.VariableTurn(a,b,angle,12,20);
            Assert.That(e.Sample(e.Length).heading,Is.EqualTo(angle).Within(1e-10));
            Assert.That(e.Sample(e.Transition).curvature,Is.EqualTo(Math.Sign(angle)/a).Within(1e-10));
            Assert.That(e.Sample(e.Length-e.ExitTransition).curvature,Is.EqualTo(Math.Sign(angle)/b).Within(1e-10));
            double sum=0; const int n=10000;
            for(int i=0;i<n;i++)sum+=e.Sample((i+.5)*e.Length/n).curvature*e.Length/n;
            Assert.That(sum,Is.EqualTo(angle).Within(1e-6));
        }
        [Test] public void SeededCandidatesRespectBounds()
        {
            foreach(int seed in new[]{-1,0,42,2026,int.MaxValue})
            {
                var r=VariableSerpentine.Generate(seed);
                var b=VariableSerpentine.Generate(seed);
                Assert.That(r.Length,Is.EqualTo(b.Length));
                int turns=0;
                for(int i=0;i<r.Count;i++)
                {
                    var e=r.Element(i);
                    if(e.TurnAngle==0) { Assert.That(e.Length,Is.InRange(20,250)); continue; }
                    turns++;
                    Assert.That(Math.Abs(e.TurnAngle),Is.InRange(Math.PI/18-1e-10,Math.PI+1e-10));
                    Assert.That(e.Sample(0).curvature,Is.Zero);
                    Assert.That(e.Sample(e.Length).curvature,Is.Zero);
                    for(int j=0;j<=100;j++)
                        Assert.That(Math.Abs(e.Sample(e.Length*(j/100.0)).curvature),Is.LessThanOrEqualTo(1.0/15+1e-10));
                }
                Assert.That(turns,Is.EqualTo(12));
            }
        }
        [Test] public void ImpossibleTransitionRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>SerpentineElement.VariableTurn(15,15,.2,40,40));
        }
    }
}
