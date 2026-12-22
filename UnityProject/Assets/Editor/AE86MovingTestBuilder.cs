using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;
namespace NihongoRide.Editor
{
    public static class AE86MovingTestBuilder
    {
        [MenuItem("Nihongo Ride/Open AE86 moving test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if(prefab==null){Debug.LogError("Create AE86 physics chassis first.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string path="Assets/FirstRide/AE86MovingTest.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)
            {EditorSceneManager.OpenScene(path);return;}
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position=new Vector3(0,-.15f,100);
            ground.transform.localScale=new Vector3(20,.3f,240);
            var car=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            car.transform.position=new Vector3(0,.08f,0);
            var drive=car.AddComponent<AE86DriveController>();
            new GameObject("Moving validation").AddComponent<AE86MovingProbe>().SetTarget(drive);
            var camera=new GameObject("Test camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.transform.position=new Vector3(12,9,-12);
            camera.transform.LookAt(new Vector3(0,0,25));
            camera.farClipPlane=300;
            var light=new GameObject("Sun").AddComponent<Light>();
            light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(40,-35,0);
            RenderSettings.fog=false;
            EditorSceneManager.SaveScene(scene,path);
            Debug.Log("AE86 moving test ready. Press Play; allow 20 simulation seconds.");
        }
    }
}
