using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Core;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class TerrainLodIntegration
    {
        [MenuItem("Nihongo Ride/Open mixed LOD terrain test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            if(material==null){Debug.LogError("Technical asphalt material required.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var road=new EndlessSerpentine(2026,4);
            var surface=new WorldMountainSurface(2026,road,coupledBlend:true);
            int[,] steps={{2,4,8},{2,2,16},{4,8,16}};
            var tiles=new WorldTerrainTile[3,3];
            var meshes=new Mesh[3,3];
            int Neighbor(int x,int z,int step)=>x>=0&&x<3&&z>=0&&z<3&&steps[z,x]>step?steps[z,x]:0;
            for(int z=0;z<3;z++)for(int x=0;x<3;x++)
            {
                int step=steps[z,x];
                var tile=new WorldTerrainTile(surface,x-1,z+2,step);
                tiles[z,x]=tile;
                var mesh=WorldTerrainMesh.Build(tile,Neighbor(x-1,z,step),Neighbor(x+1,z,step),Neighbor(x,z-1,step),Neighbor(x,z+1,step));
                meshes[z,x]=mesh;
                var go=new GameObject($"Tile {x},{z} step {step}");
                go.transform.position=new Vector3((float)tile.X,0,(float)tile.Z);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            float maxGap=0,maxNormal=0;int samples=0;
            void Compare(int ax,int az,int bx,int bz,bool vertical)
            {
                var a=tiles[az,ax];var b=tiles[bz,bx];
                bool swap=a.Step>b.Step;
                var fine=swap?b:a;var coarse=swap?a:b;
                var fm=swap?meshes[bz,bx]:meshes[az,ax];
                var cm=swap?meshes[az,ax]:meshes[bz,bx];
                var fv=fm.vertices;var cv=cm.vertices;var fn=fm.normals;var cn=cm.normals;
                int fi=swap?0:fine.Rows,ci=swap?coarse.Rows:0;
                for(int i=0;i<=fine.Rows;i++)
                {
                    float q=(float)(i*fine.Step)/coarse.Step;
                    int lo=Mathf.FloorToInt(q),hi=Mathf.Min(lo+1,coarse.Rows);
                    int f=vertical?fine.Index(fi,i):fine.Index(i,fi);
                    int l=vertical?coarse.Index(ci,lo):coarse.Index(lo,ci);
                    int u=vertical?coarse.Index(ci,hi):coarse.Index(hi,ci);
                    maxGap=Mathf.Max(maxGap,Mathf.Abs(fv[f].y-Mathf.Lerp(cv[l].y,cv[u].y,q-lo)));
                    maxNormal=Mathf.Max(maxNormal,Vector3.Distance(fn[f],Vector3.Lerp(cn[l],cn[u],q-lo)));
                    samples++;
                }
            }
            for(int z=0;z<3;z++)for(int x=0;x<3;x++)
            {
                if(x<2)Compare(x,z,x+1,z,true);
                if(z<2)Compare(x,z,x,z+1,false);
            }
            var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();
            camera.tag="MainCamera";camera.transform.position=new Vector3(32,240,40);
            camera.transform.LookAt(new Vector3(32,100,220));camera.farClipPlane=600;
            var light=new GameObject("Diagnostic sun").AddComponent<Light>();
            light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(45,-35,0);
            RenderSettings.fog=false;RenderSettings.ambientLight=Color.gray;
            string report=$"Mixed LOD: 9 tiles, 12 seams, {samples} samples; max height gap={maxGap:F8} m; max normal delta={maxNormal:F8}";
            if(maxGap<=.0001f&&maxNormal<=.0001f)Debug.Log("PASS "+report);
            else Debug.LogError("FAIL "+report);
            // Unsaved diagnostic scene: generated meshes are transient.
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
