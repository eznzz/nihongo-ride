using System;
namespace NihongoRide.Core
{
    public enum RidePhase { Loading, Parked, Starting, Driving }
    public sealed class RideSession
    {
        public RidePhase Phase { get; private set; } = RidePhase.Loading;
        public event Action<RidePhase> Changed;
        public bool CanDrive => Phase == RidePhase.Driving;
        public bool WorldReady() => Move(RidePhase.Loading, RidePhase.Parked);
        public bool StartRide() => Move(RidePhase.Parked, RidePhase.Starting);
        public bool FinishStart() => Move(RidePhase.Starting, RidePhase.Driving);
        private bool Move(RidePhase expected, RidePhase next)
        {
            if (Phase != expected) return false;
            Phase = next;
            Changed?.Invoke(next);
            return true;
        }
    }
}
