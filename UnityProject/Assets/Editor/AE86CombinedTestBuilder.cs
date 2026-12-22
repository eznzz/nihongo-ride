using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;
namespace NihongoRide.Editor
{
    public static class AE86CombinedTestBuilder
    {
        [MenuItem("Nihongo Ride/Open AE86 combined test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if(prefab==null) { Debug.LogError("Create AE86 physics chassis first."); return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string path="Assets/FirstRide/AE86CombinedTest.unity";
            if(!AssetDatabase.IsValidFolder("Assets/FirstRide")) AssetDatabase.CreateFolder("Assets","FirstRide");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null) { EditorSceneManager.OpenScene(path); return; }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var road=GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.transform.localScale=new Vector3(400,.3f,400);
            road.transform.position=new Vector3(0,-.15f,0);
            var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();
            camera.tag="MainCamera"; camera.farClipPlane=500;
            var light=new GameObject("Sun").AddComponent<Light>();
            light.type=LightType.Directional; light.transform.rotation=Quaternion.Euler(40,-35,0);
            RenderSettings.fog=false;
            new GameObject("Combined validation").AddComponent<AE86CombinedProbe>().SetTargets(prefab,road.transform,camera);
            EditorSceneManager.SaveScene(scene,path);
        }
    }
}
