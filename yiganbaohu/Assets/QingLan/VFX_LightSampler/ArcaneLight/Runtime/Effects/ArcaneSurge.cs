using UnityEngine;

namespace OddJelly.ArcaneLight
{
    /// <summary>Arcane Surge: raw arcane power bursts out of the caster. For a breath it gathers: motes are drawn in and a magic circle is written round their feet; then it breaks loose in one blow: a flash, the floor cracks, forked lightning races out over the ground, and a whirling ring of crescent blades of light tears outward with a ring of runes running under it.</summary>
    [AddComponentMenu("Arcane Light/Arcane Surge")]
    public class ArcaneSurge : ArcaneFx
    {
        [Tooltip("Seconds the power gathers before it breaks loose")] public float windUp = 0.45f;
        [Tooltip("How far the surge reaches (m)")] public float radius = 5f;
        /// <summary>The power breaks loose: the moment to strike or throw back everyone in reach.</summary>
        public event System.Action<ArcaneSurge> OnBurst;
        public override float Strike => windUp;
        public override float Radius => radius;
        bool burst;
        protected override void OnReset() { burst = false; }
        protected override void Tick(float t) { if (!burst && !Stopping && t >= Strike) { burst = true; OnBurst?.Invoke(this); } }
    }
}
