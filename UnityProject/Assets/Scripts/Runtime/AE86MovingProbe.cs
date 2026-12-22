using UnityEngine;
namespace NihongoRide.Runtime
{
    public sealed class AE86MovingProbe : MonoBehaviour
    {
        [SerializeField] private AE86DriveController drive;
        private VehicleChassis chassis;
        private float elapsed, peak, brakeStart;
        private Vector3 origin;
        private bool finished, started, braking;
        private int minContacts=4;
#if UNITY_EDITOR
        public void SetTarget(AE86DriveController target)=>drive=target;
#endif
        private void Start()
        {
            chassis=drive.GetComponent<VehicleChassis>();
            origin=chassis.Body.position;
        }
        private void FixedUpdate()
        {
            if(finished)return;
            elapsed+=Time.fixedDeltaTime;
            if(elapsed<2)return;
            if(!started){drive.BeginDrive();started=true;}
            if(!braking)
            {
                drive.ThrottleCommand=.55f;
                peak=Mathf.Max(peak,drive.SpeedKph);
                if(drive.SpeedKph>=25 || elapsed>=14)
                { braking=true;brakeStart=elapsed;drive.ThrottleCommand=0;drive.BrakeCommand=1; }
            }
            int contacts=0;
            for(int i=0;i<4;i++)if(chassis.GetWheelCollider(i).isGrounded)contacts++;
            minContacts=Mathf.Min(minContacts,contacts);
            if(!braking || (elapsed-brakeStart<6 && drive.SpeedKph>.5f))return;
            float distance=Vector3.Dot(chassis.Body.position-origin,Vector3.forward);
            float lateral=Mathf.Abs(chassis.Body.position.x-origin.x);
            bool pass=peak>=20 && drive.SpeedKph<=.5f && distance>5 && lateral<1 && minContacts>=3 &&
                Vector3.Dot(chassis.transform.up,Vector3.up)>.95f;
            string report=(pass?"AE86 MOVING TEST PASSED":"AE86 MOVING TEST FAILED")+
                $"\nPeak speed km/h: {peak:F2}\nFinal speed km/h: {drive.SpeedKph:F2}\nForward distance m: {distance:F2}\nLateral drift m: {lateral:F3}\nMinimum grounded wheels: {minContacts}";
            drive.StopDrive();finished=true;
            if(pass)Debug.Log(report);else Debug.LogError(report);
        }
    }
}
