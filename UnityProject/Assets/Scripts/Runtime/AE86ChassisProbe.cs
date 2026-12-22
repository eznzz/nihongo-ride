using System.Globalization;
using System.Text;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Only the isolated generated test scene contains this component.
    public sealed class AE86ChassisProbe : MonoBehaviour
    {
        [SerializeField] private VehicleChassis target;
        private Vector3 startPosition;
        private float elapsed, stable;
        private bool finished;

#if UNITY_EDITOR
        public void SetTarget(VehicleChassis chassis) => target = chassis;
#endif

        private void Start()
        {
            if (target == null || !target.isActiveAndEnabled || target.Body == null || target.WheelCount != 4)
            {
                finished = true;
                Debug.LogError("AE86 CHASSIS TEST FAILED: missing chassis bindings.");
                return;
            }
            startPosition = target.Body.position;
        }

        private void FixedUpdate()
        {
            if (finished) return;
            elapsed += Time.fixedDeltaTime;
            var rb = target.Body;
            rb.WakeUp(); // keep contact measurements active during this short diagnostic
            var movement = rb.position - startPosition;
            movement.y = 0;
            float weight = rb.mass * Physics.gravity.magnitude;
            float load = 0;
            int grounded = 0;
            bool heightOk = true;
            for (int i = 0; i < 4; i++)
            {
                var wheel = target.GetWheelCollider(i);
                bool touching = wheel.GetGroundHit(out var hit);
                wheel.GetWorldPose(out var center, out _);
                if (touching)
                {
                    grounded++;
                    load += hit.force;
                }
                if (Mathf.Abs(center.y-wheel.radius) > .04f) heightOk = false;
            }
            bool acceptable = grounded == 4 && heightOk && target.Parked &&
                rb.linearVelocity.magnitude < .1f && rb.angularVelocity.magnitude < .12f &&
                Vector3.Dot(rb.rotation * Vector3.up, Vector3.up) > .995f &&
                Mathf.Abs(rb.position.y) < .15f && movement.magnitude < .10f &&
                Mathf.Abs(load-weight) < weight*.35f;
            stable = acceptable && elapsed > 1.5f ? stable + Time.fixedDeltaTime : 0f;
            if (stable < .5f && elapsed < 8f) return;
            finished = true;
            var data = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                var wheel = target.GetWheelCollider(i);
                bool touching = wheel.GetGroundHit(out var hit);
                wheel.GetWorldPose(out var center, out _);
                data.AppendLine(wheel.name + ": grounded=" + touching +
                    ", centre Y=" + F(center.y) + ", load N=" + F(touching ? hit.force : 0));
            }
            string result = stable >= .5f ? "AE86 CHASSIS TEST PASSED" : "AE86 CHASSIS TEST FAILED";
            var report = result + "\nGrounded wheels: " + grounded + "/4" +
                "\nTotal contact load N: " + F(load) + " (expected approximately " + F(weight) + ")" +
                "\nRoot Y: " + F(rb.position.y) + ", horizontal drift: " + F(movement.magnitude) +
                "\nSpeed: " + F(rb.linearVelocity.magnitude) + " m/s; angular speed: " +
                F(rb.angularVelocity.magnitude) + " rad/s; up dot: " +
                F(Vector3.Dot(rb.rotation*Vector3.up, Vector3.up)) + "\n" + data;
            if (stable >= .5f) Debug.Log(report, target);
            else Debug.LogError(report, target);
#if UNITY_EDITOR
            try
            {
                var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                    "../../local-reports/ae86-chassis-test.txt"));
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                System.IO.File.WriteAllText(path, report);
            }
            catch (System.Exception e) { Debug.LogWarning("Cannot write chassis test report: " + e.Message); }
#endif
        }

        private static string F(float value) => value.ToString("F4", CultureInfo.InvariantCulture);
    }
}
