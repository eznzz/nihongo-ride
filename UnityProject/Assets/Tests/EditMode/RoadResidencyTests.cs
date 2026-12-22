using System;
using System.Collections.Generic;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class RoadResidencyTests
    {
        [Test] public void NearbyNonadjacentLegAndCameraAreResident()
        {
            var candidates=new[]{
                new RoadChunkBounds(1,-5,0,5,80),
                new RoadChunkBounds(90,35,0,45,80),
                new RoadChunkBounds(200,490,0,510,80),
                new RoadChunkBounds(201,900,0,910,80)};
            var active=new HashSet<int>();var next=new HashSet<int>();
            Assert.That(new RoadResidency().TrySelect(candidates,active,next,0,40,500,40),Is.True);
            Assert.That(next,Is.EquivalentTo(new[]{1,90,200}));
        }
        [Test] public void HysteresisKeepsOnlyPreviouslyLoadedChunksUntilUnloadRadius()
        {
            var candidates=new[]{new RoadChunkBounds(1,210,0,220,10),new RoadChunkBounds(2,210,0,220,10)};
            var active=new HashSet<int>{1};var next=new HashSet<int>();
            var w=new RoadResidency();
            Assert.That(w.TrySelect(candidates,active,next,0,0,0,0),Is.True);
            Assert.That(next,Is.EquivalentTo(new[]{1}));
            Assert.That(w.TrySelect(candidates,active,next,-60,0,-60,0),Is.True);
            Assert.That(next,Is.Empty);
        }
        [Test] public void CapacityOverflowDoesNotEvictPreviouslyActiveRoad()
        {
            var candidates=new[]{new RoadChunkBounds(1,0,0,1,1),new RoadChunkBounds(2,0,0,1,1)};
            var active=new HashSet<int>{1};var next=new HashSet<int>();
            Assert.That(new RoadResidency(180,260,1).TrySelect(candidates,active,next,0,0,0,0),Is.False);
            Assert.That(active,Is.EquivalentTo(new[]{1}));
            Assert.That(next,Is.Empty);
        }
        // 100 km forward, 1 km return, then 1 km forward. Synthetic aligned legs;
        // bounds are conservative rectangles, not centre-point distances or Unity memory.
        [TestCase(1,7)]
        [TestCase(3,21)]
        [TestCase(5,32)]
        public void LongTravelKeepsBoundedSpatialWindow(int legs,int expectedPeak)
        {
            var w=new RoadResidency();
            var active=new HashSet<int>();var next=new HashSet<int>();
            var candidates=new List<RoadChunkBounds>(64);int peak=0;
            for(int tick=0;tick<=20400;tick++)
            {
                int s=tick<=20000?tick*5:tick<=20200?100000-(tick-20000)*5:99000+(tick-20200)*5;
                candidates.Clear();
                for(int l=0;l<legs;l++)
                for(int c=Math.Max(0,(int)Math.Floor((s-270)/80d));c<=(int)Math.Floor((s+270)/80d);c++)
                    candidates.Add(new RoadChunkBounds(l*100000+c,l*35-4.35,c*80-4.35,l*35+4.35,(c+1)*80+4.35));
                Assert.That(w.TrySelect(candidates,active,next,0,s,0,s),Is.True,"Capacity at "+s);
                peak=Math.Max(peak,next.Count);var swap=active;active=next;next=swap;
            }
            Assert.That(peak,Is.EqualTo(expectedPeak));
        }
    }
}
