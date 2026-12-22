using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class SerpentineRouteTests
    {
        [Test] public void HairpinTurnsExactly180Degrees()
        {
            var e=SerpentineElement.Turn(25,Math.PI,12);
            Assert.That(e.Sample(e.Length).heading,Is.EqualTo(Math.PI).Within(1e-10));
            Assert.That(e.Sample(0).curvature,Is.Zero);
            Assert.That(e.Sample(e.Length).curvature,Is.Zero);
            Assert.That(e.Sample(e.Length/2).curvature,Is.EqualTo(.04).Within(1e-10));
        }
        [Test] public void MirroredTurn()
        {
            var a=SerpentineElement.Turn(25,Math.PI,12);
            var b=SerpentineElement.Turn(25,-Math.PI,12);
            Assert.That(b.Sample(20).heading,Is.EqualTo(-a.Sample(20).heading));
        }
        [Test] public void StraightAfterHairpinRunsBackwards()
        {
            var r=SerpentineRoute.Reference(2026);
            double s=r.Start(2);
            var a=r.Sample(s);var b=r.Sample(s+20);
            Assert.That(b.Z-a.Z,Is.EqualTo(-20).Within(.001));
            Assert.That(b.X-a.X,Is.EqualTo(0).Within(.001));
        }
        [Test] public void JoinsAreContinuous()
        {
            var r=SerpentineRoute.Reference(2026);
            for(int i=1;i<r.Count;i++)
            {
                double s=r.Start(i);var a=r.Sample(s-.0001);var b=r.Sample(s+.0001);
                Assert.That(Math.Abs(a.Heading-b.Heading),Is.LessThan(1e-6));
                Assert.That(Math.Abs(a.Curvature-b.Curvature),Is.LessThan(1e-6));
                Assert.That(Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2)),Is.LessThan(.001));
            }
        }
        [Test] public void SeedRepeats()
        {
            var a=SerpentineRoute.Reference(42);var b=SerpentineRoute.Reference(42);
            Assert.That(a.Length,Is.EqualTo(b.Length));
            Assert.That(a.Sample(150).X,Is.EqualTo(b.Sample(150).X));
        }
        [Test] public void InvalidRadiusRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>SerpentineElement.Turn(10,Math.PI,12));
        }
    }
}
