using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class RegionalReliefControlsTests
    {
        static RegionalReliefControls Create(int capacity=2)=>new RegionalReliefControls(new EndlessSerpentine(2026),new NaturalMountainHeight(2026),s=>110,capacity);
        [Test] public void UniqueStationOwnership()
        {
            var c=Create();var a=c.Region(0);var b=c.Region(1);
            Assert.AreEqual(16,a.Count);Assert.AreEqual(16,b.Count);
            var road=new EndlessSerpentine(2026);var p=road.Sample(1280);
            Assert.AreEqual(p.X,b[0].X);Assert.AreEqual(p.Z,b[0].Z);
        }
        [Test] public void EvictionAndRegeneration()
        {
            var c=Create();var a=c.Region(0);
            for(int i=1;i<=8;i++)c.Region(i);
            Assert.AreEqual(2,c.Count);Assert.AreEqual(2,c.Peak);
            var b=c.Region(0);
            for(int i=0;i<a.Count;i++){Assert.AreEqual(a[i].X,b[i].X);Assert.AreEqual(a[i].Z,b[i].Z);Assert.AreEqual(a[i].Correction,b[i].Correction);}
        }
        [Test] public void OverlappingWindowsAgree()
        {
            var c=Create();var a=c.BuildWindow(840);var b=c.BuildWindow(920);
            for(int z=800;z<=960;z+=8)
                for(int x=-100;x<=100;x+=20)
                    Assert.AreEqual(a.Correction(x,z),b.Correction(x,z),1e-10);
        }
        [Test] public void CorrectionMatchesTargetAtControl()
        {
            var c=Create();var p=c.Region(0)[0];var n=new NaturalMountainHeight(2026);
            Assert.AreEqual(110,n.Height(p.X,p.Z)+p.Correction,1e-10);
        }
    }
}
