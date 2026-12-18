using UnityEngine;

namespace OddJelly.UnholyLight
{
    /// <summary>Profane Burst: an orb of cracked dark glass hangs at chest height, sucks the light round it in and caves in on itself, then bursts: black-hearted spikes of red light stab out of it in every direction, low across the floor and up into the air, shards of black glass fly, a ring runs out across the floor and the ground is left burning for a moment. Deal its harm at OnBurst.</summary>
    [AddComponentMenu("Unholy Light/Unholy Burst")]
    public class UnholyBurst : UnholyFx
    {
        [Tooltip("How far the burst reaches (m): everything scales with it")] public float radius = 4f;
        [Tooltip("When it bursts (s from the start)")] public float burstAt = 0.16f;
        /// <summary>It bursts.</summary>
        public event System.Action<UnholyBurst> OnBurst;
        public override float Radius => radius;
        bool burst;
        protected override void OnReset() { burst = false; }
        protected override void Tick(float t) { if (!burst && !Stopping && t >= burstAt) { burst = true; OnBurst?.Invoke(this); } }
    }
}
