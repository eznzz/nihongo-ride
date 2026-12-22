using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class VariableTurnoutTestBuilder
    {
        [MenuItem("Nihongo Ride/Open variable turnout test")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if(material==null||prefab==null){Debug.LogError("Technical asphalt and local AE86 physics prefab required.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string path="Assets/FirstRide/VariableTurnoutTest.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)EditorSceneManager.OpenScene(path);
            else
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Variable turnout validation").AddComponent<VariableTurnoutProbe>().SetTargets(material,prefab);
                var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();camera.tag="MainCamera";camera.farClipPlane=400;
                var light=new GameObject("Diagnostic sun").AddComponent<Light>();light.type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(45,-35,0);RenderSettings.ambientLight=Color.gray;RenderSettings.fog=false;
                EditorSceneManager.SaveScene(scene,path);
            }
            Debug.Log("Variable turnout test ready. Press Play; allow up to 8 simulation seconds after geometry build. Technical probe, not the visual acceptance scene.");
        }
    }
}
