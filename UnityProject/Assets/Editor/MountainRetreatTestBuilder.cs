using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class MountainRetreatTestBuilder
    {
        [MenuItem("Nihongo Ride/Open mountain retreat test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if(material==null||prefab==null){Debug.LogError("Create AE86 physics chassis first; technical asphalt material also required.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string path="Assets/FirstRide/MountainRetreatTest.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)EditorSceneManager.OpenScene(path);
            else
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Mountain retreat validation").AddComponent<MountainRetreatProbe>().SetTargets(material,prefab);
                var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();
                camera.tag="MainCamera";camera.farClipPlane=350;
                var light=new GameObject("Diagnostic sun").AddComponent<Light>();
                light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(45,-35,0);
                RenderSettings.ambientLight=Color.gray;RenderSettings.fog=false;
                EditorSceneManager.SaveScene(scene,path);
            }
            Debug.Log("Mountain retreat test ready. Press Play; allow up to 45 simulation seconds. Scripted technical probe, not the visual acceptance scene.");
        }
    }
}
