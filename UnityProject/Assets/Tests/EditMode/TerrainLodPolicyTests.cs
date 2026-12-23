using NUnit.Framework;
using NihongoRide.Core;
using System;
namespace NihongoRide.Tests
{
    public class TerrainLodPolicyTests
    {
        [TestCase(0,2)]
        [TestCase(3,4)]
        [TestCase(5,8)]
        [TestCase(9,16)]
        [TestCase(17,0)]
        public void DistanceBands(int tile,int step)
        {
            Assert.AreEqual(step,TerrainLodPolicy.Select(tile,0,0,0,0,0,Array.Empty<EndlessChunk>()));
        }
        [Test] public void CameraProtectsBehindVehicle()
        {
            Assert.AreEqual(2,TerrainLodPolicy.Select(-10,0,0,0,-640,0,Array.Empty<EndlessChunk>()));
        }
        [Test] public void RemoteRoadForcesFineTileAndNeighbor()
        {
            var road=new EndlessSerpentine(2026,4);
            var chunk=road.GetRegion(1).Chunk(0);
            long x=(long)Math.Floor(chunk.MinX/64),z=(long)Math.Floor(chunk.MinZ/64);
            Assert.AreEqual(2,TerrainLodPolicy.Select(x,z,0,-2000,0,-2000,new[]{chunk}));
            Assert.AreEqual(2,TerrainLodPolicy.Select((long)Math.Floor((chunk.MinX-8)/64),z,0,-2000,0,-2000,new[]{chunk}));
        }
    }
}
