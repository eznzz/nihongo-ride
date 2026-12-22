using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NihongoRide.Core;
using NihongoRide.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NihongoRide.Editor
{
    // One import profile; the resulting runtime rig is independent of model-specific names.
    public static class AE86PrefabBuilder
    {
        private const string SourceName = "1983_toyota_sprinter_trueno_gt-apex_ae86";
        private const string SourcePath = "Assets/Vehicles/AE86/" + SourceName + ".glb";
        private const string PrefabFolder = "Assets/Vehicles/AE86/Prefabs";
        private const string PrefabPath = PrefabFolder + "/AE86.prefab";
        private const string Menu = "Nihongo Ride/Create calibrated AE86 prefab";

        private sealed class WheelImport
        {
            public readonly CalibratedVehicle.WheelRole Role;
            public readonly string Tire, Hub, Disc, BrakeA, BrakeB;
            public WheelImport(CalibratedVehicle.WheelRole role, string tire,
                string hub, string disc, string brakeA, string brakeB)
            {
                Role = role; Tire = tire; Hub = hub; Disc = disc;
                BrakeA = brakeA; BrakeB = brakeB;
            }
        }

        // From the audited geometry: source -X is front, source -Z is left.
        // Brake name prefixes do not identify their wheel; use the full node names.
        private static readonly WheelImport[] Imports =
        {
            new WheelImport(CalibratedVehicle.WheelRole.FrontLeft, "Cylinder_27",
                "SM_Hub_L_0000_Morph001_W_F.007_21", "SM_Disk_R_0000_Morph000_BD_HR_F.007_25",
                "SM_Brake_FR_0000_Morph000_BD_HR_F.007_26", "SM_Brake_RL_0000_Morph004_HR_F.007_24"),
            new WheelImport(CalibratedVehicle.WheelRole.FrontRight, "Cylinder.002_9",
                "SM_Hub_L_0000_Morph001_W_F.001_5", "SM_Disk_R_0000_Morph000_BD_HR_F.001_7",
                "SM_Brake_FR_0000_Morph000_BD_HR_F.001_8", "SM_Brake_RL_0000_Morph004_HR_F.001_6"),
            new WheelImport(CalibratedVehicle.WheelRole.RearLeft, "Cylinder.001_10",
                "SM_Hub_L_0000_Morph001_W_F.000_14", "SM_Disk_R_0000_Morph000_BD_HR_F.000_12",
                "SM_Brake_FR_0000_Morph000_BD_HR_F.000_11", "SM_Brake_RL_0000_Morph004_HR_F.000_13"),
            new WheelImport(CalibratedVehicle.WheelRole.RearRight, "Cylinder.003_0",
                "SM_Hub_L_0000_Morph001_W_F.002_4", "SM_Disk_R_0000_Morph000_BD_HR_F.002_2",
                "SM_Brake_FR_0000_Morph000_BD_HR_F.002_1", "SM_Brake_RL_0000_Morph004_HR_F.002_3")
        };

        [MenuItem(Menu)]
        public static void Build()
        {
            Scene preview = default;
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play mode first.");
                var selected = Selection.activeGameObject;
                Require(selected != null && selected.scene.IsValid() && !EditorUtility.IsPersistent(selected),
                    "Select the original AE86 instance in Hierarchy.");
                Require(selected.name == SourceName, "Select the audited AE86 root, not a child or generated rig.");
                Require(Quaternion.Angle(selected.transform.rotation, Quaternion.Euler(-90, 0, 0)) < 0.1f &&
                        (selected.transform.lossyScale - Vector3.one).sqrMagnitude < 0.000001f,
                    "The selected source orientation or scale differs from the audit. Re-audit before building.");
                Require(AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath) != null,
                    "Import the AE86 GLB at " + SourcePath + " first.");
                Require(!File.Exists(Path.GetFullPath(PrefabPath)) &&
                        AssetDatabase.LoadMainAssetAtPath(PrefabPath) == null,
                    "AE86.prefab already exists; it will not be overwritten.");

                // Work in a disposable preview scene, not the current gameplay hierarchy.
                preview = EditorSceneManager.NewPreviewScene();
                var rig = new GameObject("AE86");
                SceneManager.MoveGameObjectToScene(rig, preview);
                var body = Object.Instantiate(selected, rig.transform, false);
                if (PrefabUtility.GetOutermostPrefabInstanceRoot(body) == body)
                    PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                body.name = "Body";
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(-90, 0, 0);
                body.transform.localScale = Vector3.one;

                var container = body.transform.Find("root/GLTF_SceneRootNode");
                Require(container != null, "Imported node hierarchy differs from the audit.");
                var renderers = body.GetComponentsInChildren<Renderer>(true);
                Require(renderers.Length == 46, "Expected 46 audited renderers, got " + renderers.Length);
                var extents = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) extents.Encapsulate(renderers[i].bounds);
                Near(extents.size.x, 1.8300, 0.01, "Body overall width");
                Near(extents.size.y, 1.3678, 0.01, "Body overall height");
                Near(extents.size.z, 4.2276, 0.01, "Body overall length");
                var samples = new WheelGeometrySample[4];
                var groups = new Transform[4][];
                var used = new HashSet<Transform>();
                for (int i = 0; i < Imports.Length; i++)
                {
                    var p = Imports[i];
                    groups[i] = new[]
                    {
                        UniqueChild(container, p.Tire), UniqueChild(container, p.Hub),
                        UniqueChild(container, p.Disc), UniqueChild(container, p.BrakeA),
                        UniqueChild(container, p.BrakeB)
                    };
                    foreach (var group in groups[i])
                    {
                        Require(used.Add(group), "Duplicate wheel group: " + group.name);
                        var meshRenderer = SingleMesh(group);
                        Require(meshRenderer.enabled && meshRenderer.gameObject.activeInHierarchy,
                            "Invisible wheel mesh: " + group.name);
                    }
                    var bounds = SingleMesh(groups[i][0]).bounds;
                    Near(bounds.size.x, 0.2130, 0.005, p.Role + " tyre width");
                    Near(bounds.size.y, 0.6330, 0.005, p.Role + " tyre diameter Y");
                    Near(bounds.size.z, 0.6330, 0.005, p.Role + " tyre diameter Z");
                    var radius = (bounds.size.y + bounds.size.z) * 0.25f;
                    samples[i] = new WheelGeometrySample(bounds.center.x, bounds.center.y,
                        bounds.center.z, radius, bounds.size.x);
                    // Hub and disc must actually belong to this axle station.
                    for (int j = 1; j <= 2; j++)
                    {
                        var center = SingleMesh(groups[i][j]).bounds.center;
                        Near(center.y, bounds.center.y, 0.005, groups[i][j].name + " centre Y");
                        Near(center.z, bounds.center.z, 0.005, groups[i][j].name + " centre Z");
                        Require(Math.Abs(center.x - bounds.center.x) < 0.15f,
                            "Hub/disc is too far from its tyre: " + groups[i][j].name);
                    }
                    for (int j = 3; j <= 4; j++)
                        Require((SingleMesh(groups[i][j]).bounds.center - bounds.center).magnitude < 0.25f,
                            "Brake is too far from its tyre: " + groups[i][j].name);
                }

                var calibration = VehicleGeometryCalibration.Measure(samples[0], samples[1], samples[2], samples[3]);
                Near(calibration.Wheelbase, 2.4094, 0.005, "Wheelbase");
                Near(calibration.FrontTrack, 1.3760, 0.005, "Front track");
                Near(calibration.RearTrack, 1.3760, 0.005, "Rear track");
                body.transform.localPosition = -new Vector3((float)calibration.OriginX,
                    (float)calibration.OriginY, (float)calibration.OriginZ);

                // Reparent only the copy. Track every renderer's geometry transform before and after.
                var matrices = new Matrix4x4[renderers.Length];
                for (int i = 0; i < matrices.Length; i++)
                {
                    var filter = renderers[i].GetComponent<MeshFilter>();
                    Require(filter != null && filter.sharedMesh != null &&
                        EditorUtility.IsPersistent(filter.sharedMesh),
                        "Mesh must be a persistent imported asset: " + renderers[i].name);
                    foreach (var material in renderers[i].sharedMaterials)
                        Require(material == null || EditorUtility.IsPersistent(material),
                            "Non-persistent material: " + renderers[i].name);
                    matrices[i] = renderers[i].localToWorldMatrix;
                }
                var wheelsRoot = NewNode("Wheels", rig.transform);
                var bindings = new CalibratedVehicle.Wheel[4];
                var report = new StringBuilder("AE86 geometry calibration (metres)\n");
                report.AppendLine("Root: axle midpoint on contact plane; X right, Y up, Z forward.");
                report.AppendLine("Wheelbase: " + Format(calibration.Wheelbase));
                report.AppendLine("Front track: " + Format(calibration.FrontTrack));
                report.AppendLine("Rear track: " + Format(calibration.RearTrack));
                for (int i = 0; i < Imports.Length; i++)
                {
                    var steer = NewNode(Imports[i].Role.ToString(), wheelsRoot);
                    // Pivots use root axes: steer about local Y and roll about local X.
                    steer.localPosition = SingleMesh(groups[i][0]).bounds.center;
                    var spin = NewNode("Spin", steer);
                    for (int j = 0; j < groups[i].Length; j++)
                        groups[i][j].SetParent(j < 3 ? spin : steer, true);
                    var tyre = SingleMesh(groups[i][0]).bounds;
                    Near(tyre.min.y, 0, 0.005, Imports[i].Role + " contact height");
                    Require((tyre.center - steer.position).magnitude < 0.002f,
                        "Tyre centre shifted while parenting: " + Imports[i].Role);
                    bindings[i] = new CalibratedVehicle.Wheel(Imports[i].Role, steer, spin,
                        (float)samples[i].Radius, (float)samples[i].Width);
                    report.AppendLine(Imports[i].Role + ": centre " + steer.localPosition.ToString("F4") +
                        "; radius " + Format(samples[i].Radius) + "; width " + Format(samples[i].Width));
                }

                for (int i = 0; i < matrices.Length; i++)
                    Require(SameMatrix(matrices[i], renderers[i].localToWorldMatrix),
                        "Geometry changed during reparenting: " + renderers[i].name);
                Require(rig.GetComponentsInChildren<Renderer>(true).Length == renderers.Length,
                    "Renderer count changed during reparenting.");

                var vehicle = rig.AddComponent<CalibratedVehicle>();
                vehicle.SetCalibration(body.transform, bindings, (float)calibration.Wheelbase,
                    (float)calibration.FrontTrack, (float)calibration.RearTrack);
                report.AppendLine("PASS: wheel roles, axle alignment, tyre dimensions, contact plane, renderer transforms.");
                report.AppendLine("46 renderers preserved. Physics, mass, LOD and driving not calibrated.");

                // Do not change the original source or replace an existing prefab.
                if (!AssetDatabase.IsValidFolder(PrefabFolder))
                    Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/Vehicles/AE86", "Prefabs")),
                        "Could not create prefab folder.");
                var prefab = PrefabUtility.SaveAsPrefabAsset(rig, PrefabPath, out var saved);
                Require(saved && prefab != null, "Prefab save failed.");
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log("AE86 CALIBRATION PASSED: " + PrefabPath + "\n" + report, prefab);
                try
                {
                    var reportPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                        "../../local-reports/vehicle-calibration.txt"));
                    Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                    File.WriteAllText(reportPath, report.ToString());
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Prefab saved; could not write calibration report: " + e.Message);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("AE86 calibration stopped: " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static Transform UniqueChild(Transform parent, string name)
        {
            Transform result = null;
            foreach (Transform child in parent)
                if (child.name == name)
                {
                    Require(result == null, "Ambiguous GLB node: " + name);
                    result = child;
                }
            Require(result != null, "Missing GLB node: " + name);
            return result;
        }

        private static MeshRenderer SingleMesh(Transform group)
        {
            var meshes = group.GetComponentsInChildren<MeshRenderer>(true);
            Require(meshes.Length == 1, "Expected one mesh renderer in " + group.name);
            return meshes[0];
        }

        private static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name).transform;
            // Keep new objects in the same scene even when it is a preview scene.
            SceneManager.MoveGameObjectToScene(node.gameObject, parent.gameObject.scene);
            node.SetParent(parent, false);
            return node;
        }

        private static bool SameMatrix(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++)
                if (!(Mathf.Abs(a[i] - b[i]) <= 0.001f)) return false;
            return true;
        }

        private static string Format(double value) => value.ToString("F4", CultureInfo.InvariantCulture);
        private static void Near(double actual, double expected, double tolerance, string label)
            => Require(Math.Abs(actual - expected) <= tolerance,
                label + ": expected " + Format(expected) + ", got " + Format(actual));
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
