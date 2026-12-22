using System;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Scripted placements accelerate the coverage test; this is NOT a manual driving,
    // scenery, or browser performance acceptance. Actual AE86 physics settles after each cut.
    public sealed class MountainRetreatProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] GameObject prefab;
        SerpentineRoute route;
        SerpentineRoadStream stream;
        RoadRetreatRuntime guard;
        VehicleChassis chassis;
        AE86DriveController drive;
        Camera view;
        double station=1150, peakStation, expectedBoundary;
        bool backward, waiting, done, started;
        int cuts, resumes, ticks;
        float elapsed, worstSpawnHeading, worstSpawnSpeed;
        public void SetTargets(Material material,GameObject vehicle)
        {asphalt=material;prefab=vehicle;}

        void Start()
        {
            try
            {
                if(asphalt==null||prefab==null)throw new InvalidOperationException("Technical asphalt and AE86 physics prefab required.");
                route=new SerpentineRoute(new[]{
                    SerpentineElement.Straight(1200),SerpentineElement.Turn(30,Math.PI,12),
                    SerpentineElement.Straight(1400)});
                stream=new SerpentineRoadStream(route,transform,asphalt);
                view=Camera.main;
            }
            catch(Exception e){Finish(false,e.Message);}
        }
        Pose RoadPose(double s,bool reverse=false)
        {
            var st=route.Sample(s);
            var p=st.Point(-MountainRoad.LaneWidth*.5);
            var f=new Vector3((float)Math.Sin(st.Heading),(float)st.Grade,(float)Math.Cos(st.Heading));
            var a=new Vector3((float)Math.Cos(st.Heading),(float)st.Crossfall,-(float)Math.Sin(st.Heading));
            var up=Vector3.Cross(f,a).normalized;
            var rotation=Quaternion.LookRotation(reverse?-f:f,up);
            return new Pose(transform.TransformPoint(new Vector3((float)p.x,(float)p.y+.08f,(float)p.z)),transform.rotation*rotation);
        }
        void CutCamera()
        {
            if(view==null||chassis==null)return;
            var body=chassis.Body;
            view.transform.position=body.position-body.rotation*Vector3.forward*8+Vector3.up*4;
            view.transform.LookAt(body.position+body.rotation*Vector3.forward*4);
        }
        Pose? PrepareSpawn(double s)
        {
            // The currently loaded window already includes the nearby target.
            // Test the actual four wheel footprints against the loaded road collider,
            // not merely against the analytic route; also reject other obstacles.
            var pose=RoadPose(s);
            var body=chassis.Body;
            for(int i=0;i<4;i++)
            {
                var wheel=chassis.GetWheelCollider(i);
                var local=Quaternion.Inverse(body.rotation)*(wheel.transform.position-body.position);
                var point=pose.position+pose.rotation*local;
                if(!Physics.Raycast(point+Vector3.up*2,Vector3.down,out var hit,4)||
                    !stream.IsRoad(hit.collider)||
                    Mathf.Abs(hit.point.y-(pose.position.y-.08f))>.06f)return null;
            }
            // Conservative root-aligned chassis clearance in the empty diagnostic scene.
            // Production must use the active vehicle's calibrated collision envelope.
            var hits=Physics.OverlapBox(pose.position+pose.rotation*new Vector3(0,.8f,0),
                new Vector3(.95f,.6f,2.25f),pose.rotation,~0,QueryTriggerInteraction.Ignore);
            foreach(var hit in hits)
                if(!hit.transform.IsChildOf(chassis.transform))return null;
            return pose;
        }
        void FixedUpdate()
        {
            if(done||stream==null)return;
            elapsed+=Time.fixedDeltaTime;
            ticks++;
            try
            {
                if(elapsed>45)throw new InvalidOperationException("Diagnostic timeout.");
                if(chassis==null)
                {
                    var pose=RoadPose(station);
                    if(!stream.Prepare(pose.position,pose.position-pose.rotation*Vector3.forward*8+Vector3.up*4))return;
                    Physics.SyncTransforms();
                    var car=Instantiate(prefab,pose.position,pose.rotation,transform);
                    chassis=car.GetComponent<VehicleChassis>();
                    drive=car.GetComponent<AE86DriveController>();
                    if(drive==null)drive=car.AddComponent<AE86DriveController>();
                    if(drive==null||chassis==null||chassis.Body==null||chassis.WheelCount!=4)
                        throw new InvalidOperationException("AE86 drive/chassis missing.");
                    drive.KeyboardInput=false;
                    guard=new RoadRetreatRuntime(route,station,chassis,drive,p=>{
                        var q=transform.InverseTransformPoint(p);return(q.x,q.z);
                    },PrepareSpawn,CutCamera);
                    CutCamera();return;
                }
                // Allow the instantiated controller to execute Start before beginning.
                if(!started)
                {
                    drive.BeginDrive();
                    if(!drive.Driving)return;
                    started=true;
                }
                if(!waiting)
                {
                    double next=backward?station-4:Math.Min(2250,station+4);
                    var pose=RoadPose(next,backward);
                    if(!stream.Prepare(pose.position,pose.position-pose.rotation*Vector3.forward*8+Vector3.up*4))return;
                    chassis.Body.position=pose.position;chassis.Body.rotation=pose.rotation;
                    chassis.Body.linearVelocity=backward?pose.rotation*Vector3.forward*6:Vector3.zero;
                    chassis.Body.angularVelocity=Vector3.zero;
                    Physics.SyncTransforms();
                    station=next;
                }
                var result=guard.Tick(Time.fixedDeltaTime);
                if(result==RoadRetreatRuntime.Result.Faulted)throw new InvalidOperationException(guard.Fault);
                if(!backward&&station>=2250)
                {
                    peakStation=guard.Progress.HighWater;
                    expectedBoundary=peakStation-1000;
                    if(Math.Abs(peakStation-2250)>.1)throw new InvalidOperationException("Forward progress incorrect.");
                    backward=true;
                }
                if(result==RoadRetreatRuntime.Result.AwaitingRoad||result==RoadRetreatRuntime.Result.Respawned)
                    waiting=true;
                if(result==RoadRetreatRuntime.Result.Respawned)
                {
                    cuts++;
                    var rb=chassis.Body;
                    var expected=RoadPose(guard.Progress.RespawnStation);
                    worstSpawnHeading=Mathf.Max(worstSpawnHeading,Quaternion.Angle(expected.rotation,rb.rotation));
                    worstSpawnSpeed=Mathf.Max(worstSpawnSpeed,rb.linearVelocity.magnitude);
                    if(Vector3.Distance(rb.position,expected.position)>.02f||rb.angularVelocity.magnitude>.001f||
                        worstSpawnHeading>.1f||worstSpawnSpeed>.001f||!chassis.Parked||
                        drive.Driving||drive.ThrottleCommand!=0||drive.SteerCommand!=0||drive.BrakeCommand!=0||
                        Math.Abs(guard.Progress.HighWater-peakStation)>1e-8||
                        Math.Abs(guard.Progress.Boundary-expectedBoundary)>1e-8)
                        throw new InvalidOperationException("Hard respawn state or progress mismatch.");
                }
                if(result==RoadRetreatRuntime.Result.Resumed)
                {
                    resumes++;waiting=false;station=guard.Station;
                    if(!drive.Driving||chassis.Parked||guard.Progress.Pending||
                        Math.Abs(station-expectedBoundary-RouteRetreat.SpawnInsetMetres)>.1)
                        throw new InvalidOperationException("Resume or inset incorrect.");
                    if(resumes==3)
                    {
                        if(stream.Peak>32||stream.Evictions==0||cuts!=resumes)
                            throw new InvalidOperationException("Stream/respawn counts incorrect.");
                        Finish(true,"Three hard respawns; grounded restart and immutable retreat boundary verified.");
                    }
                }
                if(!waiting)CutCamera();
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        void Finish(bool pass,string reason)
        {
            if(done)return;done=true;
            if(drive!=null)drive.StopDrive();
            string report=$"High-water m: {peakStation:F3}; retreat boundary m: {expectedBoundary:F3}; hard cuts: {cuts}; resumes: {resumes}\n"+
                $"Peak live road chunks: {stream?.Peak}; creates: {stream?.Creates}; evictions: {stream?.Evictions}; ticks: {ticks}\n"+
                $"Max reset speed m/s: {worstSpawnSpeed:F4}; heading error deg: {worstSpawnHeading:F4}\n{reason}";
            if(pass)Debug.Log("MOUNTAIN RETREAT TEST PASSED\n"+report,this);
            else Debug.LogError("MOUNTAIN RETREAT TEST FAILED\n"+report,this);
        }
        void OnDestroy(){stream?.Dispose();}
    }
}
