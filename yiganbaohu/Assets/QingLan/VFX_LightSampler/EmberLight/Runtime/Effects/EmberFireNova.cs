using UnityEngine;

namespace OddJelly.EmberLight
{
    /// <summary>Fire Nova: a ring of fire tears outward from the caster. Flames kindle round their feet and embers are drawn in low over the floor; then, in one blow, a ring of fire bursts out from them and races outward low over the ground, its tongues leaning away, lower and more ragged as it goes, and is gone as it reaches its edge. Behind it the floor glows where it passed and embers rise off it. Place it at the caster's feet. Deal the damage at OnBurst, to everyone in Radius (or as the ring reaches them: it runs out over Run seconds).</summary>
    [AddComponentMenu("Ember Light/Ember Fire Nova")]
    public class EmberFireNova : EmberFx
    {
        [Tooltip("Seconds the flames kindle round the caster before it bursts")] public float windUp = 0.5f;
        [Tooltip("How far the ring runs (m)")] public float radius = 6f;
        [Tooltip("Seconds the ring takes to run out to its edge, as built")] public float builtRun = 0.5f;
        /// <summary>The ring bursts out: strike everyone in Radius.</summary>
        public event System.Action<EmberFireNova> OnBurst;
        public override float Strike => windUp;
        public override float Radius => radius;
        /// <summary>Seconds the ring takes from the burst to its edge (as built).</summary>
        public float Run => builtRun;
        bool burst;
        protected override void OnReset() { burst = false; }
        protected override void Tick(float t) { if (!burst && !Stopping && t >= Strike) { burst = true; OnBurst?.Invoke(this); } }
    }
}
