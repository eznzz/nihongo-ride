using System;
using System.Collections.Generic;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class VariableTurnoutTests
    {
        static SerpentineRoute Fixture()=>new SerpentineRoute(new[]{
            SerpentineElement.Straight(80),SerpentineElement.Turn(65,Math.PI/4,12),
            SerpentineElement.Straight(260),SerpentineElement.Turn(70,-Math.PI/2,16),
            SerpentineElement.Straight(280),SerpentineElement.Turn(65,Math.PI/4,12),
            SerpentineElement.Straight(320)});
        [Test] public void AsymmetricTapersHaveSmoothEndpoints()
        {
            var p=new TurnoutProfile(20,25,30,30,5,-1);
            Assert.That(p.Extra(p.Start),Is.Zero);
            Assert.That(p.Extra(p.FullStart),Is.EqualTo(5));
            Assert.That(p.Extra(p.FullEnd),Is.EqualTo(5));
            Assert.That(p.Extra(p.End),Is.Zero);
            const double h=.001;
            foreach(double x in new[]{p.Start,p.FullStart,p.FullEnd,p.End})
            {
                Assert.That(Math.Abs(p.Extra(x+h)-p.Extra(x-h))/(2*h),Is.LessThan(1e-5));
                Assert.That(Math.Abs(p.Extra(x+h)-2*p.Extra(x)+p.Extra(x-h))/(h*h),Is.LessThan(.001));
            }
            Assert.That(p.ParkOffset,Is.EqualTo(-5.75));
        }
        [Test] public void SeedRepeatsAndDimensionsVary()
        {
            var route=Fixture();
            var a=TurnoutLayout.Generate(route,2026,(x,z)=>0);
            var b=TurnoutLayout.Generate(route,2026,(x,z)=>0);
            Assert.That(a.Count,Is.GreaterThanOrEqualTo(4));
            Assert.That(b.Count,Is.EqualTo(a.Count));
            var widths=new HashSet<double>();var lengths=new HashSet<double>();
            for(int i=0;i<a.Count;i++)
            {
                Assert.That(a[i].Start,Is.EqualTo(b[i].Start));
                Assert.That(a[i].Width,Is.EqualTo(b[i].Width));
                Assert.That(a[i].Side,Is.EqualTo(b[i].Side));
                Assert.That(a[i].FullLength,Is.EqualTo(b[i].FullLength));
                Assert.That(a[i].Width,Is.InRange(2.8,6));
                Assert.That(a[i].FullLength,Is.InRange(12,50));
                Assert.That(TurnoutLayout.IsStraight(route,a[i].Start,a[i].End),Is.True);
                if(i>0)Assert.That(a[i].Start-a[i-1].End,Is.GreaterThanOrEqualTo(80-1e-8));
                widths.Add(a[i].Width);lengths.Add(a[i].FullLength);
            }
            Assert.That(widths.Count,Is.GreaterThanOrEqualTo(3));
            Assert.That(lengths.Count,Is.GreaterThanOrEqualTo(3));
            Assert.That(a[0].Side,Is.EqualTo(-1));
            Assert.That(a[0].ParkStation,Is.EqualTo(40));
        }
        [Test] public void TerrainDeterminesSideAndCanRejectBothSides()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(550)});
            var left=TurnoutLayout.Generate(route,52,(x,z)=>Math.Max(0,x)*4,false);
            var right=TurnoutLayout.Generate(route,52,(x,z)=>Math.Max(0,-x)*4,false);
            Assert.That(left.Count,Is.GreaterThan(0));Assert.That(right.Count,Is.GreaterThan(0));
            for(int i=0;i<left.Count;i++)Assert.That(left[i].Side,Is.EqualTo(-1));
            for(int i=0;i<right.Count;i++)Assert.That(right[i].Side,Is.EqualTo(1));
            Assert.That(TurnoutLayout.Generate(route,52,(x,z)=>100,false).Count,Is.Zero);
            Assert.Throws<InvalidOperationException>(()=>TurnoutLayout.Generate(route,52,(x,z)=>100));
        }
        [Test] public void CurvatureAndTaperOverlapAreRejected()
        {
            var route=Fixture();
            Assert.Throws<ArgumentException>(()=>new TurnoutLayout(route,new[]{new TurnoutProfile(65,16,20,16,3.2,-1)}));
            Assert.Throws<ArgumentException>(()=>new TurnoutLayout(new SerpentineRoute(new[]{SerpentineElement.Straight(250)}),
                new[]{new TurnoutProfile(8,16,20,16,3.2,-1),new TurnoutProfile(70,16,20,16,3.2,1)}));
            Assert.Throws<ArgumentException>(()=>new TurnoutProfile(20,12,30,12,6,1));
        }
        [Test] public void LaneEdgesWidenOnlyOnSelectedSide()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(200)});
            var p=new TurnoutProfile(20,30,40,31,6,1);
            var layout=new TurnoutLayout(route,new[]{p});
            Assert.That(layout.PavedEdge(p.ParkStation,1),Is.EqualTo(9.25));
            Assert.That(layout.ShoulderEdge(p.ParkStation,1),Is.EqualTo(10.25));
            Assert.That(layout.PavedEdge(p.ParkStation,-1),Is.EqualTo(3.25));
            Assert.That(layout.ShoulderEdge(p.End,1),Is.EqualTo(4.25));
        }
        [Test] public void RouteTrackerAcceptsWidePocketOnlyOnItsOwnSide()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(200)});
            var p=new TurnoutProfile(20,30,40,31,6,1);
            var layout=new TurnoutLayout(route,new[]{p});
            var track=new RouteStationTracker(route.Sample,route.Length,p.ParkStation,7.5,p.ParkStation,
                (s,side)=>layout.ShoulderEdge(s,side)+1.25);
            Assert.That(track.TryMove(8.5,p.ParkStation+1),Is.True);
            track.Reanchor(p.ParkStation,-7,p.ParkStation);
            Assert.That(track.TryMove(-7,p.ParkStation+1),Is.False);
            track.Reanchor(p.End+5,7,p.End+5);
            Assert.That(track.TryMove(7,p.End+6),Is.False);
        }
    }

    public sealed class RoadFootprintClearanceTests
    {
        [Test] public void TightHairpinWithValidLaneFootprintIsClear()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(80),
                SerpentineElement.Turn(15,Math.PI,12),SerpentineElement.Straight(100)});
            Assert.That(RoadFootprintClearance.IsClear(route),Is.True);
        }
        [Test] public void WideStraightTurnoutCanBeClear()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(200)});
            var layout=new TurnoutLayout(route,new[]{new TurnoutProfile(20,30,40,31,6,-1)});
            Assert.That(RoadFootprintClearance.IsClear(route,layout),Is.True);
        }
        [Test] public void ClosedLoopRejectedWithoutHeightExemption()
        {
            var route=new SerpentineRoute(new[]{SerpentineElement.Turn(25,Math.PI,12),
                SerpentineElement.Turn(25,Math.PI,12)},new SerpentineElevation(52));
            Assert.That(RoadFootprintClearance.IsClear(route),Is.False);
        }
        [Test] public void ClearCenterlineCanBecomeBlockedByOpposingTurnouts()
        {
            // The hairpin and S shift bring the return leg to about 17.4 m
            // from the original leg: plain 8.5 m road is fine, two 10.25 m
            // facing half-widths overlap.
            var route=new SerpentineRoute(new[]{SerpentineElement.Straight(400),
                SerpentineElement.Turn(15,Math.PI,12),SerpentineElement.Turn(15,Math.PI/4,6),
                SerpentineElement.Turn(15,-Math.PI/4,6),SerpentineElement.Straight(300)});
            Assert.That(RoadFootprintClearance.IsClear(route),Is.True);
            var layout=new TurnoutLayout(route,new[]{
                new TurnoutProfile(100,30,40,31,6,1),
                new TurnoutProfile(route.Start(4)+170,30,40,31,6,1)});
            Assert.That(RoadFootprintClearance.IsClear(route,layout),Is.False);
        }
        [Test] public void ActualLayoutCannotBeUsedWithDifferentRoute()
        {
            var a=new SerpentineRoute(new[]{SerpentineElement.Straight(200)});
            var b=new SerpentineRoute(new[]{SerpentineElement.Straight(200)});
            Assert.Throws<ArgumentException>(()=>RoadFootprintClearance.IsClear(b,new TurnoutLayout(a,new TurnoutProfile[0])));
        }
    }
}
