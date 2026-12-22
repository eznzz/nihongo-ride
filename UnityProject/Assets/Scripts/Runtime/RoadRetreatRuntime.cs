using System;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // One instance owned by the ride session, called once per fixed tick when driving.
    // The pose provider must ensure the target road is resident and collision-free.
    // World-to-route conversion is injected, so an origin rebase need not reset progress.
    public sealed class RoadRetreatRuntime
    {
        public enum Result { Driving, AwaitingRoad, Respawned, Settling, Resumed, Faulted }
        readonly VehicleChassis chassis;
        readonly AE86DriveController drive;
        readonly Func<Vector3, (double x,double z)> routePosition;
        readonly Func<double, Pose?> preparePose;
        readonly Action cameraCut;
        readonly RouteStationTracker tracker;
        readonly RouteRetreat retreat;
        readonly MountainRoadStation routeStart;
        bool paused, placed, resumeDrive, resumeKeyboard, faulted;
        float elapsed, stable;
        RigidbodyInterpolation interpolation;

        public RouteRetreat Progress => retreat;
        public double Station => tracker.Station;
        public string Fault { get; private set; }

        public RoadRetreatRuntime(SerpentineRoute route, double initialStation, VehicleChassis chassis,
            AE86DriveController drive, Func<Vector3,(double x,double z)> routePosition,
            Func<double,Pose?> preparePose, Action cameraCut, TurnoutLayout layout=null)
        {
            if(route==null||chassis==null||chassis.Body==null||drive==null)
                throw new ArgumentException("Route and initialized vehicle required.");
            this.chassis=chassis; this.drive=drive;
            this.routePosition=routePosition??throw new ArgumentNullException(nameof(routePosition));
            this.preparePose=preparePose??throw new ArgumentNullException(nameof(preparePose));
            this.cameraCut=cameraCut??throw new ArgumentNullException(nameof(cameraCut));
            var p=routePosition(chassis.Body.position);
            if(layout!=null&&!ReferenceEquals(layout.Route,route))throw new ArgumentException("Wrong route layout.");
            tracker=new RouteStationTracker(route.Sample,route.Length,initialStation,p.x,p.z,
                layout==null?null:new Func<double,int,double>((s,side)=>layout.ShoulderEdge(s,side)+1.25));
            retreat=new RouteRetreat(initialStation);
            routeStart=route.Sample(0);
        }

        Result Fail(string reason)
        {
            faulted=true; Fault=reason;
            drive.ResetForRespawn();
            if(paused) chassis.Body.interpolation=interpolation;
            return Result.Faulted;
        }

        public Result Tick(float dt)
        {
            if(faulted)return Result.Faulted;
            if(!(dt>0&&dt<=.1f))throw new ArgumentOutOfRangeException(nameof(dt));
            var body=chassis.Body;
            if(!paused)
            {
                var p=routePosition(body.position);
                if(!tracker.TryMove(p.x,p.z))return Fail("Lost connected route tracking.");
                bool pastStart=tracker.Station<=1e-6 && (p.x-routeStart.X)*Math.Sin(routeStart.Heading)+
                    (p.z-routeStart.Z)*Math.Cos(routeStart.Heading)<-.02;
                if(!retreat.Observe(tracker.Station,pastStart))return Result.Driving;
                resumeDrive=drive.Driving;resumeKeyboard=drive.KeyboardInput;
                drive.KeyboardInput=false;
                drive.ResetForRespawn();
                interpolation=body.interpolation;
                body.interpolation=RigidbodyInterpolation.None;
                body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
                paused=true; elapsed=stable=0;
            }

            elapsed+=dt;
            if(elapsed>8)return Fail("Respawn road/vehicle did not become ready.");
            if(!placed)
            {
                // In production this normally succeeds on the crossing tick, since
                // the inset is only 8 m. Never teleport into an unloaded/blocked pose.
                var pose=preparePose(retreat.RespawnStation);
                if(!pose.HasValue)return Result.AwaitingRoad;
                drive.ResetForRespawn();
                body.position=pose.Value.position;
                body.rotation=pose.Value.rotation;
                body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();
                body.WakeUp();
                cameraCut();
                placed=true;
                return Result.Respawned;
            }
            int contacts=0;
            for(int i=0;i<chassis.WheelCount;i++)
                if(chassis.GetWheelCollider(i).GetGroundHit(out _))contacts++;
            stable=contacts==4 && body.linearVelocity.magnitude<.10f &&
                body.angularVelocity.magnitude<.10f ? stable+dt : 0;
            if(stable<.2f)return Result.Settling;
            var point=routePosition(body.position);
            tracker.Reanchor(retreat.RespawnStation,point.x,point.z);
            retreat.CompleteRespawn();
            body.interpolation=interpolation;
            paused=placed=false;
            drive.ResetForRespawn();
            drive.KeyboardInput=resumeKeyboard;
            if(resumeDrive)drive.BeginDrive();
            return Result.Resumed;
        }
    }
}

