using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using NihongoRide.Runtime;

namespace NihongoRide.Editor
{
    public static class FirstRideBootstrap
    {
        const string Root = "Assets/FirstRide";
        [MenuItem("Nihongo Ride/Create technical baseline")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "FirstRide");
            string pipelinePath = Root + "/Pipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Root + "/Renderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            string scenePath = Root + "/TechnicalBaseline.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                Debug.Log("Baseline already exists; not overwriting.");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Menu Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(8, 3, -12);
            camera.transform.LookAt(new Vector3(0, 1, 0));
            camera.farClipPlane = 850;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.gameObject.AddComponent<AudioListener>();
            var sun = new GameObject("Dawn Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit shader missing");
            var road = new Material(shader);
            road.SetColor("_BaseColor", new Color(.22f,.22f,.22f));
            AssetDatabase.CreateAsset(road, Root + "/TechnicalAsphalt.mat");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Technical ground — not final road";
            ground.transform.position = new Vector3(0,-.15f,0);
            ground.transform.localScale = new Vector3(12,.3f,100);
            ground.GetComponent<Renderer>().sharedMaterial = road;
            var atmosphere = new GameObject("Dynamic Dawn").AddComponent<DawnEnvironment>();
            var settings = new SerializedObject(atmosphere);
            settings.FindProperty("sun").objectReferenceValue = sun;
            settings.FindProperty("asphalt").objectReferenceValue = road;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Technical baseline created. Not visual acceptance.");
        }
    }
}
