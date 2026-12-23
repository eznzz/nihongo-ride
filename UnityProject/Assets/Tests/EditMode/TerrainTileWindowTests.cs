using NUnit.Framework;
using NihongoRide.Core;
using System;
using System.Collections.Generic;
namespace NihongoRide.Tests
{
    public class TerrainTileWindowTests
    {
        readonly EndlessChunk[] empty=Array.Empty<EndlessChunk>();
        [Test] public void SurroundingsAndBound()
        {
            var w=new TerrainTileWindow();var a=new Dictionary<(long,long),int>();var b=new Dictionary<(long,long),int>();
            Assert.IsTrue(w.TryPlan(a,b,0,0,0,0,empty));
            Assert.AreEqual(2,b[(-1,0)]);Assert.AreEqual(2,b[(0,-1)]);
            Assert.AreEqual(16,b[(15,0)]);Assert.LessOrEqual(b.Count,TerrainTileWindow.Capacity);
        }
        [Test] public void RetainsThenEvicts()
        {
            var w=new TerrainTileWindow();var a=new Dictionary<(long,long),int>{{(17,0),16}};var b=new Dictionary<(long,long),int>();
            Assert.IsTrue(w.TryPlan(a,b,0,0,0,0,empty));Assert.AreEqual(16,b[(17,0)]);
            Assert.IsTrue(w.TryPlan(a,b,-256,0,-256,0,empty));Assert.IsFalse(b.ContainsKey((17,0)));
            Assert.AreEqual(1,a.Count);
        }
        [Test] public void RemoteRoadIsResident()
        {
            var w=new TerrainTileWindow();var a=new Dictionary<(long,long),int>();var b=new Dictionary<(long,long),int>();
            var r=new EndlessSerpentine(2026,4).GetRegion(3).Chunk(0);
            Assert.IsTrue(w.TryPlan(a,b,0,0,0,0,new[]{r}));
            Assert.AreEqual(2,b[((long)Math.Floor(r.MinX/64),(long)Math.Floor(r.MinZ/64))]);
        }
    }
}
