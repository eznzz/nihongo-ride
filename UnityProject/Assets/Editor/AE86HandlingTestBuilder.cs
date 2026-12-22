using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class AE86HandlingTestBuilder
    {
        [MenuItem("Nihongo Ride/Open AE86 handling test")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab");
            if (prefab == null)
            {
                Debug.LogError("Create AE86 physics chassis first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string folder = "Assets/FirstRide";
            const string path = folder + "/AE86HandlingTest.unity";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "FirstRide");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                EditorSceneManager.OpenScene(path);
                Debug.Log("AE86 handling test ready. Press Play; allow up to 60 simulation seconds.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Flat handling test surface";
            ground.transform.position = new Vector3(0, -.15f, 275);
            ground.transform.localScale = new Vector3(180, .3f, 620);

            var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            car.transform.SetPositionAndRotation(new Vector3(0, .08f, 0), Quaternion.identity);
            var drive = car.GetComponent<AE86DriveController>();
            if (drive == null) drive = car.AddComponent<AE86DriveController>();

            var camera = new GameObject("Diagnostic chase camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(3, 5, -9);
            camera.transform.LookAt(new Vector3(0, 1, 3));
            camera.farClipPlane = 700;
            var light = new GameObject("Test light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(40, -35, 0);
            RenderSettings.fog = false;

            new GameObject("Handling validation").AddComponent<AE86HandlingProbe>().SetTargets(drive, camera);
            if (EditorSceneManager.SaveScene(scene, path))
                Debug.Log("AE86 handling test ready. Press Play; allow up to 60 simulation seconds. Technical probe only.");
        }
    }
}
