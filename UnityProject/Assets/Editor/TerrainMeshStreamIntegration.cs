using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using NihongoRide.Core;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class TerrainMeshStreamIntegration
    {
        [MenuItem("Nihongo Ride/Validate dynamic terrain meshes")]
        public static void Validate()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            if(!material){Debug.LogError("Missing TechnicalAsphalt.mat");return;}
            var root=new GameObject("Temporary terrain stream diagnostic");
            try
            {
                var surface=new WorldMountainSurface(2026,new EndlessSerpentine(2026,4),coupledBlend:true);
                using(var stream=new TerrainMeshStream(surface,material,root.transform))
                {
                    var first=new Dictionary<(long,long),int>{{(0,2),2},{(1,2),4},{(0,3),8}};
                    var second=new Dictionary<(long,long),int>{{(0,2),4},{(1,2),2},{(1,3),8}};
                    Require(stream.Begin(first),"Initial plan");
                    Require(!stream.Tick(1)&&stream.Count==0&&stream.Pending==2,"Initial budget");
                    Require(stream.Tick(2)&&stream.Count==3,"Initial activation");
                    var old=Visible(root);
                    Require(old.Count==3,"Initial visibility");
                    Require(stream.Begin(second),"Replacement plan");
                    Require(!stream.Tick(1)&&stream.Count==3,"Replacement budget");
                    Require(old.SetEquals(Visible(root)),"Old surface retained");
                    stream.Cancel();
                    Require(!stream.Busy&&stream.Pending==0&&old.SetEquals(Visible(root)),"Cancel preserves surface");
                    Require(stream.Begin(second),"Retry");
                    Require(!stream.Tick(1)&&old.SetEquals(Visible(root)),"Retry staging");
                    Require(stream.Tick(2)&&stream.Count==3&&Visible(root).Count==3,"Replacement activation");
                    Require(stream.Begin(second)&&stream.Pending==0&&stream.Tick(),"Unchanged plan");
                    Require(stream.Begin(new Dictionary<(long,long),int>())&&stream.Tick()&&stream.Count==0&&Visible(root).Count==0,"Eviction");
                    Require(stream.Begin(first)&&stream.Tick(3)&&Visible(root).Count==3,"Regeneration");
                }
                Require(root.transform.childCount==0,"Disposal");
                Debug.Log("PASS Dynamic terrain meshes: budget, staging, cancellation, LOD replacement, unchanged plan, eviction, regeneration, disposal.");
            }
            catch(Exception e){Debug.LogError("FAIL Dynamic terrain meshes: "+e);}
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static HashSet<int> Visible(GameObject root)
        {
            var ids=new HashSet<int>();
            foreach(Transform child in root.transform)
                if(child.gameObject.activeSelf)ids.Add(child.gameObject.GetInstanceID());
            return ids;
        }
        static void Require(bool condition,string message)
        {if(!condition)throw new InvalidOperationException(message);}
    }
}
