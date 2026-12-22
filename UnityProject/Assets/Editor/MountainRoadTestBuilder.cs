using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;
namespace NihongoRide.Editor
{
    public static class MountainRoadTestBuilder
    {
        [MenuItem("Nihongo Ride/Open mountain road geometry test")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
            if (asphalt == null) { Debug.LogError("Technical asphalt material missing."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string path = "Assets/FirstRide/MountainRoadGeometryTest.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                EditorSceneManager.OpenScene(path);
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Mountain road geometry").AddComponent<MountainRoadProbe>().SetMaterial(asphalt);
                var camera = new GameObject("Diagnostic camera").AddComponent<Camera>();
                camera.tag = "MainCamera"; camera.farClipPlane = 1000;
                camera.transform.position = new Vector3(0,220,95);
                camera.transform.LookAt(new Vector3(0,0,220));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.22f,.26f,.30f);
                var light = new GameObject("Diagnostic sun").AddComponent<Light>();
                light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(55,-35,0);
                RenderSettings.fog = false;
                EditorSceneManager.SaveScene(scene,path);
            }
            Debug.Log("Mountain road geometry test ready. Press Play; check Console. This is not the visual acceptance scene.");
        }
    }
}
