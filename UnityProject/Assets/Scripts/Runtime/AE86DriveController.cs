using NihongoRide.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NihongoRide.Runtime
{
    [RequireComponent(typeof(VehicleChassis))]
    public sealed class AE86DriveController : MonoBehaviour
    {
        private VehicleChassis chassis;
        private readonly AE86Powertrain engine = new AE86Powertrain();
        private float throttle, steer, brake, shaftOmega, wheelTorque;
        private bool driving;
        public bool Driving => driving;
        public bool ProgressiveBraking { get; set; }
        private VehicleAsphaltGrip asphaltGrip;
        public bool KeyboardInput { get; set; }
        public float ThrottleCommand { get; set; }
        public float BrakeCommand { get; set; }
        public float SteerCommand { get; set; }
        public double Rpm => engine.Rpm;
        public int Gear => engine.Gear;
        public double Clutch => engine.Clutch;
        public float AppliedThrottle => throttle;
        public float SpeedKph => chassis.Body.linearVelocity.magnitude * 3.6f;
        private void Start() { chassis = GetComponent<VehicleChassis>(); }
        public void BeginDrive()
        {
            if (chassis == null || !chassis.isActiveAndEnabled) return;
            asphaltGrip=GetComponent<VehicleAsphaltGrip>();
            engine.Reset(); throttle=steer=brake=shaftOmega=wheelTorque=0;
            chassis.ReleaseParkingBrake(); driving=!chassis.Parked;
        }
        public void StopDrive()
        {
            driving=false;
            if(chassis!=null) chassis.Park();
        }
        // Keep the calibrated torque/steering equations unchanged. Called only at a hard respawn.
        public void ResetForRespawn()
        {
            StopDrive();
            engine.Reset();
            throttle=steer=brake=shaftOmega=wheelTorque=0;
            ThrottleCommand=BrakeCommand=SteerCommand=0;
        }
        private void Update()
        {
            if (!KeyboardInput) return;
            var k=Keyboard.current;
            if(k==null || !Application.isFocused)
            { ThrottleCommand=SteerCommand=0; BrakeCommand=1; return; }
            ThrottleCommand=k.wKey.isPressed || k.upArrowKey.isPressed ? 1:0;
            BrakeCommand=k.sKey.isPressed || k.downArrowKey.isPressed || k.spaceKey.isPressed ? 1:0;
            SteerCommand=(k.dKey.isPressed || k.rightArrowKey.isPressed ? 1:0)-
                (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1:0);
        }
        private void FixedUpdate()
        {
            if(!driving || chassis.Parked) return;
            float dt=Time.fixedDeltaTime;
            brake=Mathf.MoveTowards(brake,Mathf.Clamp01(BrakeCommand),dt*4);
            throttle=Mathf.MoveTowards(throttle,brake>.02f?0:Mathf.Clamp01(ThrottleCommand),dt*1.5f);
            steer=Mathf.MoveTowards(steer,Mathf.Clamp(SteerCommand,-1,1),dt*2);
            float maxAngle=Mathf.Lerp(32,8,Mathf.Clamp01(SpeedKph/80));
            var left=chassis.GetWheelCollider(2);
            var right=chassis.GetWheelCollider(3);
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.008333333f));
            // Reject transient wheel-speed reversals and bound slip feedback using chassis speed.
            float radius=(left.radius+right.radius)*.5f;
            float rollingOmega=Mathf.Max(0,Vector3.Dot(chassis.Body.linearVelocity,transform.forward)/radius);
            float measured=Mathf.Max(0,(left.rpm+right.rpm)*Mathf.PI/60);
            measured=Mathf.Clamp(measured,Mathf.Max(0,rollingOmega*.8f-1),rollingOmega*1.2f+1);
            shaftOmega=Mathf.Lerp(shaftOmega,measured,1-Mathf.Exp(-dt/.08f));
            double l=0,r=0;
            for(int i=0;i<steps;i++)
            {
                var t=engine.Step((double)dt/steps,throttle,shaftOmega,shaftOmega,brake>.02f);
                l+=t.left; r+=t.right;
            }
            wheelTorque=brake>.02f?0:Mathf.MoveTowards(wheelTorque,(float)((l+r)/(2*steps)),1800*dt);
            for(int i=0;i<4;i++)
            {
                var w=chassis.GetWheelCollider(i);
                w.steerAngle=i<2?steer*maxAngle:0;
                w.motorTorque=i<2?0:wheelTorque;
                w.brakeTorque=ProgressiveBraking ? (float)CruiseBrake.Torque(brake,i<2,asphaltGrip != null && asphaltGrip.Ready ? asphaltGrip.Wetness : 0,SpeedKph) : brake*(i<2?1100:700);
            }
        }
        private void OnDisable()=>StopDrive();
    }
}

