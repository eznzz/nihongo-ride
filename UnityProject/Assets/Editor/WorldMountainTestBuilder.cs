using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class WorldMountainTestBuilder
    {
        [MenuItem("Nihongo Ride/Open world mountain terrain test")]
        public static void Open()=>OpenScene(false);
        [MenuItem("Nihongo Ride/Open corrected mountain terrain test")]
        public static void OpenCorrected()=>OpenScene(true);
        static void OpenScene(bool experimental)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            if(material==null){Debug.LogError("Technical asphalt material required.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string path=experimental?"Assets/FirstRide/CorrectedMountainTerrainTest.unity":"Assets/FirstRide/WorldMountainTerrainTest.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)EditorSceneManager.OpenScene(path);
            else
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var probe=new GameObject("Shared mountain terrain validation").AddComponent<WorldMountainProbe>();
                probe.SetTargets(material);if(experimental)probe.EnableExperimentalRelief();
                var camera=new GameObject("Diagnostic camera").AddComponent<Camera>();camera.tag="MainCamera";camera.farClipPlane=125;
                var light=new GameObject("Diagnostic sun").AddComponent<Light>();light.type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(45,-35,0);RenderSettings.ambientLight=Color.gray;RenderSettings.fog=false;
                EditorSceneManager.SaveScene(scene,path);
            }
            Debug.Log("World mountain terrain test ready. Press Play; wait until all 25 tiles and road support checks complete. Technical probe, not the visual acceptance scene.");
        }
    }
}
