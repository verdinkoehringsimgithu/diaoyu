using UnityEngine;

namespace OddJelly.NatureLight
{
    /// <summary>Thornburst: the ground cracks round the caster and thorns of light burst up out of it in rings that run outward, stand a moment and sink back. Strike everyone in reach at OnBurst.</summary>
    [AddComponentMenu("Nature's Light/Thornburst")]
    public class NatureThornburst : NatureFx
    {
        [Tooltip("Seconds before the thorns burst out")] public float windUp = 0.4f;
        [Tooltip("How far the thorns reach (m)")] public float radius = 3.6f;
        /// <summary>The thorns burst out: strike everyone in reach.</summary>
        public event System.Action<NatureThornburst> OnBurst;
        public override float Strike => windUp;
        public override float Radius => radius;
        bool done;
        protected override void OnReset() { done = false; }
        protected override void Tick(float t) { if (!done && !Stopping && t >= Strike) { done = true; OnBurst?.Invoke(this); } }
    }
}
