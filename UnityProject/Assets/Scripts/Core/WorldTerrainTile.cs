using System;

namespace NihongoRide.Core
{
    // Same-resolution tiles share exact world coordinates and the same halo
    // samples for normals. Mixed-LOD edge stitching is a later rendering stage.
    public sealed class WorldTerrainTile
    {
        public const int Metres=64;
        public readonly long TileX,TileZ;
        public readonly int Step,Rows;
        public readonly double[] Heights,GradientX,GradientZ;
        public double X=>TileX*(double)Metres;
        public double Z=>TileZ*(double)Metres;
        public int Index(int x,int z)=>z*(Rows+1)+x;

        public WorldTerrainTile(WorldMountainSurface surface,long tileX,long tileZ,int step=2)
        {
            if(surface==null)throw new ArgumentNullException(nameof(surface));
            if(step!=1&&step!=2&&step!=4&&step!=8&&step!=16)throw new ArgumentOutOfRangeException(nameof(step));
            TileX=tileX;TileZ=tileZ;Step=step;Rows=Metres/step;
            int width=Rows+1,haloWidth=width+2;
            var halo=new double[haloWidth*haloWidth];
            for(int z=-1;z<=Rows+1;z++)for(int x=-1;x<=Rows+1;x++)
                halo[(z+1)*haloWidth+x+1]=surface.Height(X+x*step,Z+z*step);
            Heights=new double[width*width];GradientX=new double[Heights.Length];GradientZ=new double[Heights.Length];
            for(int z=0;z<=Rows;z++)for(int x=0;x<=Rows;x++)
            {
                int i=Index(x,z),j=(z+1)*haloWidth+x+1;
                Heights[i]=halo[j];
                double wx=X+x*step,wz=Z+z*step;
                // Fixed derivative spacing makes shared coarse/fine anchors identical.
                if(step==2)
                {
                    GradientX[i]=(halo[j+1]-halo[j-1])/4;
                    GradientZ[i]=(halo[j+haloWidth]-halo[j-haloWidth])/4;
                }
                else
                {
                    GradientX[i]=(surface.Height(wx+2,wz)-surface.Height(wx-2,wz))/4;
                    GradientZ[i]=(surface.Height(wx,wz+2)-surface.Height(wx,wz-2))/4;
                }
            }
        }
    }
}
