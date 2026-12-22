using System.Text;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    [DefaultExecutionOrder(110)]
    public sealed class AE86TerrainGripProbe : MonoBehaviour
    {
        private enum Phase { Settle, Accelerate, Cruise, Brake, Park }
        private struct Trial
        {
            public string Name;
            public float Grade, Crossfall, Wetness, Target;
            public Trial(string name, float grade, float crossfall, float wetness, float target)
            { Name=name; Grade=grade; Crossfall=crossfall; Wetness=wetness; Target=target; }
        }
        [SerializeField] private GameObject carPrefab;
        [SerializeField] private Transform surface;
        [SerializeField] private Camera followCamera;
        private readonly Trial[] trials =
        {
            new Trial("Flat dry", 0, 0, 0, 35),
            new Trial("Flat damp", 0, 0, .5f, 35),
            new Trial("Flat wet", 0, 0, 1, 35),
            new Trial("Uphill dry", .08f, 0, 0, 25),
            new Trial("Downhill wet", -.08f, 0, 1, 25),
            new Trial("Camber right-high damp", 0, .04f, .5f, 25),
            new Trial("Camber left-high damp", 0, -.04f, .5f, 25)
        };
        private readonly float[] distances = new float[7];
        private readonly float[] entrySpeeds = new float[7];
        private readonly bool[] passed = new bool[7];
        private readonly StringBuilder report = new StringBuilder();
        private GameObject car;
        private VehicleChassis chassis;
        private AE86DriveController drive;
        private VehicleAsphaltGrip grip;
        private Collider roadCollider;
        private Vector3 tangent, normal, lateral, origin, brakeStart, parkStart;
        private int index, minimumContacts;
        private Phase phase;
        private float time, phaseTime, nextSample, peak, maxDrift, maxHeading, maxTilt, maxRollback;
        private float entrySpeed, brakeDistance, brakeHold, brakeSeconds, brakeLockSeconds, brakingAbove10Seconds;
        private float minCruise, maxCruise, parkingDrift, minNormalDot, peakLaunchSlip, peakBrakeSlip;
        private float cruiseTime, previousProgress;
        private bool finished, initialCurvesVerified, parkingVerified;
        private Trial Current => trials[index];

#if UNITY_EDITOR
        public void SetTargets(GameObject prefab, Transform road, Camera camera)
        { carPrefab=prefab; surface=road; followCamera=camera; }
#endif

        private void Start()
        {
            if (carPrefab == null || surface == null || !carPrefab.TryGetComponent<VehicleChassis>(out _))
            { Finish(false, "Missing local calibrated physics prefab or road."); return; }
            roadCollider=surface.GetComponent<Collider>();
            if (roadCollider == null) { Finish(false, "Missing road collider."); return; }
            BeginTrial();
        }

        private void BeginTrial()
        {
            if (car != null) { car.SetActive(false); Destroy(car); }
            var trial=Current;
            var rotation=Quaternion.AngleAxis(-Mathf.Atan(trial.Grade)*Mathf.Rad2Deg,Vector3.right) *
                         Quaternion.AngleAxis(Mathf.Atan(trial.Crossfall)*Mathf.Rad2Deg,Vector3.forward);
            tangent=rotation*Vector3.forward;
            lateral=rotation*Vector3.right;
            normal=rotation*Vector3.up;
            // Box top passes through world origin; all trials start at the same local road coordinates.
            surface.SetPositionAndRotation(rotation*new Vector3(0,-.15f,85),rotation);
            car=Instantiate(carPrefab,normal*.08f,rotation);
            chassis=car.GetComponent<VehicleChassis>();
            if (chassis == null || !chassis.isActiveAndEnabled || chassis.WheelCount != 4)
            { Finish(false, "Invalid chassis on trial " + trial.Name); return; }
            drive=car.GetComponent<AE86DriveController>();
            if (drive == null) drive=car.AddComponent<AE86DriveController>();
            drive.KeyboardInput=false;
            drive.ProgressiveBraking=true;
            grip=car.GetComponent<VehicleAsphaltGrip>();
            if (grip == null) grip=car.AddComponent<VehicleAsphaltGrip>();
            if (!grip.Ready) { Finish(false,"Could not initialize tyre curves."); return; }

            // Verify dry → wet → damp → dry → requested state without cumulative scaling.
            initialCurvesVerified=true;
            grip.SetWetness(0); initialCurvesVerified &= grip.MatchesAppliedCurves();
            grip.SetWetness(1); initialCurvesVerified &= grip.MatchesAppliedCurves();
            grip.SetWetness(.5f); initialCurvesVerified &= grip.MatchesAppliedCurves();
            grip.SetWetness(0); initialCurvesVerified &= grip.MatchesAppliedCurves();
            grip.SetWetness(trial.Wetness); initialCurvesVerified &= grip.MatchesAppliedCurves();
            if (!initialCurvesVerified) { Finish(false,"Tyre curve round-trip failed."); return; }

            phase=Phase.Settle;
            phaseTime=0;
            nextSample=time;
            minimumContacts=4;
            peak=maxDrift=maxHeading=maxTilt=maxRollback=entrySpeed=brakeDistance=brakeHold=brakeSeconds=0;
            brakeLockSeconds=brakingAbove10Seconds=parkingDrift=peakLaunchSlip=peakBrakeSlip=cruiseTime=previousProgress=0;
            minNormalDot=1; minCruise=float.PositiveInfinity; maxCruise=0; parkingVerified=false;
            origin=car.transform.position;
            Command(0,0);
            Physics.SyncTransforms();
            var f=AsphaltGrip.Factors(trial.Wetness);
            report.AppendLine($"--- {trial.Name}: grade={trial.Grade*100:F1}% crossfall={trial.Crossfall*100:F1}% wetness={trial.Wetness:F2} stiffness={f.longitudinal:F3}/{f.lateral:F3} target={trial.Target:F0} km/h ---");
            Debug.Log($"AE86 terrain trial {index+1}/{trials.Length}: {trial.Name}",this);
        }

        private void Command(float throttle,float brake)
        {
            drive.ThrottleCommand=throttle;
            drive.BrakeCommand=brake;
            drive.SteerCommand=0;
        }

        private void Enter(Phase next)
        { phase=next; phaseTime=0; nextSample=time; }

        private void FixedUpdate()
        {
            if (finished || chassis == null) return;
            float dt=Time.fixedDeltaTime;
            time+=dt; phaseTime+=dt;
            var rb=chassis.Body;
            var position=rb.position;
            float speed=rb.linearVelocity.magnitude*3.6f;
            float forwardSpeed=Vector3.Dot(rb.linearVelocity,tangent)*3.6f;
            float progress=Vector3.Dot(position-origin,tangent);
            float drift=Mathf.Abs(Vector3.Dot(position-origin,lateral));
            float height=Vector3.Dot(position,normal);
            if (float.IsNaN(speed) || float.IsInfinity(speed) || float.IsNaN(progress) ||
                float.IsInfinity(progress) || height < -.5f || progress > 180 || progress < -12 || drift > 12)
            { EndTrial(false,"Invalid state or left road surface."); return; }
            if (time > 180) { Finish(false,"Whole-suite timeout."); return; }

            int contacts=0;
            bool locked=false;
            for (int i=0;i<4;i++)
            {
                var w=chassis.GetWheelCollider(i);
                if (!w.GetGroundHit(out var hit)) continue;
                if (hit.collider != roadCollider) { EndTrial(false,"Contact is not the test road."); return; }
                contacts++;
                minNormalDot=Mathf.Min(minNormalDot,Vector3.Dot(hit.normal,normal));
                float slip=Mathf.Abs(hit.forwardSlip);
                if (phase==Phase.Accelerate && i>=2 && speed>1)
                    peakLaunchSlip=Mathf.Max(peakLaunchSlip,slip);
                if (phase==Phase.Brake && speed>10)
                {
                    peakBrakeSlip=Mathf.Max(peakBrakeSlip,slip);
                    float wheelKph=Mathf.Abs(w.rpm)*2*Mathf.PI/60*w.radius*3.6f;
                    locked |= wheelKph < speed*.25f;
                }
            }

            if (phase==Phase.Settle)
            {
                if (phaseTime<2f) return;
                if (contacts!=4 || speed>.5f || !chassis.Parked || minNormalDot<.98f)
                { EndTrial(false,$"Did not settle on road: contacts={contacts}, speed={speed:F2}, parked={chassis.Parked}, normal dot={minNormalDot:F4}."); return; }
                origin=position;
                drive.BeginDrive();
                if (chassis.Parked) { EndTrial(false,"Parking brake not released."); return; }
                Enter(Phase.Accelerate);
                Command(.70f,0);
                return;
            }
            peak=Mathf.Max(peak,speed);
            minimumContacts=Mathf.Min(minimumContacts,contacts);
            maxDrift=Mathf.Max(maxDrift,drift);
            maxRollback=Mathf.Max(maxRollback,Mathf.Max(0,previousProgress-progress));
            previousProgress=Mathf.Max(previousProgress,progress);
            var projectedForward=Vector3.ProjectOnPlane(chassis.transform.forward,normal);
            maxHeading=Mathf.Max(maxHeading,Vector3.Angle(tangent,projectedForward));
            maxTilt=Mathf.Max(maxTilt,Vector3.Angle(chassis.transform.up,normal));
            if (contacts<2 || maxTilt>30f)
            { EndTrial(false,"Loss of stability/contact."); return; }

            if (time>=nextSample)
            {
                nextSample=time+1;
                report.AppendLine($"t={time:F2} {phase} speed={speed:F2} forward={forwardSpeed:F2} rpm={drive.Rpm:F0} gear={drive.Gear} throttle={drive.AppliedThrottle:F2} contacts={contacts} distance={progress:F2} drift={drift:F3}");
            }

            switch (phase)
            {
                case Phase.Accelerate:
                    if (forwardSpeed>=Current.Target)
                    {
                        if (index<3) BeginBrake(speed,position);
                        else { Enter(Phase.Cruise); ControlCruise(forwardSpeed); }
                    }
                    else if (phaseTime>22f) EndTrial(false,"Could not reach target speed.");
                    break;
                case Phase.Cruise:
                    ControlCruise(forwardSpeed);
                    cruiseTime+=dt;
                    minCruise=Mathf.Min(minCruise,forwardSpeed);
                    maxCruise=Mathf.Max(maxCruise,forwardSpeed);
                    if (phaseTime>=2.5f) BeginBrake(speed,position);
                    break;
                case Phase.Brake:
                    Command(0,1);
                    brakeDistance=Mathf.Max(brakeDistance,Vector3.Dot(position-brakeStart,tangent));
                    if (speed>.5f) brakeSeconds=phaseTime;
                    if (speed>10) { brakingAbove10Seconds+=dt; if (locked) brakeLockSeconds+=dt; }
                    brakeHold=speed<=.5f?brakeHold+dt:0;
                    if (brakeHold>=.6f)
                    {
                        parkStart=position;
                        drive.StopDrive();
                        Enter(Phase.Park);
                    }
                    else if (phaseTime>9f) EndTrial(false,"Service brake failed to stop.");
                    break;
                case Phase.Park:
                    parkingDrift=Mathf.Max(parkingDrift,Vector3.Distance(position,parkStart));
                    if (phaseTime<1.25f) break;
                    parkingVerified=chassis.Parked && speed<=.5f && contacts==4 && parkingDrift<=.20f;
                    for (int i=0;i<4;i++)
                        parkingVerified &= chassis.GetWheelCollider(i).brakeTorque>0 &&
                            Mathf.Abs(chassis.GetWheelCollider(i).motorTorque)<.1f;
                    bool cruiseOk=index<3 || (cruiseTime>=2.5f && minCruise>=18 && maxCruise<=32);
                    bool pass=(brakingAbove10Seconds>0 && brakeLockSeconds/brakingAbove10Seconds<=.35f) && peak>=Current.Target && progress>4 && entrySpeed>15 &&
                              minimumContacts>=3 && minNormalDot>=.98f && maxDrift<=3.5f &&
                              maxHeading<=12f && maxTilt<=18f && maxRollback<=.6f &&
                              parkingVerified && initialCurvesVerified && grip.MatchesAppliedCurves() && cruiseOk;
                    EndTrial(pass,pass?"All trial gates passed.":"One or more trial gates failed.");
                    break;
            }
        }

        private void ControlCruise(float speed)
        {
            float target=Current.Target;
            float feedForward=.20f+Mathf.Max(0,Current.Grade)*3;
            float throttle=speed<target+.3f?Mathf.Clamp01(feedForward+(target-speed)*.12f):0;
            float brake=speed>target+.8f?Mathf.Clamp(.06f+(speed-target-.8f)*.10f,0,.4f):0;
            Command(throttle,brake);
        }

        private void BeginBrake(float speed,Vector3 position)
        {
            entrySpeed=speed; brakeStart=position;
            Command(0,1);
            Enter(Phase.Brake);
        }

        private void EndTrial(bool pass,string reason)
        {
            passed[index]=pass;
            distances[index]=brakeDistance;
            entrySpeeds[index]=entrySpeed;
            float lockRatio=brakingAbove10Seconds>0?brakeLockSeconds/brakingAbove10Seconds:0;
            string cruiseMin=float.IsPositiveInfinity(minCruise)?"n/a":minCruise.ToString("F2");
            report.AppendLine($"{Current.Name}: {(pass?"PASSED":"FAILED")} — {reason}\n" +
                $"peak={peak:F2} km/h brakeEntry={entrySpeed:F2} km/h stopDistance={brakeDistance:F3} m stopTime={brakeSeconds:F2}s " +
                $"contacts={minimumContacts} normalDot={minNormalDot:F4} drift={maxDrift:F3} m heading={maxHeading:F2} deg tiltRelativeRoad={maxTilt:F2} deg rollback={maxRollback:F3} m\n" +
                $"cruise min/max={cruiseMin}/{maxCruise:F2} km/h parking={parkingVerified} parkDrift={parkingDrift:F3} m " +
                $"launchAbsSlip={peakLaunchSlip:F3} brakeAbsSlip={peakBrakeSlip:F3} brakeLockFractionAbove10={lockRatio:F3} curves={initialCurvesVerified && grip.MatchesAppliedCurves()}");
            drive.StopDrive();
            if (++index<trials.Length) { BeginTrial(); return; }
            bool all=true;
            foreach (bool item in passed) all &= item;
            // Match command-on speeds before comparing raw stopping distances.
            bool comparable=passed[0] && passed[1] && passed[2] &&
                Mathf.Abs(entrySpeeds[0]-entrySpeeds[1])<=.7f && Mathf.Abs(entrySpeeds[0]-entrySpeeds[2])<=.7f;
            bool ordered=comparable && distances[1]>=distances[0]+.10f && distances[2]>=distances[1]+.10f && distances[0]<=10f && distances[1]<=12f && distances[2]<=15f;
            report.AppendLine($"FLAT BRAKING COMPARISON: dry/damp/wet distances m={distances[0]:F3}/{distances[1]:F3}/{distances[2]:F3}; " +
                $"entry km/h={entrySpeeds[0]:F2}/{entrySpeeds[1]:F2}/{entrySpeeds[2]:F2}; comparable={comparable}; ordered={ordered}");
            Finish(all && ordered,all && ordered?"All terrain and grip gates passed.":"Review failed trials or braking comparison.");
        }

        private void Finish(bool pass,string reason)
        {
            if (finished) return;
            finished=true;
            if (drive!=null) drive.StopDrive();
            string message=(pass?"AE86 TERRAIN GRIP TEST PASSED":"AE86 TERRAIN GRIP TEST FAILED")+
                $"\nReason: {reason}\nSimulation time s: {time:F2}\n"+report;
            if (pass) Debug.Log(message,this); else Debug.LogError(message,this);
        }

        private void LateUpdate()
        {
            if (car==null || followCamera==null) return;
            var target=car.transform.position;
            followCamera.transform.position=target-tangent*9+normal*4.5f+lateral*2.5f;
            followCamera.transform.LookAt(target+tangent*3+normal*.6f,normal);
        }
    }
}
