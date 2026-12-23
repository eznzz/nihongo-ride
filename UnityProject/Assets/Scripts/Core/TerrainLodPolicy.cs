using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Spatial selection independent of heading and route progress.
    // Road descriptors must include every resident or pending road chunk.
    public static class TerrainLodPolicy
    {
        public const double RoadMargin=16;
        static double Gap(double a0,double a1,double b0,double b1)
            =>Math.Max(0,Math.Max(a0-b1,b0-a1));
        static double Distance(double x,double z,double left,double bottom,double right,double top)
        {
            double dx=Gap(x,x,left,right),dz=Gap(z,z,bottom,top);
            return dx*dx+dz*dz;
        }
        public static int Select(long tileX,long tileZ,double x,double z,double camX,double camZ,
            IReadOnlyList<EndlessChunk> roads)
        {
            if(roads==null)throw new ArgumentNullException(nameof(roads));
            if(!(Math.Abs(x)<=1e13&&Math.Abs(z)<=1e13&&Math.Abs(camX)<=1e13&&Math.Abs(camZ)<=1e13))
                throw new ArgumentOutOfRangeException();
            double left=tileX*(double)WorldTerrainTile.Metres,bottom=tileZ*(double)WorldTerrainTile.Metres;
            double right=left+WorldTerrainTile.Metres,top=bottom+WorldTerrainTile.Metres;
            double d=Math.Min(Distance(x,z,left,bottom,right,top),Distance(camX,camZ,left,bottom,right,top));
            bool protectedRoad=false;
            foreach(var r in roads)
            {
                double dx=Gap(left,right,r.MinX,r.MaxX),dz=Gap(bottom,top,r.MinZ,r.MaxZ);
                if(dx*dx+dz*dz<=RoadMargin*RoadMargin){protectedRoad=true;break;}
            }
            if(protectedRoad||d<=128*128)return 2;
            if(d<=256*256)return 4;
            if(d<=512*512)return 8;
            if(d<=1024*1024)return 16;
            return 0;
        }
    }
}
