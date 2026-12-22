using System;
using System.IO;
using NihongoRide.Core;
using NihongoRide.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NihongoRide.Editor
{
    public static class AE86ChassisBuilder
    {
        private const string VisualPath = "Assets/Vehicles/AE86/Prefabs/AE86.prefab";
        private const string ChassisPath = "Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab";
        private const string ProbePath = "Assets/FirstRide/AE86ChassisTest.unity";

        [MenuItem("Nihongo Ride/Create AE86 physics chassis")]
        public static void Build()
        {
            Scene preview = default;
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play mode first.");
                var visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
                Require(visualPrefab != null, "Run Create calibrated AE86 prefab first.");
                Require(AssetDatabase.LoadMainAssetAtPath(ChassisPath) == null &&
                        !File.Exists(Path.Combine(Application.dataPath, "Vehicles/AE86/Prefabs/AE86-Physics.prefab")),
                    "AE86-Physics.prefab already exists; it will not be overwritten.");

                preview = EditorSceneManager.NewPreviewScene();
                var root = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, preview);
                Require(root != null, "Could not instantiate calibrated prefab.");
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = "AE86-Physics";
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Require((root.transform.localScale - Vector3.one).sqrMagnitude < 0.000001f,
                    "Calibrated rig must have unit scale.");
                var visual = root.GetComponent<CalibratedVehicle>();
                Require(visual != null && visual.WheelCount == 4, "Expected calibrated four-wheel rig.");
                Require(root.GetComponentsInChildren<Collider>(true).Length == 0 &&
                        root.GetComponentsInChildren<Rigidbody>(true).Length == 0,
                    "The visual prefab already contains physics; refusing to attach a second chassis.");

                var tuning = VehicleChassisTuning.AE86(visual.WheelbaseMetres);
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = (float)tuning.MassKg;
                rb.centerOfMass = new Vector3(0, (float)tuning.CenterOfMassHeight, (float)tuning.CenterOfMassZ);
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.angularDamping = .15f;
                rb.linearDamping = 0f;
                rb.useGravity = true;
                var physics = NewChild("Physics", root.transform);
                // Provisional simple body hull; do not generate heavy mesh colliders.
                AddBox(physics, "Lower body", new Vector3(0, .665f, -.055f),
                    new Vector3(1.55f, .75f, 3.98f));
                AddBox(physics, "Cabin", new Vector3(0, 1.05f, -.18f),
                    new Vector3(1.35f, .45f, 1.8f));

                var wheelColliders = new WheelCollider[4];
                for (int i = 0; i < 4; i++)
                {
                    var wheel = visual.GetWheel(i);
                    Require(wheel != null && wheel.Role == (CalibratedVehicle.WheelRole)i &&
                        wheel.SteeringPivot != null && wheel.SpinPivot != null &&
                        wheel.RadiusMetres > .1f && wheel.WidthMetres > .05f,
                        "Unexpected calibrated wheel binding at index " + i);
                    bool front = i < 2;
                    var axleTuning = front ? tuning.Front : tuning.Rear;
                    var position = root.transform.InverseTransformPoint(wheel.SteeringPivot.position);
                    Require(Mathf.Abs(position.y - wheel.RadiusMetres) < .01f,
                        "Calibrated tyre contact height is invalid: " + wheel.Role);
                    // WheelCollider's visual midpoint is half its suspension travel below centre.
                    // Measured settled height is checked in the local probe rather than assumed.
                    var mount = NewChild(wheel.Role.ToString() + " Collider", physics);
                    mount.localPosition = position + Vector3.up * (float)(tuning.Travel * .5);
                    var wc = mount.gameObject.AddComponent<WheelCollider>();
                    wc.radius = wheel.RadiusMetres;
                    wc.mass = 18f;
                    wc.suspensionDistance = (float)tuning.Travel;
                    wc.suspensionSpring = new JointSpring
                    {
                        spring = (float)axleTuning.SpringRate,
                        damper = (float)axleTuning.DamperRate,
                        targetPosition = (float)tuning.SpringTarget
                    };
                    wc.forceAppPointDistance = .25f;
                    wc.wheelDampingRate = .25f;
                    wc.motorTorque = 0f;
                    wc.brakeTorque = 1500f;
                    wheelColliders[i] = wc;
                }
                var chassis = root.AddComponent<VehicleChassis>();
                chassis.SetBindings(wheelColliders, (float)tuning.FrontWeightFraction);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChassisPath, out var saved);
                Require(saved && prefab != null, "Chassis prefab save failed.");
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log("AE86 CHASSIS CREATED: " + ChassisPath +
                    "\nNext: Nihongo Ride > Open AE86 chassis test, then Play. Geometry is not physical validation.", prefab);
            }
            catch (Exception e)
            {
                Debug.LogError("AE86 chassis build stopped: " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [MenuItem("Nihongo Ride/Open AE86 chassis test")]
        public static void OpenProbe()
        {
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play mode first.");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChassisPath);
                Require(prefab != null, "Create the AE86 physics chassis first.");
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProbePath) != null)
                {
                    EditorSceneManager.OpenScene(ProbePath, OpenSceneMode.Single);
                    return;
                }
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.name = "Flat test ground (not final road)";
                ground.transform.position = new Vector3(0, -.15f, 0);
                ground.transform.localScale = new Vector3(20, .3f, 20);
                var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRide/TechnicalAsphalt.mat");
                if (material != null) ground.GetComponent<Renderer>().sharedMaterial = material;

                var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                car.transform.position = new Vector3(0, .08f, 0);
                var probe = new GameObject("Chassis validation").AddComponent<AE86ChassisProbe>();
                probe.SetTarget(car.GetComponent<VehicleChassis>());
                var camera = new GameObject("Test camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(6, 3, 5);
                camera.transform.LookAt(new Vector3(0,.65f,0));
                var light = new GameObject("Test light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(38,-35,0);
                light.shadows = LightShadows.Soft;
                RenderSettings.fog = false;
                RenderSettings.ambientLight = Color.gray;
                Require(EditorSceneManager.SaveScene(scene, ProbePath), "Could not save local test scene.");
                Debug.Log("AE86 chassis test ready. Press Play; allow up to 24 simulation seconds for the A/B/A substep diagnostic. "
                    + "This is a technical probe, not the visual acceptance scene.");
            }
            catch (Exception e) { Debug.LogError("Cannot open chassis test: " + e.Message); }
        }

        private static Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            SceneManager.MoveGameObjectToScene(child.gameObject, parent.gameObject.scene);
            child.SetParent(parent, false);
            return child;
        }

        private static void AddBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var node = NewChild(name, parent);
            node.localPosition = center;
            node.gameObject.AddComponent<BoxCollider>().size = size;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
