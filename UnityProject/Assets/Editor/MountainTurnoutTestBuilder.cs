using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class MountainTurnoutTestBuilder
    {
        [MenuItem("Nihongo Ride/Open mountain turnout test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var asphalt=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if(asphalt==null||prefab==null){Debug.LogError("Create AE86 physics chassis first; technical asphalt material also required.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string path="Assets/FirstRide/MountainTurnoutTest.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)EditorSceneManager.OpenScene(path);
            else
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Turnout validation").AddComponent<MountainTurnoutProbe>().SetTargets(asphalt,prefab);
                var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();
                camera.tag="MainCamera";camera.farClipPlane=500;
                camera.transform.position=new Vector3(-12,4,32);
                camera.transform.LookAt(new Vector3(-4.85f,.7f,40));
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.22f,.26f,.30f);
                var light=new GameObject("Diagnostic sun").AddComponent<Light>();
                light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(45,-35,0);
                light.shadows=LightShadows.Soft;RenderSettings.ambientLight=Color.gray;RenderSettings.fog=false;
                EditorSceneManager.SaveScene(scene,path);
            }
            Debug.Log("Mountain turnout test ready. Press Play; allow up to 8 simulation seconds. Not the visual acceptance scene.");
        }
    }
}
