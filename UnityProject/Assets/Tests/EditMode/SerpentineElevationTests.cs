using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class SerpentineElevationTests
    {
        [Test] public void FlatApproachAndSmoothJoin()
        {
            var e=new SerpentineElevation(42);
            Assert.That(e.Sample(80).height,Is.Zero);
            Assert.That(e.Sample(80).grade,Is.Zero);
            Assert.That(Math.Abs(e.Sample(80.001).grade),Is.LessThan(.00001));
        }
        [Test] public void GradeMatchesHeightDerivative()
        {
            var e=new SerpentineElevation(2026);
            for(double s=81;s<3000;s+=7)
            {
                double derivative=(e.Sample(s+.001).height-e.Sample(s-.001).height)/.002;
                Assert.That(e.Sample(s).grade,Is.EqualTo(derivative).Within(1e-7));
                Assert.That(Math.Abs(derivative),Is.LessThanOrEqualTo(.080001));
            }
        }
        [Test] public void CachedRoutePreservesDistanceAndJoins()
        {
            var r=VariableSerpentine.Generate(2026);
            for(double s=0;s<r.Length-.1;s+=.37)
            {
                var a=r.Sample(s);var b=r.Sample(s+.1);
                double distance=Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Z-a.Z,2));
                Assert.That(distance,Is.EqualTo(.1).Within(.0001));
                Assert.That(Math.Abs(a.Grade),Is.LessThanOrEqualTo(.08));
            }
            for(int i=1;i<r.Count;i++)
            {
                double s=r.Start(i);var a=r.Sample(s-.0001);var b=r.Sample(s+.0001);
                Assert.That(Math.Abs(a.Y-b.Y),Is.LessThan(.0001));
                Assert.That(Math.Abs(a.Grade-b.Grade),Is.LessThan(.0001));
            }
        }
        [Test] public void CachedSamplesAreDeterministic()
        {
            var r=VariableSerpentine.Generate(42);
            var a=r.Sample(123.456);r.Sample(r.Length);var b=r.Sample(123.456);
            Assert.That(a.X,Is.EqualTo(b.X));Assert.That(a.Y,Is.EqualTo(b.Y));Assert.That(a.Z,Is.EqualTo(b.Z));
        }
    }
}
