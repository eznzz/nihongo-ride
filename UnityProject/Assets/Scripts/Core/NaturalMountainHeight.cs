using System;

namespace NihongoRide.Core
{
    // Stateless world-coordinate height source, independent of road generation.
    public sealed class NaturalMountainHeight
    {
        readonly int seed;
        public NaturalMountainHeight(int seed){this.seed=seed;}
        static double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*t*(10+t*(-15+6*t));}
        static double Lerp(double a,double b,double t)=>a+(b-a)*t;
        static void Validate(double x,double z){if(!(Math.Abs(x)<=1e13&&Math.Abs(z)<=1e13))throw new ArgumentOutOfRangeException();}
        double Hash(long x,long z,ulong salt)
        {
            unchecked {return 2*RegionSeed.Unit(RegionSeed.Mix((ulong)(uint)seed^
                RegionSeed.Mix((ulong)x)^RegionSeed.Mix((ulong)z+0x9E3779B97F4A7C15UL)^salt))-1;}
        }
        double Noise(double x,double z,double scale,ulong salt)
        {
            double u=x/scale,v=z/scale;
            long a=(long)Math.Floor(u),b=(long)Math.Floor(v);
            double t=Smooth(u-a),q=Smooth(v-b);
            return Lerp(Lerp(Hash(a,b,salt),Hash(a+1,b,salt),t),
                Lerp(Hash(a,b+1,salt),Hash(a+1,b+1,salt),t),q);
        }
        public static readonly double NaturalWavelengthScale =
            Math.Max(1, Math.Sqrt(2)*3.75*(62.0/240+25.0/88+8.0/30+2.5/12)/
                Math.Tan(TerrainSlopePolicy.LimitDegrees(80)*Math.PI/180));
        public double Height(double x,double z)
        {
            Validate(x,z);
            // Broad mountain masses plus medium and small landform variation.
            // Coastline, distant ocean and art-directed ridgelines are later layers.
            // Quintic value noise has |partial derivative| <= 3.75/scale.
            // Sum the worst-case gradient norms, not individual slope angles.
            // Increase wavelengths uniformly to retain mountain height variation.
            return 110+62*Noise(x,z,240*NaturalWavelengthScale,0x231UL)+
                25*Noise(x,z,88*NaturalWavelengthScale,0x82UL)+
                8*Noise(x,z,30*NaturalWavelengthScale,0x512UL)+
                2.5*Noise(x,z,12*NaturalWavelengthScale,0x31UL);
        }
    }
}
