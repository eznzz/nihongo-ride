using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Tile-local meshes remain suitable for a later floating-origin streamer.
    public static class WorldTerrainMesh
    {
        public static Mesh Build(WorldTerrainTile tile,int west=0,int east=0,int south=0,int north=0)
        {
            int w=tile.Rows+1,count=w*w;
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];
            var tri=new int[tile.Rows*tile.Rows*6];int t=0;
            for(int z=0;z<w;z++)for(int x=0;x<w;x++)
            {
                int i=tile.Index(x,z);
                v[i]=new Vector3(x*tile.Step,(float)tile.Heights[i],z*tile.Step);
                n[i]=new Vector3(-(float)tile.GradientX[i],1,-(float)tile.GradientZ[i]).normalized;
                // Tile origins are integral metres; a repeatable UV phase is
                // sufficient for this diagnostic. Production materials may use
                // a world-anchored shader for long-distance texture detail.
                uv[i]=new Vector2((float)(tile.X%1024+x*tile.Step),(float)(tile.Z%1024+z*tile.Step));
                if(x==tile.Rows||z==tile.Rows)continue;
                tri[t++]=i;tri[t++]=i+w;tri[t++]=i+1;
                tri[t++]=i+1;tri[t++]=i+w;tri[t++]=i+w+1;
            }
            Stitch(tile,v,n,west,true,0);
            Stitch(tile,v,n,east,true,tile.Rows);
            Stitch(tile,v,n,south,false,0);
            Stitch(tile,v,n,north,false,tile.Rows);
            var mesh=new Mesh{name=$"Mountain tile {tile.TileX},{tile.TileZ}"};
            mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateBounds();
            return mesh;
        }

        static void Stitch(WorldTerrainTile tile,Vector3[] vertices,Vector3[] normals,int coarseStep,bool vertical,int fixedIndex)
        {
            if(coarseStep==0||coarseStep==tile.Step)return;
            for(int i=0;i<=tile.Rows;i++)
            {
                var b=TerrainLodEdge.Bracket(i*tile.Step,tile.Step,coarseStep);
                int a=vertical?tile.Index(fixedIndex,b.lower):tile.Index(b.lower,fixedIndex);
                int c=vertical?tile.Index(fixedIndex,b.upper):tile.Index(b.upper,fixedIndex);
                int j=vertical?tile.Index(fixedIndex,i):tile.Index(i,fixedIndex);
                if(b.fraction==0)continue;
                var p=vertices[j];p.y=Mathf.Lerp(vertices[a].y,vertices[c].y,(float)b.fraction);
                vertices[j]=p;
                normals[j]=Vector3.Lerp(normals[a],normals[c],(float)b.fraction);
            }
        }

        // Real road has thickness. Seal the intentional underlay offset at
        // the two outer shoulder edges instead of leaving a floating sheet.
        // Skirts are visual only; the existing upper road collider is unchanged.
        public static Mesh ShoulderSkirt(Mesh road,WorldMountainSurface surface,double worldX,double worldZ)
        {
            const int columns=5;
            var source=road.vertices;int rows=source.Length/columns;
            if(rows<2||source.Length!=rows*columns)throw new System.ArgumentException("Unexpected road mesh.");
            var v=new Vector3[rows*4];var uv=new Vector2[v.Length];
            var tri=new int[(rows-1)*12];int t=0;
            for(int side=0;side<2;side++)for(int r=0;r<rows;r++)
            {
                int i=side*rows*2+r*2;
                var top=source[r*columns+(side==0?0:4)];
                double h=surface.Height(worldX+top.x,worldZ+top.z);
                v[i]=top;
                v[i+1]=new Vector3(top.x,Mathf.Min(top.y-.02f,(float)h-.18f),top.z);
                uv[i]=new Vector2(r*2,0);uv[i+1]=new Vector2(r*2,top.y-v[i+1].y);
                if(r==rows-1)continue;
                if(side==0){tri[t++]=i;tri[t++]=i+1;tri[t++]=i+2;tri[t++]=i+2;tri[t++]=i+1;tri[t++]=i+3;}
                else {tri[t++]=i;tri[t++]=i+2;tri[t++]=i+1;tri[t++]=i+2;tri[t++]=i+3;tri[t++]=i+1;}
            }
            var mesh=new Mesh{name=road.name+" shoulder base"};
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
