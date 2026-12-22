using System;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class RouteRetreatTests
    {
        [Test] public void BoundaryIsRelativeToMaximumProgress()
        {
            var r=new RouteRetreat(40);
            Assert.That(r.Observe(2500),Is.False);
            Assert.That(r.Boundary,Is.EqualTo(1500));
            Assert.That(r.Observe(1500.01),Is.False);
            Assert.That(r.Observe(1500),Is.True);
            Assert.That(r.RespawnStation,Is.EqualTo(1508));
        }
        [Test] public void RepeatedUTurnsNeverMoveBoundary()
        {
            var r=new RouteRetreat(2100);
            for(int i=0;i<100;i++)
            {
                Assert.That(r.Observe(1100),Is.True);
                Assert.That(r.Observe(9999),Is.True,"Ignore observations during pending respawn.");
                r.CompleteRespawn();
                Assert.That(r.HighWater,Is.EqualTo(2100));
                Assert.That(r.Boundary,Is.EqualTo(1100));
                Assert.That(r.LastStation,Is.EqualTo(1108));
            }
            Assert.That(r.Observe(2000),Is.False);
            Assert.That(r.Boundary,Is.EqualTo(1100));
            Assert.That(r.Observe(2200),Is.False);
            Assert.That(r.Boundary,Is.EqualTo(1200));
        }
        [Test] public void BeginningIsNotNegativeAndStoppingIsFree()
        {
            var r=new RouteRetreat(40);
            for(int i=0;i<5000;i++)Assert.That(r.Observe(40),Is.False);
            Assert.That(r.Boundary,Is.Zero);
            Assert.That(r.Observe(0),Is.True);
            r.CompleteRespawn();
            Assert.That(r.LastStation,Is.EqualTo(8));
            Assert.That(r.HighWater,Is.EqualTo(40));
        }
        [Test] public void InvalidStationCannotCorruptProgress()
        {
            var r=new RouteRetreat(40);
            Assert.Throws<ArgumentOutOfRangeException>(()=>r.Observe(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(()=>r.Observe(-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>r.Observe(double.PositiveInfinity));
            Assert.That(r.HighWater,Is.EqualTo(40));
        }
        [Test] public void StationTracksCorrectLegThroughHairpinInBothDirections()
        {
            var route=SerpentineRoute.Reference(2026);
            const double start=40;
            var p=route.Sample(start).Point(-1.625);
            var tracker=new RouteStationTracker(route.Sample,route.Length,start,p.x,p.z);
            double end=route.Length-4;
            for(double s=start+2; s<=end;s+=2)
            {
                p=route.Sample(s).Point(-1.625);
                Assert.That(tracker.TryMove(p.x,p.z),Is.True,"Forward at "+s);
                Assert.That(tracker.Station,Is.EqualTo(s).Within(.05));
            }
            double last=tracker.Station;
            for(double s=last-2;s>=start;s-=2)
            {
                p=route.Sample(s).Point(-1.625);
                Assert.That(tracker.TryMove(p.x,p.z),Is.True,"Return at "+s);
                Assert.That(tracker.Station,Is.EqualTo(s).Within(.05));
            }
        }
        [Test] public void TeleportAndLargeOffRoadOffsetDoNotAdvanceTracker()
        {
            var route=SerpentineRoute.Reference(2026);
            var p=route.Sample(40);
            var tracker=new RouteStationTracker(route.Sample,route.Length,40,p.X,p.Z);
            var other=route.Sample(route.Start(2)+50);
            Assert.That(tracker.TryMove(other.X,other.Z),Is.False);
            Assert.That(tracker.TryMove(p.X+7,p.Z),Is.False);
            Assert.That(tracker.Station,Is.EqualTo(40));
            p=route.Sample(42);
            Assert.That(tracker.TryMove(p.X,p.Z),Is.True);
        }
    }
}
