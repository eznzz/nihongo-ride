using System.Globalization;
using System.Text;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Isolated flat-ground A/B/A diagnostic; no settings are saved to the prefab.
    public sealed class AE86ChassisProbe : MonoBehaviour
    {
        [SerializeField] private VehicleChassis target;
        private Vector3 startPosition;
        private BoxCollider[] bodyColliders;
        private int phase, samples;
        private float elapsed, stable, sumRootY;
        private bool finished, singleStep;
        private readonly float[] frameLoads = new float[4];
        private readonly float[] sumLoads = new float[4];
        private readonly float[] phaseLoad = new float[3];
        private readonly float[] phaseRootY = new float[3];
        private readonly float[] phaseFrontFraction = new float[3];
        private readonly StringBuilder report = new StringBuilder("AE86 flat-ground substep diagnostic (A/B/A)\n");
        private static readonly string[] Names = { "A: 5 substeps", "B: 1 substep", "A2: 5 substeps restored" };

#if UNITY_EDITOR
        public void SetTarget(VehicleChassis chassis) => target = chassis;
#endif

        private void Start()
        {
            if (target == null || !target.isActiveAndEnabled || target.Body == null ||
                target.WheelCount != 4 || target.Body.isKinematic ||
                target.Body.constraints != RigidbodyConstraints.None ||
                !target.Body.useGravity || Physics.gravity.y >= 0)
            {
                Finish(false, "Missing or non-dynamic chassis bindings.");
                return;
            }
            startPosition = target.Body.position;
            bodyColliders = target.GetComponentsInChildren<BoxCollider>(true);
            if (bodyColliders.Length == 0)
            {
                Finish(false, "Missing body colliders.");
                return;
            }
            target.ConfigureSubsteps();
            float sprung = 0f;
            for (int i = 0; i < 4; i++) sprung += target.GetWheelCollider(i).sprungMass;
            report.AppendLine("Rigidbody mass kg: " + F(target.Body.mass) + "; total sprung mass kg: " + F(sprung));
            if (Mathf.Abs(sprung - target.Body.mass) > target.Body.mass * .01f)
                Finish(false, "Sprung mass does not match Rigidbody mass.");
        }

        private void FixedUpdate()
        {
            if (finished) return;
            elapsed += Time.fixedDeltaTime;
            var rb = target.Body;
            rb.WakeUp();
            var movement = rb.position - startPosition;
            movement.y = 0;
            float weight = rb.mass * Physics.gravity.magnitude;
            float load = 0, clearance = float.PositiveInfinity;
            int grounded = 0;
            bool heightOk = true;
            foreach (var box in bodyColliders)
                if (box.enabled && box.gameObject.activeInHierarchy)
                    clearance = Mathf.Min(clearance, box.bounds.min.y);
            for (int i = 0; i < 4; i++)
            {
                var wheel = target.GetWheelCollider(i);
                bool touching = wheel.GetGroundHit(out var hit);
                wheel.GetWorldPose(out var center, out _);
                frameLoads[i] = touching ? hit.force : 0f;
                if (touching)
                {
                    grounded++;
                    load += hit.force;
                }
                if (Mathf.Abs(center.y-wheel.radius) > .04f ||
                    (touching && (Mathf.Abs(hit.point.y) > .005f || Vector3.Dot(hit.normal, Vector3.up) < .99f)))
                    heightOk = false;
            }
            // Do not assume WheelHit.force measures the average force over multiple substeps.
            // Instead require sustained equilibrium without body/ground contact first.
            bool acceptable = grounded == 4 && heightOk && target.Parked &&
                clearance > .05f && !float.IsInfinity(clearance) &&
                rb.linearVelocity.magnitude < .05f && rb.angularVelocity.magnitude < .06f &&
                Vector3.Dot(rb.rotation * Vector3.up, Vector3.up) > .995f &&
                Mathf.Abs(rb.position.y) < .15f && movement.magnitude < .10f &&
                load > 0 && !float.IsInfinity(load);
            if (acceptable && elapsed > 1.5f)
            {
                stable += Time.fixedDeltaTime;
                samples++;
                sumRootY += rb.position.y;
                for (int i = 0; i < 4; i++) sumLoads[i] += frameLoads[i];
            }
            else ResetWindow();

            if (stable < .75f)
            {
                if (elapsed < 8f) return;
                report.AppendLine(Names[phase] + ": settled window not reached; grounded " + grounded +
                    "/4; speed " + F(rb.linearVelocity.magnitude) + "; root Y " + F(rb.position.y) +
                    "; body clearance " + F(clearance) + "; reported load " + F(load));
                Finish(false, "Stationary equilibrium check failed.");
                return;
            }

            float total = 0f;
            report.AppendLine("\n" + Names[phase] + " — averaged over " + samples + " fixed steps:");
            for (int i = 0; i < 4; i++)
            {
                float average = sumLoads[i]/samples;
                total += average;
                report.AppendLine(target.GetWheelCollider(i).name + ": " + F(average) + " N");
            }
            phaseLoad[phase] = total;
            phaseRootY[phase] = sumRootY/samples;
            phaseFrontFraction[phase] = (sumLoads[0]+sumLoads[1])/samples/total;
            report.AppendLine("Reported load N: " + F(total) + " / expected " + F(weight) +
                "; ratio " + F(total/weight));
            report.AppendLine("Mean root Y: " + F(phaseRootY[phase]) +
                "; front load fraction: " + F(phaseFrontFraction[phase]) +
                "; body ground clearance: " + F(clearance) + "; drift: " + F(movement.magnitude));

            if (phase == 2)
            {
                float expectedFront = (target.GetWheelCollider(0).sprungMass +
                    target.GetWheelCollider(1).sprungMass)/rb.mass;
                bool oneStepMatches = Mathf.Abs(phaseLoad[1]-weight) <= .05f*weight &&
                    Mathf.Abs(phaseFrontFraction[1]-expectedFront) <= .03f;
                bool restored = Mathf.Abs(phaseLoad[2]-phaseLoad[0]) <= .05f*weight &&
                    Mathf.Abs(phaseRootY[2]-phaseRootY[0]) <= .02f;
                if (oneStepMatches && restored)
                    Finish(true, "Single-step force balance and repeatable production-mode equilibrium confirmed.");
                else
                    Finish(false, "Inconclusive force balance: single-step match=" + oneStepMatches +
                        "; production repeatability=" + restored + ". Do not retune mass from WheelHit.force alone.");
                return;
            }

            phase++;
            elapsed = 0;
            ResetWindow();
            singleStep = phase == 1;
            target.ConfigureSubsteps(singleStep);
        }

        private void ResetWindow()
        {
            stable = sumRootY = 0;
            samples = 0;
            for (int i = 0; i < 4; i++) sumLoads[i] = 0;
        }

        private void OnDisable()
        {
            if (singleStep && target != null && target.isActiveAndEnabled)
                target.ConfigureSubsteps();
            singleStep = false;
        }

        private void Finish(bool pass, string detail)
        {
            if (singleStep && target != null && target.isActiveAndEnabled)
                target.ConfigureSubsteps();
            singleStep = false;
            finished = true;
            string result = (pass ? "AE86 SUBSTEP DIAGNOSTIC PASSED" : "AE86 SUBSTEP DIAGNOSTIC INCONCLUSIVE") +
                "\n" + detail + "\n" + report;
            if (pass) Debug.Log(result, target);
            else Debug.LogWarning(result, target);
#if UNITY_EDITOR
            try
            {
                var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                    "../../local-reports/ae86-substep-diagnostic.txt"));
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                System.IO.File.WriteAllText(path, result);
            }
            catch (System.Exception e) { Debug.LogWarning("Cannot write substep diagnostic report: " + e.Message); }
#endif
        }

        private static string F(float value) => value.ToString("F4", CultureInfo.InvariantCulture);
    }
}
