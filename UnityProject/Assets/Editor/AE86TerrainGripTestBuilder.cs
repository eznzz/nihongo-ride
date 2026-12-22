using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class AE86TerrainGripTestBuilder
    {
        [MenuItem("Nihongo Ride/Open AE86 terrain grip test")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if (prefab==null) { Debug.LogError("Create AE86 physics chassis first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string folder="Assets/FirstRide";
            const string path=folder+"/AE86TerrainGripTest.unity";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets","FirstRide");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)
            {
                EditorSceneManager.OpenScene(path);
                Debug.Log("AE86 terrain grip test ready. Press Play; allow up to 180 simulation seconds.");
                return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var road=GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name="Adjustable diagnostic road";
            road.transform.position=new Vector3(0,-.15f,85);
            road.transform.localScale=new Vector3(28,.3f,220);
            var camera=new GameObject("Diagnostic chase camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.transform.position=new Vector3(3,5,-9);
            camera.transform.LookAt(new Vector3(0,1,3));
            camera.farClipPlane=350;
            var light=new GameObject("Test light").AddComponent<Light>();
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(40,-35,0);
            RenderSettings.fog=false;
            new GameObject("Terrain and wetness validation").AddComponent<AE86TerrainGripProbe>()
                .SetTargets(prefab,road.transform,camera);
            if (EditorSceneManager.SaveScene(scene,path))
                Debug.Log("AE86 terrain grip test ready. Press Play; allow up to 180 simulation seconds. Technical probe only.");
        }
    }
}
