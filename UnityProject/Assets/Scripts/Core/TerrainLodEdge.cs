using System;
namespace NihongoRide.Core
{
    // Edge vertices of a fine tile follow the adjacent coarse edge exactly.
    // Interpolate gradients as well as heights; the mesh interpolates unit normals separately.
    public static class TerrainLodEdge
    {
        public static (int lower,int upper,double fraction) Bracket(int coordinate,int fineStep,int coarseStep)
        {
            if(fineStep<=0||coarseStep<fineStep||coarseStep%fineStep!=0||
                WorldTerrainTile.Metres%coarseStep!=0||coordinate<0||
                coordinate>WorldTerrainTile.Metres||coordinate%fineStep!=0)
                throw new ArgumentOutOfRangeException();
            int lower=coordinate/coarseStep*coarseStep;
            int upper=Math.Min(lower+coarseStep,WorldTerrainTile.Metres);
            return(lower/fineStep,upper/fineStep,upper==lower?0:(double)(coordinate-lower)/(upper-lower));
        }
    }
}
