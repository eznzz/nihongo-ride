using System.Text;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Diagnostic only. Exercises the same controller and WheelColliders as the moving test.
    [DefaultExecutionOrder(100)]
    public sealed class AE86HandlingProbe : MonoBehaviour
    {
        private enum Phase { Settle, Accelerate, Slow, Left, Straighten, Right, Brake, Parked }
        [SerializeField] private AE86DriveController drive;
        [SerializeField] private Camera followCamera;
        private VehicleChassis chassis;
        private Phase phase;
        private bool finished;
        private float time, phaseTime, nextSample, peakSpeed, stopHold, shiftHold;
        private float leftYaw, rightYaw, straightDrift, straightYaw, maxTilt, maxSlipAngle;
        private float minTurnSpeed = float.PositiveInfinity, maxTurnSpeed;
        private float leftSteer, rightSteer, maxRearSteer, maxFrontTorque, parkingDrift;
        private bool parkingVerified;
        private int minContacts = 4, maxGear = 1, previousGear = 1, upshifts, accelerationDownshifts;
        private Vector3 origin, initialForward, previousForward, stopPosition;
        private readonly StringBuilder telemetry = new StringBuilder();

#if UNITY_EDITOR
        public void SetTargets(AE86DriveController target, Camera camera)
        {
            drive = target;
            followCamera = camera;
        }
#endif

        private void Start()
        {
            chassis = drive != null ? drive.GetComponent<VehicleChassis>() : null;
            if (chassis == null || !chassis.isActiveAndEnabled || chassis.WheelCount != 4)
            {
                Finish(false, "Missing valid AE86 chassis.");
                return;
            }
            drive.KeyboardInput = false;
            Command(0, 0, 0);
        }

        private void Command(float throttle, float brake, float steer)
        {
            drive.ThrottleCommand = throttle;
            drive.BrakeCommand = brake;
            drive.SteerCommand = steer;
        }

        private void Enter(Phase next)
        {
            phase = next;
            phaseTime = 0;
            nextSample = time;
            telemetry.AppendLine($"--- {next} at {time:F2}s ---");
        }

        private Vector3 Forward() => Vector3.ProjectOnPlane(chassis.transform.forward, Vector3.up).normalized;

        private void ControlTurnSpeed(float speed, float steer)
        {
            // Light power to maintain an approximately 25 km/h cruise; no simultaneous gas/brake.
            float throttle = speed < 25.5f ? Mathf.Clamp01(.12f + (25f-speed)*.12f) : 0f;
            float brake = speed > 27f ? Mathf.Clamp((speed-27f)*.10f, 0f, .35f) : 0f;
            Command(throttle, brake, steer);
        }

        private void FixedUpdate()
        {
            if (finished) return;
            float dt = Time.fixedDeltaTime;
            time += dt;
            phaseTime += dt;
            float speed = drive.SpeedKph;
            Vector3 forward = Forward();
            Vector3 position = chassis.Body.position;
            int contacts = 0;
            for (int i = 0; i < 4; i++)
                if (chassis.GetWheelCollider(i).isGrounded) contacts++;
            if (float.IsNaN(speed) || float.IsInfinity(speed) || forward.sqrMagnitude < .5f ||
                double.IsNaN(drive.Rpm) || double.IsInfinity(drive.Rpm))
            {
                Finish(false, "Non-finite or invalid vehicle state.");
                return;
            }
            if (time > 60 || Mathf.Abs(position.x) > 85 || position.z < -35 || position.z > 580)
            {
                Finish(false, "Timeout or car outside test surface.");
                return;
            }

            if (phase == Phase.Settle)
            {
                if (phaseTime < 2f) return;
                if (contacts != 4 || speed > .5f || !chassis.Parked)
                {
                    Finish(false, "Chassis did not settle on four wheels.");
                    return;
                }
                origin = position;
                initialForward = previousForward = forward;
                drive.BeginDrive();
                if (chassis.Parked)
                {
                    Finish(false, "Parking brake was not released.");
                    return;
                }
                Enter(Phase.Accelerate);
                Command(.70f, 0, 0);
                return;
            }

            peakSpeed = Mathf.Max(peakSpeed, speed);
            minContacts = Mathf.Min(minContacts, contacts);
            maxTilt = Mathf.Max(maxTilt, Vector3.Angle(chassis.transform.up, Vector3.up));
            Vector3 planarVelocity = Vector3.ProjectOnPlane(chassis.Body.linearVelocity, Vector3.up);
            if (planarVelocity.magnitude > 10f/3.6f)
                maxSlipAngle = Mathf.Max(maxSlipAngle, Vector3.Angle(forward, planarVelocity));
            float yawDelta = Vector3.SignedAngle(previousForward, forward, Vector3.up);
            previousForward = forward;

            var fl = chassis.GetWheelCollider(0);
            var fr = chassis.GetWheelCollider(1);
            var rl = chassis.GetWheelCollider(2);
            var rr = chassis.GetWheelCollider(3);
            maxRearSteer = Mathf.Max(maxRearSteer, Mathf.Max(Mathf.Abs(rl.steerAngle), Mathf.Abs(rr.steerAngle)));
            maxFrontTorque = Mathf.Max(maxFrontTorque, Mathf.Max(Mathf.Abs(fl.motorTorque), Mathf.Abs(fr.motorTorque)));
            int gear = drive.Gear;
            maxGear = Mathf.Max(maxGear, gear);
            if (gear != previousGear)
            {
                if (gear > previousGear) upshifts++;
                if (gear < previousGear && phase == Phase.Accelerate) accelerationDownshifts++;
                telemetry.AppendLine($"Shift {previousGear}->{gear} at {time:F2}s, {speed:F2} km/h, {drive.Rpm:F0} rpm");
                previousGear = gear;
            }

            if (time >= nextSample)
            {
                nextSample = time + .5f;
                rl.GetGroundHit(out var lh);
                rr.GetGroundHit(out var rh);
                telemetry.AppendLine($"t={time:F2}s {phase} speed={speed:F2} rpm={drive.Rpm:F0} gear={gear} clutch={drive.Clutch:F2} throttle={drive.AppliedThrottle:F2} steer={fl.steerAngle:F2}/{fr.steerAngle:F2} rearTorque={rl.motorTorque:F1}/{rr.motorTorque:F1} rearSlip={lh.forwardSlip:F3}/{rh.forwardSlip:F3} contacts={contacts} tilt={Vector3.Angle(chassis.transform.up, Vector3.up):F2}");
            }
            if (maxTilt > 35f || contacts < 2 || position.y < -1f)
            {
                Finish(false, "Loss of stability/contact.");
                return;
            }

            switch (phase)
            {
                case Phase.Accelerate:
                    straightDrift = Mathf.Max(straightDrift, Mathf.Abs(Vector3.Dot(position-origin, Vector3.Cross(Vector3.up, initialForward))));
                    straightYaw = Mathf.Max(straightYaw, Mathf.Abs(Vector3.SignedAngle(initialForward, forward, Vector3.up)));
                    // Require a completed shift and stable clutch engagement before ending acceleration.
                    shiftHold = gear >= 2 && drive.Clutch > .85 ? shiftHold + dt : 0;
                    if (speed >= 55f && shiftHold >= .4f)
                    {
                        Enter(Phase.Slow);
                        Command(0, .45f, 0);
                    }
                    else if (phaseTime > 30f)
                        Finish(false, "Did not achieve 55 km/h and engaged upshift within 30 seconds.");
                    else
                        Command(speed < 55f ? .70f : 0, 0, 0);
                    break;
                case Phase.Slow:
                    if (speed <= 26f)
                    {
                        if (speed < 18f) { Finish(false, "Overshot cruise speed during deceleration."); return; }
                        Enter(Phase.Left);
                        ControlTurnSpeed(speed, -.32f);
                    }
                    else if (phaseTime > 7f) Finish(false, "Did not decelerate to cruise speed.");
                    break;
                case Phase.Left:
                case Phase.Right:
                    minTurnSpeed = Mathf.Min(minTurnSpeed, speed);
                    maxTurnSpeed = Mathf.Max(maxTurnSpeed, speed);
                    if (phase == Phase.Left)
                    {
                        leftYaw += yawDelta;
                        leftSteer = Mathf.Min(leftSteer, Mathf.Max(fl.steerAngle, fr.steerAngle));
                    }
                    else
                    {
                        rightYaw += yawDelta;
                        rightSteer = Mathf.Max(rightSteer, Mathf.Min(fl.steerAngle, fr.steerAngle));
                    }
                    if (phaseTime >= 2.4f)
                    {
                        if (phase == Phase.Left)
                        {
                            Enter(Phase.Straighten);
                            ControlTurnSpeed(speed, 0);
                        }
                        else
                        {
                            Enter(Phase.Brake);
                            Command(0, 1, 0);
                        }
                    }
                    else ControlTurnSpeed(speed, phase == Phase.Left ? -.32f : .32f);
                    break;
                case Phase.Straighten:
                    ControlTurnSpeed(speed, 0);
                    if (phaseTime >= 1.5f)
                    {
                        Enter(Phase.Right);
                        ControlTurnSpeed(speed, .32f);
                    }
                    break;
                case Phase.Brake:
                    Command(0, 1, 0);
                    stopHold = speed <= .5f ? stopHold + dt : 0;
                    if (stopHold >= .6f)
                    {
                        stopPosition = position;
                        drive.StopDrive();
                        Enter(Phase.Parked);
                    }
                    else if (phaseTime > 7f) Finish(false, "Service brake did not achieve a stable stop.");
                    break;
                case Phase.Parked:
                    parkingDrift = Mathf.Max(parkingDrift, Vector3.Distance(position, stopPosition));
                    if (phaseTime >= 1f)
                    {
                        parkingVerified = chassis.Parked && speed <= .5f && parkingDrift <= .15f && contacts == 4;
                        for (int i = 0; i < 4; i++)
                            parkingVerified &= chassis.GetWheelCollider(i).brakeTorque > 0 && Mathf.Abs(chassis.GetWheelCollider(i).motorTorque) < .1f;
                        bool pass = peakSpeed >= 55f && maxGear >= 2 && upshifts >= 1 && accelerationDownshifts == 0 &&
                            straightDrift <= 1f && straightYaw <= 5f &&
                            leftYaw <= -10f && rightYaw >= 10f && leftSteer < -2f && rightSteer > 2f &&
                            minTurnSpeed >= 15f && maxTurnSpeed <= 32f && minContacts >= 3 &&
                            maxTilt <= 20f && maxSlipAngle <= 25f && maxRearSteer < .1f && maxFrontTorque < .1f && parkingVerified;
                        Finish(pass, pass ? "All handling checks passed." : "One or more acceptance thresholds failed; see report.");
                    }
                    break;
            }
        }

        private void LateUpdate()
        {
            if (followCamera == null || chassis == null) return;
            Vector3 forward = Forward();
            Vector3 target = chassis.transform.position;
            followCamera.transform.position = target - forward*9f + Vector3.up*4.5f + Vector3.Cross(Vector3.up, forward)*2.5f;
            followCamera.transform.LookAt(target + forward*3f + Vector3.up*.6f);
        }

        private void Finish(bool pass, string reason)
        {
            if (finished) return;
            finished = true;
            float finalSpeed = chassis != null && chassis.Body != null ? chassis.Body.linearVelocity.magnitude*3.6f : 0;
            if (drive != null) { Command(0, 1, 0); drive.StopDrive(); }
            string turnMin = float.IsPositiveInfinity(minTurnSpeed) ? "not reached" : minTurnSpeed.ToString("F2");
            string report = (pass ? "AE86 HANDLING TEST PASSED" : "AE86 HANDLING TEST FAILED") +
                $"\nReason: {reason}\nPhase: {phase}; simulation time s: {time:F2}" +
                $"\nPeak speed km/h: {peakSpeed:F2}; final speed km/h: {finalSpeed:F2}" +
                $"\nMax gear: {maxGear}; upshifts: {upshifts}; acceleration downshifts: {accelerationDownshifts}" +
                $"\nStraight drift m: {straightDrift:F3}; straight heading error deg: {straightYaw:F2}" +
                $"\nLeft/right yaw deg: {leftYaw:F2}/{rightYaw:F2}; both-front steering deg: {leftSteer:F2}/{rightSteer:F2}" +
                $"\nTurn speed km/h min/max: {turnMin}/{maxTurnSpeed:F2}; minimum grounded wheels: {minContacts}" +
                $"\nMax body tilt deg: {maxTilt:F2}; max heading/velocity angle deg: {maxSlipAngle:F2}" +
                $"\nMax rear steering deg: {maxRearSteer:F3}; max front motor torque Nm: {maxFrontTorque:F3}" +
                $"\nParking verified: {parkingVerified}; parking drift m: {parkingDrift:F3}; service brake stop hold s: {stopHold:F2}" +
                "\nTelemetry:\n" + telemetry;
            if (pass) Debug.Log(report, this); else Debug.LogError(report, this);
        }
    }
}
