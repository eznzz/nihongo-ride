using UnityEngine;
using NihongoRide.Core;
using System.Text;

namespace NihongoRide.Runtime
{
    // Diagnostic steering only. A tilted plane isolates combined tyre loading.
    [DefaultExecutionOrder(-50)]
    public sealed class AE86CombinedProbe : MonoBehaviour
    {
        [SerializeField] GameObject prefab;
        [SerializeField] Camera cameraView;
        [SerializeField] Transform road;
        VehicleChassis chassis;
        AE86DriveController drive;
        VehicleAsphaltGrip grip;
        float elapsed, run, nextSample, peakError, peakTilt, peakSlip, minWet=1, maxWet, yawLeft, yawRight;
        int contactsMin=4, index;
        bool started, stopping, done;
        float hold, stopTime;
        Vector3 normal, previousForward;
        readonly StringBuilder report=new StringBuilder();
#if UNITY_EDITOR
        public void SetTargets(GameObject p,Transform r,Camera c) { prefab=p; road=r; cameraView=c; }
#endif
        void Start() { Begin(); }
        void Begin()
        {
            if(chassis!=null) { chassis.gameObject.SetActive(false); Destroy(chassis.gameObject); }
            float grade=index==0?.08f:-.08f;
            float bank=index==0?.04f:-.04f;
            var rotation=Quaternion.AngleAxis(-Mathf.Atan(grade)*Mathf.Rad2Deg,Vector3.right)*
                Quaternion.AngleAxis(Mathf.Atan(bank)*Mathf.Rad2Deg,Vector3.forward);
            normal=rotation*Vector3.up;
            road.SetPositionAndRotation(rotation*new Vector3(0,-.15f,0),rotation);
            var car=Instantiate(prefab,normal*.08f,rotation);
            chassis=car.GetComponent<VehicleChassis>();
            drive=car.GetComponent<AE86DriveController>();
            if(drive==null) drive=car.AddComponent<AE86DriveController>();
            grip=car.GetComponent<VehicleAsphaltGrip>();
            if(grip==null) grip=car.AddComponent<VehicleAsphaltGrip>();
            if(!grip.Ready) { Finish(false,"Grip initialization"); return; }
            drive.KeyboardInput=false; drive.ProgressiveBraking=true;
            grip.SetWetness(0);
            elapsed=run=nextSample=peakError=peakTilt=peakSlip=maxWet=yawLeft=yawRight=hold=stopTime=0;
            minWet=1; contactsMin=4; started=stopping=false;
            Physics.SyncTransforms();
            report.AppendLine($"Trial {index+1}: initial grade {grade:P0}, crossfall {bank:P0}");
        }
        void FixedUpdate()
        {
            if(done || chassis==null) return;
            float dt=Time.fixedDeltaTime; elapsed+=dt;
            float speed=chassis.Body.linearVelocity.magnitude*3.6f;
            if(float.IsNaN(speed)||float.IsInfinity(speed)||elapsed>65 ||
                chassis.transform.position.magnitude>170) { Finish(false,"Invalid state or timeout"); return; }
            int contacts=0;
            for(int i=0;i<4;i++)
            {
                if(chassis.GetWheelCollider(i).GetGroundHit(out var hit))
                {
                    if(hit.collider!=road.GetComponent<Collider>()) { Finish(false,"Unexpected contact"); return; }
                    contacts++;
                    if(started && speed>10) peakSlip=Mathf.Max(peakSlip,Mathf.Abs(hit.sidewaysSlip));
                }
            }
            if(!started)
            {
                if(elapsed<2) return;
                if(contacts!=4 || speed>.5f) { Finish(false,"Settle failed"); return; }
                drive.BeginDrive(); started=true; previousForward=chassis.transform.forward;
                return;
            }
            contactsMin=Mathf.Min(contactsMin,contacts);
            peakTilt=Mathf.Max(peakTilt,Vector3.Angle(chassis.transform.up,normal));
            if(contacts<3||peakTilt>18) { Finish(false,"Stability gate"); return; }
            if(!stopping)
            {
                run+=dt;
                // 0 -> 1 -> 0 over 24 seconds, while steering on the inclined surface.
                float wet=Mathf.Clamp01(1-Mathf.Abs(run-12)/12);
                grip.SetWetness(wet); minWet=Mathf.Min(minWet,wet); maxWet=Mathf.Max(maxWet,wet);
                if(!grip.MatchesAppliedCurves()) { Finish(false,"Curve mismatch"); return; }
                float curvature=run<6?0:run<14?-.025f:run<22?.025f:0;
                float target=(float)AdaptiveCruise.TargetKph(30,curvature,wet);
                var forward=Vector3.ProjectOnPlane(chassis.transform.forward,normal).normalized;
                float grade=forward.y/Mathf.Max(.001f,new Vector2(forward.x,forward.z).magnitude);
                var cmd=AdaptiveCruise.Command(speed,target,grade,wet);
                drive.ThrottleCommand=(float)cmd.throttle;
                drive.BrakeCommand=(float)cmd.brake;
                float maxAngle=Mathf.Lerp(32,8,Mathf.Clamp01(speed/80));
                drive.SteerCommand=Mathf.Clamp(Mathf.Atan(chassis.GetComponent<CalibratedVehicle>().WheelbaseMetres*curvature)*Mathf.Rad2Deg/maxAngle,-1,1);
                float yaw=Vector3.SignedAngle(previousForward,chassis.transform.forward,normal);
                if(curvature<0) yawLeft+=yaw;
                if(curvature>0) yawRight+=yaw;
                previousForward=chassis.transform.forward;
                if(run>10 && Mathf.Abs(run-14)>3 && run<22) peakError=Mathf.Max(peakError,Mathf.Abs(speed-target));
                if(run>=nextSample)
                {
                    nextSample=run+1;
                    report.AppendLine($"t={run:F2} speed={speed:F2} target={target:F2} wet={wet:F3} grade={grade:F3} curvature={curvature:F3} contacts={contacts}");
                }
                if(run>=24) { stopping=true; drive.SteerCommand=0; }
            }
            else
            {
                drive.ThrottleCommand=0; drive.BrakeCommand=1; stopTime+=dt;
                hold=speed<=.5f?hold+dt:0;
                if(stopTime>10) { Finish(false,"Stop timeout"); return; }
                if(hold>=.6f)
                {
                    drive.StopDrive();
                    bool pass=contactsMin>=3 && peakError<=5 && minWet<.01f && maxWet>.99f &&
                        yawLeft<-20 && yawRight>20 && grip.MatchesAppliedCurves();
                    report.AppendLine($"contacts={contactsMin} tilt={peakTilt:F2} lateralSlip={peakSlip:F3} speedError={peakError:F2} wet={minWet:F3}/{maxWet:F3} yaw={yawLeft:F2}/{yawRight:F2}");
                    if(!pass) { Finish(false,"Combined gates"); return; }
                    if(++index==2) Finish(true,"Both combined trials passed"); else Begin();
                }
            }
        }
        void Finish(bool pass,string reason)
        {
            done=true; if(drive!=null) drive.StopDrive();
            string msg=(pass?"AE86 COMBINED TEST PASSED":"AE86 COMBINED TEST FAILED")+"\n"+reason+"\n"+report;
            if(pass) Debug.Log(msg,this); else Debug.LogError(msg,this);
        }
        void LateUpdate()
        {
            if(chassis==null||cameraView==null) return;
            var t=chassis.transform;
            cameraView.transform.position=t.position-t.forward*9+normal*4;
            cameraView.transform.LookAt(t.position+t.forward*3,normal);
        }
    }
}
