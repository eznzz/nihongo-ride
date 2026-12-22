using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class MountainTurnoutTests
    {
        [Test] public void WidthTransitionsAndPlateau()
        {
            Assert.That(MountainTurnout.ExtraWidth(0),Is.Zero);
            Assert.That(MountainTurnout.ExtraWidth(8),Is.Zero);
            Assert.That(MountainTurnout.ExtraWidth(16),Is.EqualTo(1.6).Within(1e-8));
            Assert.That(MountainTurnout.ExtraWidth(24),Is.EqualTo(3.2));
            Assert.That(MountainTurnout.ExtraWidth(40),Is.EqualTo(3.2));
            Assert.That(MountainTurnout.ExtraWidth(56),Is.EqualTo(3.2));
            Assert.That(MountainTurnout.ExtraWidth(64),Is.EqualTo(1.6).Within(1e-8));
            Assert.That(MountainTurnout.ExtraWidth(72),Is.Zero);
            Assert.That(MountainTurnout.ExtraWidth(80),Is.Zero);
        }
        [Test] public void TapersAreSmoothAndNonnegative()
        {
            const double epsilon=1e-4;
            foreach(double s in new[]{MountainTurnout.Start,MountainTurnout.FullStart,MountainTurnout.FullEnd,MountainTurnout.End})
                Assert.That(Math.Abs((MountainTurnout.ExtraWidth(s+epsilon)-MountainTurnout.ExtraWidth(s-epsilon))/(2*epsilon)),Is.LessThan(1e-4));
            for(int s=0;s<=80;s++)
            {
                double width=MountainTurnout.ExtraWidth(s);
                Assert.That(width,Is.InRange(0,MountainTurnout.ExtraPavedWidth));
                Assert.That(Math.Abs(MountainTurnout.ExtraWidth(s+.01)-width)/.01,Is.LessThanOrEqualTo(.301));
            }
        }
        [Test] public void MeasuredAE86FitsOutsideTravelLane()
        {
            double right=MountainTurnout.ParkOffset+MountainTurnout.AE86Width/2;
            double left=MountainTurnout.ParkOffset-MountainTurnout.AE86Width/2;
            Assert.That(-MountainRoad.LaneWidth-right,Is.EqualTo(.685).Within(1e-8));
            Assert.That(left+MountainTurnout.PavedEdge(MountainTurnout.ParkDistance),Is.EqualTo(.685).Within(1e-8));
            Assert.That(MountainTurnout.ParkDistance-MountainTurnout.AE86Length/2,Is.GreaterThan(MountainTurnout.FullStart));
            Assert.That(MountainTurnout.ParkDistance+MountainTurnout.AE86Length/2,Is.LessThan(MountainTurnout.FullEnd));
        }
        [Test] public void TerrainTracksWideningWithoutChangingOuterBoundary()
        {
            var road=new MountainRoad();
            for(int r=0;r<=MountainRoad.RowsPerChunk;r++)
            {
                var st=road[r];
                Assert.That(MountainTerrain.Point(st,-1,0,2026,true),Is.EqualTo(st.Point(-MountainTurnout.ShoulderEdge(st.Distance))));
                Assert.That(MountainTerrain.CrossSlope(st,-1,0,2026,true),Is.EqualTo(st.Crossfall));
                Assert.That(MountainTerrain.SurfaceOffset(st,-1,MountainTerrain.OuterOffset-MountainTerrain.Edge,true),Is.EqualTo(-24).Within(1e-8));
                Assert.That(MountainTerrain.Point(st,1,6,2026,true),Is.EqualTo(MountainTerrain.Point(st,1,6,2026)));
                double previous=-24;
                for(int c=MountainTerrain.Columns-2;c>=0;c--)
                {
                    double o=MountainTerrain.SurfaceOffset(st,-1,MountainTerrain.Setback(c),true);
                    Assert.That(o,Is.GreaterThan(previous)); previous=o;
                }
            }
        }
        [Test] public void NoWideningPastInitialStraight()
        {
            var road=new MountainRoad();
            for(int r=MountainRoad.RowsPerChunk;r<=road.LastRow;r++)
            {
                var st=road[r];
                Assert.That(MountainTurnout.ExtraWidth(st.Distance),Is.Zero);
                Assert.That(MountainTerrain.Point(st,-1,6,2026,true),Is.EqualTo(MountainTerrain.Point(st,-1,6,2026)));
            }
        }
    }
}
